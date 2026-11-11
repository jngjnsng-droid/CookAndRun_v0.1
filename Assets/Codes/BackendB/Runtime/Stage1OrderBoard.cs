using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>주문 조회 전용 화면. 실제 주문의 음식/버거별 재료를 읽으며 선택은 조회 탭에만 적용한다.
    /// 주문 전달 대상, 정산, 타이머는 변경하지 않는다. HUD가 활성화된 동안 Refresh를 호출한다.</summary>
    public sealed class Stage1OrderBoard : MonoBehaviour
    {
        /// <summary>HUD 배치 담당이 사용하는 가로 주문창 기준 크기(UI 단위). 화면이 좁으면 비율을 유지해 축소한다.</summary>
        public const float PanelWidth=820, PanelHeight=224;
        public static float HeightFor(Stage1Run run) => run!=null && run.IsSchool?300:PanelHeight;
        const float ContentWidth=804, ViewHeight=172;
        Stage1Run run;
        DeliveryArtAssets art;
        RectTransform tabs,content;
        ScrollRect scroll;
        Text footer;
        bool compact;
        int selected,revision=-1;
        string batchKey;
        bool dirty=true, destinationMode;
        bool assemblyMode;
        string destinationId;
        bool SchoolSideView => run!=null && run.IsSchool && destinationMode;
        /// <summary>HUD 표시 전용: 학교 손님 응대 중에는 얼굴을 가리지 않는 왼쪽 세로 주문창을 사용한다.</summary>
        public Vector2 PanelSize => SchoolSideView?new Vector2(330,530):new Vector2(PanelWidth,run.IsSchool && assemblyMode?172:HeightFor(run));
        /// <summary>HUD 배치 담당: 조립 중 핵심 구성/요청을 먼저 보이고 원문은 아래 스크롤로 옮긴다. 주문 데이터는 유지한다.</summary>
        public void SetAssemblyMode(bool value) {if(assemblyMode==value)return;assemblyMode=value;dirty=true;scroll.viewport.sizeDelta=PanelSize-new Vector2(16,52);Refresh();}
        /// <summary>HUD Start에서 한 번 연결. 기존 패널/닫기 버튼의 이벤트를 보존한다.</summary>
        public void Initialize(Stage1Run source,Text legacy,Button close)
        {
            run=source;art=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
            compact=run!=null;
            legacy.gameObject.SetActive(false);
            DeliveryReadableStyle.FramePanel(gameObject);
            if(compact) {
                Label(transform,"Title","주문 요청사항",12,6,174,30,18);
                var closeRect=(RectTransform)close.transform;
                Place(closeRect,PanelWidth-42,5,34,34);
                var arrow=close.GetComponent<Image>();arrow.sprite=OrderHudAtlas.RedClose();arrow.preserveAspect=true;
                var closeLabel=close.GetComponentInChildren<Text>(true);if(closeLabel!=null)closeLabel.gameObject.SetActive(false);
                if(!run.IsTutorial)tabs=Rect(transform,"Orders",204,6,260,32);
                var compactViewport=Rect(transform,"OrderViewport",8,44,ContentWidth,HeightFor(run)-52);
                compactViewport.gameObject.AddComponent<RectMask2D>();
                var compactHit=compactViewport.gameObject.AddComponent<Image>();compactHit.color=Color.clear;
                scroll=compactViewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;
                scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=28;
                content=Rect(compactViewport,"Details",0,0,ContentWidth,ViewHeight);scroll.viewport=compactViewport;scroll.content=content;
                if(run.IsSchool){footer=Label(transform,"SchoolScrollHint","원문·전체 재료는 아래로 스크롤",8,274,314,20,12);footer.gameObject.SetActive(false);}
                return;
            }
            var cr=(RectTransform)close.transform;cr.anchorMin=cr.anchorMax=cr.pivot=new Vector2(0,1);
            cr.anchoredPosition=new Vector2(180,-12);cr.sizeDelta=new Vector2(400,400*221f/830f);
            var header=close.GetComponent<Image>();header.sprite=OrderHudAtlas.RequestTab(true);header.preserveAspect=true;
            var closeText=close.GetComponentInChildren<Text>(true);if(closeText!=null)closeText.gameObject.SetActive(false);
            tabs=Rect(transform,"Orders",24,128,712,52);
            var viewport=Rect(transform,"OrderViewport",24,188,712,358);
            var hit=viewport.gameObject.AddComponent<Image>();hit.color=new Color(1,.98f,.90f);hit.raycastTarget=true;
            viewport.gameObject.AddComponent<RectMask2D>();
            scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=28;
            content=Rect(viewport,"Details",0,0,712,358);scroll.viewport=viewport;scroll.content=content;
            footer=Label(transform,"Footer","",28,562,704,30,19);
            footer.alignment=TextAnchor.MiddleCenter;
        }
        /// <summary>HUD가 배달 화면에서 호출한다. 자동 모드에서는 해당 배달지 주문만 표시하며 다른 주문 탭은 숨긴다.
        /// id는 DeliveryOrder.destinationId다. 일치 주문이 없으면 false로 닫도록 안내하며 전달 대상/정산은 변경하지 않는다.</summary>
        public bool SetDestinationMode(bool automatic,string id)
        {
            if(destinationMode!=automatic || destinationId!=id)dirty=true;
            destinationMode=automatic;destinationId=id;
            if(tabs!=null)tabs.gameObject.SetActive(!automatic);
            if(compact && scroll!=null)scroll.viewport.sizeDelta=PanelSize-new Vector2(16,SchoolSideView?78:52);
            if(run.IsSchool && footer!=null){footer.gameObject.SetActive(SchoolSideView);Place(footer.rectTransform,8,PanelSize.y-26,PanelSize.x-16,20);}
            return !automatic || (id!=null && run.Batch.OrderIds.Any(key=>run.Batch.Delivery.ReadOrder(key).destinationId==id));
        }
        /// <summary>활성 주문서의 표시만 갱신한다. 봉투/주문 변경 또는 탭 변경 때만 UI를 다시 구성한다.</summary>
        public void Refresh()
        {
            if(run==null || run.Batch==null)return;
            var session=run.Batch.Delivery;var key=string.Join("|",run.Batch.OrderIds);
            if(revision==session.Revision && batchKey==key && !dirty)return;
            if(batchKey!=key)selected=0;
            if(destinationMode)selected=System.Array.FindIndex(run.Batch.OrderIds,id=>session.ReadOrder(id).destinationId==destinationId);
            revision=session.Revision;batchKey=key;dirty=false;
            if(compact) {
                Clear(content);
                var compactIds=run.Batch.OrderIds;
                if(destinationMode && selected<0)return;
                selected=Mathf.Clamp(selected,0,Mathf.Max(0,compactIds.Length-1));
                if(tabs!=null && !destinationMode)
                {
                    Clear(tabs);
                    for(int i=0;i<compactIds.Length;i++)
                    {
                        int index=i;var value=session.ReadOrder(compactIds[i]);
                        var button=DeliveryReadableStyle.CreateButton(tabs,"Order"+i,
                            (selected==i?"● ":"")+(run.IsSchool?value.destinationId.Substring(0,1)+"-"+int.Parse(value.destinationId.Substring(1)):value.destinationId+"호")+(session.IsCompleted(compactIds[i])?" 완료":""));
                        Place((RectTransform)button.transform,i*87,0,82,30);
                        var text=button.GetComponentInChildren<Text>();DeliveryReadableStyle.TextStyle(text,13);
                        text.resizeTextForBestFit=true;text.resizeTextMinSize=10;text.resizeTextMaxSize=13;
                        button.onClick.AddListener(()=>{selected=index;dirty=true;Refresh();});
                    }
                }
                if(compactIds.Length>0)CompactOrder(session.ReadOrder(compactIds[selected]));
                return;
            }
            Clear(tabs);Clear(content);
            var ids=run.Batch.OrderIds;selected=Mathf.Clamp(selected,0,Mathf.Max(0,ids.Length-1));
            footer.text="보유 봉투 "+session.BagCount+"개   ·   재료가 많으면 아래로 스크롤하세요";
            if(ids.Length==0)return;
            float tabWidth=Mathf.Min(220,700f/ids.Length-8);
            for(int i=0;i<ids.Length;i++) {
                int index=i;var order=session.ReadOrder(ids[i]);
                var b=DeliveryReadableStyle.CreateButton(tabs,"Order"+i,(selected==i?"● ":"")+(run.IsTutorial?"튜토리얼 주문":order.destinationId+"호")+(session.IsCompleted(ids[i])?" · 완료":""));
                Place((RectTransform)b.transform,i*(tabWidth+8),0,tabWidth,48);
                b.onClick.AddListener(()=>{selected=index;dirty=true;Refresh();});
            }
            var o=session.ReadOrder(ids[selected]);
            string destination=run.IsTutorial?run.TutorialSource.DestinationLabel:o.destinationId+"호";
            Label(content,"Destination",destination+"  ·  "+(session.IsCompleted(o.orderId)?"완료":"배달 대기")+(run.IsTutorial?"":$"  ·  {o.displayPrice:N0}원"),8,4,690,34,24);
            var request=Label(content,"Request",o.requestText,16,50,680,90,21);
            request.color=new Color(.55f,.22f,.08f);
            float y=50+Mathf.Max(44,request.preferredHeight+10);
            request.rectTransform.sizeDelta=new Vector2(680,y-50);
            if(run.IsTutorial) {
                var missingOnion=!o.expected.burgers.SelectMany(b=>b.ingredients).Any(a=>a.id=="onion");
                if(missingOnion) { RequestBadge("양파 빼기",art!=null?art.Food("onion"):null,y,0); }
                if((o.forbidden&DeliveryAction.Bell)!=0) RequestBadge("벨 누르지 않기",null,y,1);
                if((o.required&DeliveryAction.Door)!=0) RequestBadge("문 앞에 놓기",art!=null?art.Food("bag"):null,y,2);
                y+=74;
            }
            Section("주문한 음식",ref y);
            var foods=o.expected.foods.GroupBy(a=>a.id).Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).ToArray();
            Grid(foods,ref y);
            for(int i=0;i<o.expected.burgers.Count;i++) {
                Section("햄버거 "+(i+1)+" · 구성 재료",ref y);
                var ingredients=o.expected.burgers[i].ingredients.GroupBy(a=>a.id).Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).ToArray();
                Grid(ingredients,ref y,5);
            }
            content.sizeDelta=new Vector2(712,Mathf.Max(scroll.viewport.rect.height,y+18));scroll.StopMovement();scroll.verticalNormalizedPosition=1;
        }
        void CompactOrder(DeliveryOrder order)
        {
            if(order?.expected==null)return;
            if(SchoolSideView){SchoolDestinationOrder(order);return;}
            if(run.IsSchool){SchoolSummary(order);return;}
            string destination=run.IsTutorial?run.TutorialSource.DestinationLabel:order.destinationId+"호";
            Label(content,"Destination","배달지: "+destination+
                (run.Batch.Delivery.IsCompleted(order.orderId)?" · 완료":""),8,0,244,26,16);
            Label(content,"ContentsHeading","구성 요소",8,30,244,24,16);
            var foods=order.expected.foods.GroupBy(a=>a.id)
                .Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).ToArray();
            for(int i=0;i<foods.Length;i++) {
                float x=i%3*84,foodY=58+i/3*76;
                TutorialIcon("FoodIcon_"+i,art!=null?art.Food(foods[i].id):null,x+23,foodY,38);
                var label=Label(content,"FoodName_"+i,Name(foods[i])+" ×"+foods[i].count,x,foodY+40,84,32,13);
                label.alignment=TextAnchor.UpperCenter;
            }
            Label(content,"CookingHeading","조리",278,0,244,24,16);
            Label(content,"BasicConvention","기본: 전 재료 1개 · 빵은 위아래",278,26,244,24,13);
            float cookingBottom=52;
            for(int b=0;b<order.expected.burgers.Count;b++) {
                if(order.expected.burgers.Count>1){Label(content,"BurgerChanges_"+b,"햄버거 "+(b+1),278,cookingBottom,244,24,14);cookingBottom+=26;}
                int changed=0;
                foreach(var basic in TutorialBurgerConvention.BasicIngredients()) {
                    int count=order.expected.burgers[b].ingredients.Where(a=>a.id==basic.id).Sum(a=>a.count);
                    if(count==basic.count)continue;
                    TutorialChip("Cooking"+b+"_"+basic.id,art!=null?art.Food(basic.id):null,
                        basic.label+(count==0?" 빼기":" "+(count>basic.count?"+":"−")+System.Math.Abs(count-basic.count)),
                        270+changed%2*126,cookingBottom+changed/2*40,count<basic.count);
                    changed++;
                }
                if(changed==0)Label(content,"NoCookingChanges","기본 그대로",278,cookingBottom,244,38,15);
                cookingBottom+=Mathf.Max(1,Mathf.Ceil(changed/2f))*40;
            }
            Label(content,"DeliveryHeading","배달",548,0,244,24,16);
            int action=0;
            if((order.forbidden&DeliveryAction.Bell)!=0)ActionChip("NoBell",0,"벨 금지",true,ref action,30);
            if((order.forbidden&DeliveryAction.Knock)!=0)ActionChip("NoKnock",1,"노크 금지",true,ref action,30);
            if((order.required&DeliveryAction.Bell)!=0)ActionChip("Ring",0,"벨 누르기",false,ref action,30);
            if((order.required&DeliveryAction.Knock)!=0)ActionChip("Knock",1,"노크하기",false,ref action,30);
            if((order.required&DeliveryAction.Door)!=0)ActionChip("AtDoor",2,"문 앞",false,ref action,30);
            if((order.required&DeliveryAction.Hand)!=0)ActionChip("HandOver",3,"직접 전달",false,ref action,30);
            float summaryBottom=Mathf.Max(58+Mathf.Ceil(foods.Length/3f)*76,cookingBottom,30+Mathf.Ceil(action/2f)*40);
            foreach(float x in new[]{260f,530f}) {
                var line=Rect(content,"SectionDivider",x,2,1,summaryBottom-6).gameObject.AddComponent<Image>();
                line.color=new Color(.61f,.36f,.12f,.35f);line.raycastTarget=false;
            }
            float y=summaryBottom+12;
            // 핵심 요청은 세 칸으로 한눈에, 본편의 전체 재료는 아래 스크롤에서 확인한다.
            if(!run.IsTutorial)for(int b=0;b<order.expected.burgers.Count;b++) {
                Label(content,"BurgerTitle_"+b,"햄버거 "+(b+1)+" · 전체 재료",8,y,ContentWidth-16,26,14);y+=30;
                var ingredients=order.expected.burgers[b].ingredients.GroupBy(a=>a.id)
                    .Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).Where(a=>a.count>0).ToArray();
                for(int i=0;i<ingredients.Length;i++) {
                    var item=ingredients[i];var tile=Rect(content,"Item_"+item.id,4+i%10*79,y+i/10*68,76,64);
                    var icon=Rect(tile,"Icon",22,0,32,32).gameObject.AddComponent<Image>();
                    icon.sprite=art!=null?art.Food(item.id):null;icon.preserveAspect=true;icon.raycastTarget=false;
                    var name=Label(tile,"Name",Name(item),0,33,76,16,13);name.alignment=TextAnchor.MiddleCenter;
                    var count=Label(tile,"Quantity","×"+item.count,0,49,76,15,13);count.alignment=TextAnchor.MiddleCenter;
                }
                y+=Mathf.Ceil(ingredients.Length/10f)*68+8;
            }
            if(run.IsSchool) {
                // 원문을 먼저 읽고, 바로 아래의 정확한 수량/재료 아이콘으로 확인한다.
                foreach(RectTransform child in content)child.anchoredPosition+=Vector2.down*100;
                var original=Label(content,"SchoolOriginalRequest","손님이 적은 주문\n"+order.requestText,8,0,ContentWidth-16,94,15);
                original.color=new Color(.36f,.19f,.10f);y+=100;
            }
            content.sizeDelta=new Vector2(ContentWidth,Mathf.Max(HeightFor(run)-52,y+8));
            scroll.StopMovement();scroll.verticalNormalizedPosition=1;
        }
        void SchoolDestinationOrder(DeliveryOrder order)
        {
            const float width=314;
            Label(content,"Destination","배달지: "+SchoolOrderWording.Destination(order.destinationId),8,0,width-16,26,18);
            var original=Label(content,"SchoolOriginalRequest","손님이 적은 주문\n"+order.requestText,8,32,width-16,130,16);
            original.rectTransform.sizeDelta=new Vector2(width-16,Mathf.Max(70,original.preferredHeight+8));
            float y=32;
            Label(content,"ContentsHeading","구성 요소",8,y,width-16,26,18);y+=30;
            var foods=order.expected.foods.GroupBy(a=>a.id).Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).ToArray();
            SchoolItems(foods,ref y);
            Label(content,"DeliveryHeading","배달 방법",8,y,width-16,26,18);y+=30;
            var actions=new[]{DeliveryAction.Bell,DeliveryAction.Knock,DeliveryAction.Door,DeliveryAction.Hand};
            var captions=new[]{"벨 누르기","노크하기","문 앞에 놓기","직접 전달"};
            int count=0;
            for(int i=0;i<actions.Length;i++) {
                bool forbidden=(order.forbidden&actions[i])!=0;
                if(!forbidden && (order.required&actions[i])==0)continue;
                float x=8+count%2*150,top=y+count/2*40;
                TutorialIcon("Action"+i,ActionIcon(i),x,top+3,32);
                var caption=Label(content,"ActionCaption"+i,forbidden?(i==0?"벨 금지":"노크 금지"):captions[i],x+38,top,108,38,15);
                caption.color=forbidden?new Color(.65f,.18f,.08f):new Color(.15f,.36f,.20f);count++;
            }
            y+=Mathf.Ceil(count/2f)*40+12;
            original.rectTransform.anchoredPosition=new Vector2(8,-y);
            y+=original.rectTransform.sizeDelta.y+12;
            for(int b=0;b<order.expected.burgers.Count;b++) {
                Label(content,"BurgerTitle_"+b,"햄버거 "+(b+1)+" · 전체 재료",8,y,width-16,26,18);y+=30;
                SchoolItems(order.expected.burgers[b].ingredients.Where(a=>a.count>0).ToArray(),ref y);
            }
            content.sizeDelta=new Vector2(width,Mathf.Max(PanelSize.y-52,y+8));
            scroll.StopMovement();scroll.verticalNormalizedPosition=1;
        }
        void SchoolItems(Amount[] items,ref float y)
        {
            for(int i=0;i<items.Length;i++) {
                float x=4+i%3*102,top=y+i/3*104;
                TutorialIcon("Item_"+items[i].id,art!=null?art.Food(items[i].id):null,x+29,top,40);
                var label=Label(content,"ItemName_"+items[i].id,Name(items[i]),x,top+42,98,36,14);
                label.alignment=TextAnchor.UpperCenter;
                Label(content,"Quantity_"+items[i].id,"× "+items[i].count,x,top+77,98,26,16).alignment=TextAnchor.MiddleCenter;
            }
            y+=Mathf.Ceil(items.Length/3f)*104+8;
        }
        void SchoolSummary(DeliveryOrder order)
        {
            float start=assemblyMode?0:86;
            Label(content,"Destination",SchoolOrderWording.Destination(order.destinationId)+" · 구성",4,start,314,24,16);
            var foods=order.expected.foods.GroupBy(a=>a.id).Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).ToArray();
            for(int i=0;i<foods.Length;i++) {
                float x=i*78;
                TutorialIcon("FoodIcon_"+i,art.Food(foods[i].id),x+23,start+26,32);
                var name=Label(content,"FoodName_"+i,Name(foods[i]),x,start+60,76,34,12);name.alignment=TextAnchor.UpperCenter;
                Label(content,"FoodQuantity_"+i,"× "+foods[i].count,x,start+94,76,22,16).alignment=TextAnchor.MiddleCenter;
            }
            Label(content,"CookingHeading","햄버거 요청",332,start,240,24,16);
            Label(content,"BasicConvention","기본: 전 재료 1개 · 빵 2개",332,start+25,240,22,13);
            int n=0;
            foreach(var basic in TutorialBurgerConvention.BasicIngredients()) {
                int count=order.expected.burgers[0].ingredients.Where(a=>a.id==basic.id).Sum(a=>a.count);
                if(count==basic.count)continue;
                TutorialChip("Cooking_"+basic.id,art.Food(basic.id),basic.label+(count==0?" 빼기":" +"+(count-basic.count)),324+n%2*126,start+51+n/2*40,count==0);n++;
            }
            if(n==0)Label(content,"NoCookingChanges","기본 그대로",332,start+51,240,36,15);
            Label(content,"DeliveryHeading","문 앞 배달",600,start,198,24,16);
            bool knock=(order.required&DeliveryAction.Knock)!=0;
            TutorialChip("SchoolKnock",ActionIcon(1),knock?"노크하기":"노크 금지",592,start+28,!knock);
            TutorialChip("SchoolDoor",ActionIcon(2),"문 앞 놓기",592,start+69,false);
            float originalY=assemblyMode?130:0;
            Label(content,"SchoolOriginalRequest","손님이 적은 주문 · "+order.requestText,8,originalY,788,80,15);
            float y=assemblyMode?220:218;
            foreach(var burger in order.expected.burgers) {
                Label(content,"FullRecipe","햄버거 · 전체 재료 (아래로 스크롤)",8,y,788,25,15);y+=28;
                var ingredients=burger.ingredients.Where(a=>a.count>0).ToArray();
                for(int i=0;i<ingredients.Length;i++) {
                    float x=i%10*79,top=y+i/10*70;
                    TutorialIcon("Recipe_"+i,art.Food(ingredients[i].id),x+23,top,30);
                    Label(content,"RecipeName_"+i,Name(ingredients[i]),x,top+30,77,19,12).alignment=TextAnchor.MiddleCenter;
                    Label(content,"RecipeCount_"+i,"× "+ingredients[i].count,x,top+49,77,20,14).alignment=TextAnchor.MiddleCenter;
                }
                y+=Mathf.Ceil(ingredients.Length/10f)*70;
            }
            content.sizeDelta=new Vector2(ContentWidth,y+8);scroll.StopMovement();scroll.verticalNormalizedPosition=1;
        }
        void ActionChip(string name,int icon,string caption,bool forbidden,ref int index,float y)
        {
            TutorialChip(name,ActionIcon(icon),caption,540+index%2*126,y+index/2*40,forbidden);index++;
        }
        void TutorialIcon(string name,Sprite sprite,float x,float y,float size) {
            var icon=Rect(content,name,x,y,size,size).gameObject.AddComponent<Image>();icon.sprite=sprite;icon.preserveAspect=true;icon.raycastTarget=false;
        }
        void TutorialChip(string name,Sprite sprite,string caption,float x,float y,bool minus) {
            TutorialIcon(name+"Icon",sprite,x+4,y+3,32);
            var text=Label(content,name+"Caption",caption,x+40,y,84,38,15);
            text.color=minus?new Color(.65f,.18f,.08f):new Color(.15f,.36f,.20f);
        }
        Sprite ActionIcon(int index) => art!=null && art.actions!=null && index<art.actions.Length?art.actions[index]:null;
        void CompactRequest(string caption,Sprite sprite,bool prohibited,int row)
        {
            float y=92+row*30+(run.IsTutorial?0:28);
            if(sprite!=null) {
                var icon=Rect(content,"RequestIcon_"+row,8,y,26,26).gameObject.AddComponent<Image>();
                icon.sprite=sprite;icon.preserveAspect=true;icon.raycastTarget=false;
                if(prohibited) {
                    var mark=Label(content,"Forbidden_"+row,"×",25,y-3,16,18,20);
                    mark.color=new Color(.78f,.1f,.09f);mark.alignment=TextAnchor.MiddleCenter;
                }
            }
            var label=Label(content,"Request_"+row,caption,44,y,208,26,14);
            label.color=prohibited?new Color(.62f,.14f,.08f):new Color(.16f,.37f,.2f);
        }
        void RequestBadge(string caption,Sprite icon,float y,int column)
        {
            var card=Rect(content,"Request_"+column,8+column*232,y,224,64);
            var background=card.gameObject.AddComponent<Image>();background.color=new Color(.99f,.91f,.72f);background.raycastTarget=false;
            if(icon!=null) {
                var image=Rect(card,"Icon",8,8,48,48).gameObject.AddComponent<Image>();
                image.sprite=icon;image.preserveAspect=true;image.raycastTarget=false;
            }
            var label=Label(card,"Caption",caption,icon!=null?62:12,4,icon!=null?154:200,56,18);
            label.resizeTextForBestFit=true;label.resizeTextMinSize=14;label.resizeTextMaxSize=18;
        }
        void Section(string caption,ref float y)
        {
            y+=6;
            var band=Rect(content,caption,8,y,692,38);var bg=band.gameObject.AddComponent<Image>();bg.color=new Color(.96f,.81f,.45f);bg.raycastTarget=false;
            Label(band,"Caption",caption,12,0,664,38,22);y+=42;
        }
        void Grid(Amount[] entries,ref float y,int columns=3)
        {
            float cellWidth=696f/columns;
            for(int i=0;i<entries.Length;i++) {
                var a=entries[i];var card=Rect(content,"Item_"+a.id,8+(i%columns)*cellWidth,y+(i/columns)*72,cellWidth-8,64);
                var bg=card.gameObject.AddComponent<Image>();bg.color=new Color(.99f,.93f,.77f);bg.raycastTarget=false;
                var iconRect=Rect(card,"Icon",8,10,44,44);var icon=iconRect.gameObject.AddComponent<Image>();icon.sprite=art!=null?art.Food(a.id):null;icon.enabled=icon.sprite!=null;icon.preserveAspect=true;icon.raycastTarget=false;
                var name=Label(card,"Name",Name(a),54,5,cellWidth-66,28,19);name.resizeTextForBestFit=true;name.resizeTextMinSize=14;name.resizeTextMaxSize=19;
                Label(card,"Quantity","× "+a.count,54,33,cellWidth-66,26,20);
            }
            y+=Mathf.CeilToInt(entries.Length/(float)columns)*72;
        }
        static string Name(Amount a) {
            switch(a.id) {
                case "cola":return "일반 콜라 캔";case "cola-bottle":return "일반 콜라 페트";
                case "zero-cola":return "제로 콜라 캔";case "zero-cola-bottle":return "제로 콜라 페트";
                default:return string.IsNullOrWhiteSpace(a.label)?a.id:a.label;
            }
        }
        static void Clear(Transform root) {foreach(Transform child in root){child.gameObject.SetActive(false);Destroy(child.gameObject);}}
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h) {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);Place(r,x,y,w,h);return r;
        }
        static void Place(RectTransform r,float x,float y,float w,float h) {
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);
        }
        static Text Label(Transform p,string name,string value,float x,float y,float w,float h,int size) {
            var t=Rect(p,name,x,y,w,h).gameObject.AddComponent<Text>();t.text=value;DeliveryReadableStyle.TextStyle(t,size);t.alignment=TextAnchor.MiddleLeft;t.raycastTarget=false;return t;
        }
    }
}
