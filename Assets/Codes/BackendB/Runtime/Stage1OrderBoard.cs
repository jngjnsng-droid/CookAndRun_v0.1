using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>주문 조회 전용 화면. 실제 주문의 음식/버거별 재료를 읽으며 선택은 조회 탭에만 적용한다.
    /// 주문 전달 대상, 정산, 타이머는 변경하지 않는다. HUD가 활성화된 동안 Refresh를 호출한다.</summary>
    public sealed class Stage1OrderBoard : MonoBehaviour
    {
        /// <summary>현관 HUD 담당이 읽는 요청 요약창의 기준 폭/높이(UI 단위). 좁은 화면에서는 HUD가 균일 축소한다.</summary>
        public const float ResidentialPanelWidth=620, ResidentialPanelHeight=252;
        /// <summary>본편 펼침 주문서의 기준 크기(UI 단위). HUD가 화면 크기에 맞춰 축소한다.</summary>
        public const float PanelWidth=820, PanelHeight=348;
        const float ContentWidth=804;
        const bool expandedKitchen=true;
        float CurrentViewHeight=>destinationMode?ResidentialPanelHeight-52:PanelHeight-52;
        bool destinationMode;
        string destinationId;
        Stage1Run run;
        DeliveryArtAssets art;
        RectTransform tabs,content;
        ScrollRect scroll;
        Text footer;
        bool compact;
        int selected,revision=-1;
        string batchKey;
        bool dirty=true;
        /// <summary>HUD Start에서 한 번 연결. 기존 패널/닫기 버튼의 이벤트를 보존한다.</summary>
        public void Initialize(Stage1Run source,Text legacy,Button close)
        {
            run=source;art=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
            compact=run!=null;
            legacy.gameObject.SetActive(false);
            DeliveryReadableStyle.FramePanel(gameObject);
            if(compact) {
                Label(transform,"Title",run.IsTutorial?"이번 주문":"주문 요청사항",12,6,174,30,18);
                var closeRect=(RectTransform)close.transform;
                closeRect.anchorMin=closeRect.anchorMax=closeRect.pivot=new Vector2(0,1);
                closeRect.anchoredPosition=new Vector2(run.IsTutorial?236:PanelWidth-42,-5);closeRect.sizeDelta=new Vector2(34,34);
                var arrow=close.GetComponent<Image>();arrow.sprite=OrderHudAtlas.RedClose();arrow.preserveAspect=true;
                var closeLabel=close.GetComponentInChildren<Text>(true);if(closeLabel!=null)closeLabel.gameObject.SetActive(false);
                if(run.IsTutorial) content=Rect(transform,"Summary",8,40,260,188);
                else
                {
                    tabs=Rect(transform,"Orders",204,6,260,32);
                    var compactViewport=Rect(transform,"OrderViewport",8,44,ContentWidth,CurrentViewHeight);
                    compactViewport.gameObject.AddComponent<RectMask2D>();
                    var compactHit=compactViewport.gameObject.AddComponent<Image>();compactHit.color=Color.clear;
                    scroll=compactViewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;
                    scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=28;
                    content=Rect(compactViewport,"Details",0,0,ContentWidth,CurrentViewHeight);scroll.viewport=compactViewport;scroll.content=content;
                }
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
        /// <summary>현관 HUD가 매 프레임 호출한다. id는 현재 문의 호수 문자열이며 일치 주문만 조회한다. 주문 선택/판정은 변경하지 않는다. 일치 주문이 없으면 false다.</summary>
        public bool SetDestinationMode(bool automatic,string id)
        {
            if(destinationMode!=automatic || destinationId!=id)dirty=true;
            destinationMode=automatic;destinationId=id;
            if(tabs!=null)tabs.gameObject.SetActive(!automatic);
            if(scroll!=null) {
                Place(scroll.viewport,8,44,automatic?604:ContentWidth,CurrentViewHeight);
                content.sizeDelta=new Vector2(automatic?604:ContentWidth,content.sizeDelta.y);
            }
            transform.Find("Title").GetComponent<Text>().text="주문 요청사항";
            return !automatic || run.Batch.OrderIds.Any(key=>run.Batch.Delivery.ReadOrder(key).destinationId==id);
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
                            (selected==i?"● ":"")+value.destinationId+"호"+(session.IsCompleted(compactIds[i])?" 완료":""));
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
                Grid(ingredients,ref y);
            }
            content.sizeDelta=new Vector2(712,Mathf.Max(scroll.viewport.rect.height,y+18));scroll.StopMovement();scroll.verticalNormalizedPosition=1;
        }
        void CompactOrder(DeliveryOrder order)
        {
            if(order?.expected==null)return;
            if(destinationMode){ResidentialOrder(order);return;}
            if(!run.IsTutorial){WideOrder(order);return;}
            float offset=run.IsTutorial?0:28;
            if(!run.IsTutorial)Label(content,"Destination",order.destinationId+"호 · "+(run.Batch.Delivery.IsCompleted(order.orderId)?"완료":"배달 대기"),8,0,244,24,14);
            var foods=order.expected.foods.GroupBy(a=>a.id)
                .Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).Take(3).ToArray();
            for(int i=0;i<foods.Length;i++) {
                var item=foods[i];float x=i*86;
                var icon=Rect(content,"FoodIcon_"+i,x+23,offset,38,38).gameObject.AddComponent<Image>();
                icon.sprite=art!=null?art.Food(item.id):null;icon.preserveAspect=true;icon.raycastTarget=false;
                var name=Label(content,"FoodName_"+i,Name(item)+(item.count>1?" ×"+item.count:""),x,40+offset,84,38,13);
                name.alignment=TextAnchor.UpperCenter;name.resizeTextForBestFit=true;
                name.resizeTextMinSize=11;name.resizeTextMaxSize=13;
            }
            var divider=Rect(content,"Divider",4,84+offset,252,2).gameObject.AddComponent<Image>();
            divider.color=new Color(.61f,.36f,.12f);divider.raycastTarget=false;
            int row=0;
            bool withoutOnion=order.expected.burgers.Count>0 &&
                !order.expected.burgers.SelectMany(b=>b.ingredients).Any(a=>a.id=="onion");
            if(withoutOnion)CompactRequest("양파 빼기",art!=null?art.Food("onion"):null,true,row++);
            if((order.forbidden&DeliveryAction.Bell)!=0)CompactRequest("벨 누르지 않기",ActionIcon(0),true,row++);
            if((order.required&DeliveryAction.Door)!=0)CompactRequest("문 앞에 놓기",ActionIcon(2),false,row++);
            if(!run.IsTutorial)
            {
                if((order.forbidden&DeliveryAction.Knock)!=0)CompactRequest("노크하지 않기",ActionIcon(1),true,row++);
                if((order.required&DeliveryAction.Hand)!=0)CompactRequest("직접 전달하기",null,false,row++);
                if((order.required&DeliveryAction.Bell)!=0)CompactRequest("벨 누르기",ActionIcon(0),false,row++);
                if((order.required&DeliveryAction.Knock)!=0)CompactRequest("노크하기",ActionIcon(1),false,row++);
                float y=100+offset+row*30;
                for(int i=0;i<order.expected.burgers.Count;i++)
                {
                    Label(content,"BurgerTitle_"+i,"햄버거 "+(i+1)+" · 구성 재료",8,y,244,26,14);y+=28;
                    foreach(var a in order.expected.burgers[i].ingredients.GroupBy(a=>a.id)
                        .Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))))
                    {
                        var item=Rect(content,"Item_"+a.id,8,y,244,28);
                        var icon=Rect(item,"Icon",0,0,24,24).gameObject.AddComponent<Image>();
                        icon.sprite=art!=null?art.Food(a.id):null;icon.preserveAspect=true;icon.raycastTarget=false;
                        Label(item,"Name",Name(a),32,1,158,24,13);
                        Label(item,"Quantity","× "+a.count,192,1,48,24,13);y+=28;
                    }
                }
                content.sizeDelta=new Vector2(260,Mathf.Max(258,y+8));
                scroll.StopMovement();scroll.verticalNormalizedPosition=1;
            }
            else if(row==0)Label(content,"Request",order.requestText,8,94,244,80,14);
        }
        void WideOrder(DeliveryOrder order)
        {
            if(order?.expected==null)return;
            if(destinationMode){ResidentialOrder(order);return;}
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
            Label(content,"BasicConvention","기본 레시피에서 변경",278,26,244,24,13);
            float cookingBottom=52;
            for(int b=0;b<order.expected.burgers.Count;b++) {
                if(order.expected.burgers.Count>1){Label(content,"BurgerChanges_"+b,"햄버거 "+(b+1),278,cookingBottom,244,24,14);cookingBottom+=26;}
                int changed=0;
                var baseline=run.recipeSource.order.expected.burgers.ElementAtOrDefault(b)?.ingredients.AsEnumerable() ?? Enumerable.Empty<Amount>();
                foreach(var basic in baseline.Concat(order.expected.burgers[b].ingredients).GroupBy(a=>a.id).Select(g=>g.First())) {
                    int original=baseline.Where(a=>a.id==basic.id).Sum(a=>a.count);
                    int count=order.expected.burgers[b].ingredients.Where(a=>a.id==basic.id).Sum(a=>a.count);
                    if(count==original)continue;
                    TutorialChip("Cooking"+b+"_"+basic.id,art!=null?art.Food(basic.id):null,
                        basic.label+(count==0?" 빼기":" "+(count>original?"+":"−")+System.Math.Abs(count-original)),
                        270+changed%2*126,cookingBottom+changed/2*40,count<original);
                    changed++;
                }
                if(changed==0)Label(content,"NoCookingChanges","기본 그대로",278,cookingBottom,244,38,15);
                cookingBottom+=Mathf.Max(1,Mathf.Ceil(changed/2f))*40;
            }
            Label(content,"DeliveryHeading","배달",548,0,244,24,16);
            int action=0;
            if((order.forbidden&DeliveryAction.Bell)!=0)ActionChip("NoBell",0,"벨 금지",true,ref action,30);
            if((order.forbidden&DeliveryAction.Knock)!=0)ActionChip("NoKnock",1,"노크 금지",true,ref action,30);
            if((order.forbidden&DeliveryAction.Door)!=0)ActionChip("NoDoor",2,"문 앞 금지",true,ref action,30);
            if((order.forbidden&DeliveryAction.Hand)!=0)ActionChip("NoHand",3,"전달 금지",true,ref action,30);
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
            if(!string.IsNullOrWhiteSpace(order.requestText)) {
                // 특수 메뉴/집 단서를 먼저 읽고 바로 아래의 세 열에서 실제 조리·배달 조건을 확인한다.
                var special=Label(content,"SpecialRequest",order.requestText,8,0,ContentWidth-16,64,expandedKitchen?16:14);
                float height=Mathf.Max(expandedKitchen?40:64,special.preferredHeight+8);special.rectTransform.sizeDelta=new Vector2(ContentWidth-16,height);
                foreach(Transform child in content)if(child!=special.transform) {
                    var rect=(RectTransform)child;rect.anchoredPosition+=Vector2.down*(height+8);
                }
                y+=height+8;
            }
            // 핵심 요청은 세 칸으로 한눈에, 본편의 전체 재료는 아래 스크롤에서 확인한다.
            if(!run.IsTutorial)for(int b=0;b<order.expected.burgers.Count;b++) {
                Label(content,"BurgerTitle_"+b,"햄버거 "+(b+1)+" · 전체 재료",8,y,ContentWidth-16,26,14);y+=30;
                var ingredients=order.expected.burgers[b].ingredients.GroupBy(a=>a.id)
                    .Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).Where(a=>a.count>0).ToArray();
                for(int i=0;i<ingredients.Length;i++) {
                    var item=ingredients[i];var tile=Rect(content,"Item_"+item.id,4+i%10*79,y+i/10*(expandedKitchen?56:68),76,expandedKitchen?52:64);
                    var icon=Rect(tile,"Icon",22,0,32,32).gameObject.AddComponent<Image>();
                    icon.sprite=art!=null?art.Food(item.id):null;icon.preserveAspect=true;icon.raycastTarget=false;
                    var name=Label(tile,"Name",Name(item)+(expandedKitchen?" ×"+item.count:""),0,33,76,expandedKitchen?20:16,expandedKitchen?15:13);name.alignment=TextAnchor.MiddleCenter;
                    if(!expandedKitchen){var count=Label(tile,"Quantity","×"+item.count,0,49,76,15,13);count.alignment=TextAnchor.MiddleCenter;}
                }
                y+=Mathf.Ceil(ingredients.Length/10f)*(expandedKitchen?56:68)+(expandedKitchen?4:8);
            }
            content.sizeDelta=new Vector2(ContentWidth,Mathf.Max(CurrentViewHeight,y+(expandedKitchen?0:8)));
            scroll.viewport.sizeDelta=new Vector2(ContentWidth,CurrentViewHeight);
            scroll.StopMovement();scroll.verticalNormalizedPosition=1;
        }
        void ActionChip(string name,int icon,string caption,bool forbidden,ref int index,float y)
        {
            TutorialChip(name,ActionIcon(icon),caption,540+index%2*126,y+index/2*40,forbidden);index++;
        }
        void ResidentialOrder(DeliveryOrder order)
        {
            const float width=ResidentialPanelWidth-16;
            string destination=run.IsTutorial?run.TutorialSource.DestinationLabel:order.destinationId+"호";
            Label(content,"Destination","배달지: "+destination,8,0,274,26,16);
            Label(content,"ContentsHeading","구성 요소",8,30,274,24,16);
            var foods=order.expected.foods.GroupBy(a=>a.id)
                .Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).ToArray();
            for(int i=0;i<foods.Length;i++) {
                float x=8+i%3*94,top=58+i/3*76;
                TutorialIcon("FoodIcon_"+i,art!=null?art.Food(foods[i].id):null,x+23,top,38);
                var label=Label(content,"FoodName_"+i,Name(foods[i])+" ×"+foods[i].count,x,top+40,92,30,14);
                label.alignment=TextAnchor.UpperCenter;
            }
            Label(content,"DeliveryHeading","배달",310,0,284,24,16);
            int action=0;
            foreach(var rule in new[]{DeliveryAction.Bell,DeliveryAction.Knock,DeliveryAction.Door,DeliveryAction.Hand}) {
                bool forbidden=(order.forbidden&rule)!=0,required=(order.required&rule)!=0;
                if(!forbidden && !required)continue;
                int icon=rule==DeliveryAction.Bell?0:rule==DeliveryAction.Knock?1:rule==DeliveryAction.Door?2:3;
                string caption=rule==DeliveryAction.Bell?"벨":rule==DeliveryAction.Knock?"노크":rule==DeliveryAction.Door?"문 앞":"직접 전달";
                TutorialChip("DeliveryRule_"+rule,ActionIcon(icon),caption+(forbidden?" 금지":required && icon<2?" 하기":""),302+action%2*128,30+action/2*40,forbidden,16);
                action++;
            }
            float summaryBottom=Mathf.Max(58+Mathf.Ceil(foods.Length/3f)*76,30+Mathf.Ceil(action/2f)*40);

            var divider=Rect(content,"SectionDivider",290,2,1,summaryBottom-6).gameObject.AddComponent<Image>();
            divider.color=new Color(.61f,.36f,.12f,.35f);divider.raycastTarget=false;
            float y=summaryBottom+8;
            for(int b=0;b<order.expected.burgers.Count;b++) {
                if(order.expected.burgers.Count>1){Label(content,"BurgerTitle_"+b,"햄버거 "+(b+1),8,y,width-16,24,15);y+=26;}
                var ingredients=order.expected.burgers[b].ingredients.GroupBy(a=>a.id)
                    .Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).Where(a=>a.count>0).ToArray();
                for(int i=0;i<ingredients.Length;i++) {
                    var item=ingredients[i];var tile=Rect(content,"Item_"+b+"_"+item.id,8+i%8*73,y+i/8*58,72,54);
                    var icon=Rect(tile,"Icon",20,0,32,32).gameObject.AddComponent<Image>();
                    icon.sprite=art!=null?art.Food(item.id):null;icon.preserveAspect=true;icon.raycastTarget=false;
                    var label=Label(tile,"Name",Name(item)+" ×"+item.count,0,33,72,21,14);
                    label.alignment=TextAnchor.MiddleCenter;
                }
                y+=Mathf.Ceil(ingredients.Length/8f)*58+4;
            }
            scroll.viewport.sizeDelta=new Vector2(width,ResidentialPanelHeight-52);
            content.sizeDelta=new Vector2(width,Mathf.Max(ResidentialPanelHeight-52,y));
            scroll.StopMovement();scroll.verticalNormalizedPosition=1;
        }
        void TutorialIcon(string name,Sprite sprite,float x,float y,float size) {
            var icon=Rect(content,name,x,y,size,size).gameObject.AddComponent<Image>();icon.sprite=sprite;icon.preserveAspect=true;icon.raycastTarget=false;
        }
        void TutorialChip(string name,Sprite sprite,string caption,float x,float y,bool minus,int fontSize=15) {
            TutorialIcon(name+"Icon",sprite,x+4,y+3,32);
            var text=Label(content,name+"Caption",caption,x+40,y,84,38,fontSize);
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
        void Grid(Amount[] entries,ref float y)
        {
            for(int i=0;i<entries.Length;i++) {
                var a=entries[i];var card=Rect(content,"Item_"+a.id,8+(i%3)*232,y+(i/3)*72,224,64);
                var bg=card.gameObject.AddComponent<Image>();bg.color=new Color(.99f,.93f,.77f);bg.raycastTarget=false;
                var iconRect=Rect(card,"Icon",8,10,44,44);var icon=iconRect.gameObject.AddComponent<Image>();icon.sprite=art!=null?art.Food(a.id):null;icon.enabled=icon.sprite!=null;icon.preserveAspect=true;icon.raycastTarget=false;
                var name=Label(card,"Name",Name(a),58,5,158,28,19);name.resizeTextForBestFit=true;name.resizeTextMinSize=15;name.resizeTextMaxSize=19;
                Label(card,"Quantity","× "+a.count,58,33,158,26,20);
            }
            y+=Mathf.CeilToInt(entries.Length/3f)*72;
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
