using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>주문 조회 전용 화면. 실제 주문의 음식/버거별 재료를 읽으며 선택은 조회 탭에만 적용한다.
    /// 주문 전달 대상, 정산, 타이머는 변경하지 않는다. HUD가 활성화된 동안 Refresh를 호출한다.</summary>
    public sealed class Stage1OrderBoard : MonoBehaviour
    {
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
                if(!run.IsTutorial)Label(transform,"Title","이번 주문",12,6,220,30,18);
                var closeRect=(RectTransform)close.transform;
                closeRect.anchorMin=closeRect.anchorMax=closeRect.pivot=new Vector2(0,1);
                closeRect.anchoredPosition=new Vector2(236,-5);closeRect.sizeDelta=new Vector2(34,34);
                var arrow=close.GetComponent<Image>();arrow.sprite=OrderHudAtlas.RedClose();arrow.preserveAspect=true;
                var closeLabel=close.GetComponentInChildren<Text>(true);if(closeLabel!=null)closeLabel.gameObject.SetActive(false);
                if(run.IsTutorial) content=Rect(transform,"Summary",8,8,260,312);
                else
                {
                    tabs=Rect(transform,"Orders",8,40,260,32);
                    var compactViewport=Rect(transform,"OrderViewport",8,80,260,258);
                    compactViewport.gameObject.AddComponent<RectMask2D>();
                    var compactHit=compactViewport.gameObject.AddComponent<Image>();compactHit.color=Color.clear;
                    scroll=compactViewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;
                    scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=28;
                    content=Rect(compactViewport,"Details",0,0,260,258);scroll.viewport=compactViewport;scroll.content=content;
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
        /// <summary>활성 주문서의 표시만 갱신한다. 봉투/주문 변경 또는 탭 변경 때만 UI를 다시 구성한다.</summary>
        public void Refresh()
        {
            if(run==null || run.Batch==null)return;
            var session=run.Batch.Delivery;var key=string.Join("|",run.Batch.OrderIds);
            if(revision==session.Revision && batchKey==key && !dirty)return;
            if(batchKey!=key)selected=0;
            revision=session.Revision;batchKey=key;dirty=false;
            if(compact) {
                Clear(content);
                var compactIds=run.Batch.OrderIds;
                selected=Mathf.Clamp(selected,0,Mathf.Max(0,compactIds.Length-1));
                if(tabs!=null)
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
                Grid(ingredients,ref y,5);
            }
            content.sizeDelta=new Vector2(712,Mathf.Max(scroll.viewport.rect.height,y+18));scroll.StopMovement();scroll.verticalNormalizedPosition=1;
        }
        void CompactOrder(DeliveryOrder order)
        {
            if(order?.expected==null)return;
            if(run.IsTutorial) {
                Label(content,"Destination","배달지: "+run.TutorialSource.DestinationLabel,8,0,218,26,16);
                Label(content,"ContentsHeading","구성 요소",8,36,244,24,16);
                int foodIndex=0;
                foreach(var food in order.expected.foods.Take(3)) {
                    float x=foodIndex++*84;
                    TutorialIcon("Food"+foodIndex,art!=null?art.Food(food.id):null,x+23,64,38);
                    var name=Label(content,"FoodSummary"+foodIndex,Name(food)+" ×"+food.count,x,104,84,35,13);name.alignment=TextAnchor.UpperCenter;
                }
                Label(content,"CookingHeading","조리 · 기본 버거에서 변경",8,142,244,26,16);
                int changeIndex=0;
                foreach(var burger in order.expected.burgers)foreach(var ingredient in TutorialBurgerConvention.BasicIngredients()) {
                    int count=burger.ingredients.Where(a=>a.id==ingredient.id).Sum(a=>a.count);
                    if(count==ingredient.count)continue;
                    TutorialChip("Cooking"+changeIndex,art!=null?art.Food(ingredient.id):null,
                        ingredient.label+(count==0?" 빼기":" "+(count>ingredient.count?"+":"−")+System.Math.Abs(count-ingredient.count)),changeIndex++%2*126,172+(changeIndex-1)/2*40,count<ingredient.count);
                }
                float deliveryY=176+Mathf.Ceil(changeIndex/2f)*40;
                Label(content,"DeliveryHeading","배달",8,deliveryY,244,26,16);deliveryY+=30;
                int action=0;
                if((order.forbidden&DeliveryAction.Bell)!=0)TutorialChip("NoBell",ActionIcon(0),"벨 금지",action++*126,deliveryY,true);
                if((order.required&DeliveryAction.Door)!=0)TutorialChip("AtDoor",ActionIcon(2),"문 앞",action++*126,deliveryY,false);
                return;
            }
            float offset=28;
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
