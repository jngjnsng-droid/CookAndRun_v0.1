using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>튜토리얼·아파트·학교 조리·조립·배달·포장의 공통 주문 조회 화면. 실제 주문의 음식/버거별 재료와 행동만 읽는다.
    /// 탭 선택은 조회 대상만 바꾸며 전달 대상·판정·시간·재화를 변경하지 않는다.</summary>
    public sealed class SchoolOrderBoard : MonoBehaviour
    {
        /// <summary>HUD 배치 담당이 읽는 일반 주문창 기준 크기(UI 단위). 좁은 화면에서는 HUD가 배율을 맞춘다.</summary>
        public const float PanelWidth=600, PanelHeight=360;
        public static float HeightFor(Stage1Run run) => PanelHeight;
        Stage1Run run;
        DeliveryArtAssets art;
        RectTransform tabs,content,closeRect;
        ScrollRect scroll;
        Text title, footer;
        static readonly Vector2 StudioCardSize = new Vector2(900, 350);
        bool StudioAssembly;
        Button recipeButton;
        DeliveryOrder displayedOrder;
        int selected,revision=-1;
        string batchKey,destinationId;
        bool dirty=true,destinationMode,assemblyMode,recipeHelp;
        float readingWidth;
        bool UsesWrittenRequests => run!=null && (run.IsSchool || run.IsStudio);
        bool WrittenOrder => UsesWrittenRequests && (recipeHelp || displayedOrder?.awkwardKorean==true);
        /// <summary>HUD/포장 표시 담당이 매 프레임 읽는 크기. 교환학생 원문은 기존 세로 응대/가로 조리 배치를 유지한다.</summary>
        public Vector2 PanelSize => StudioAssembly ? StudioCardSize : readingWidth>0?new Vector2(readingWidth,500):WrittenOrder?
            (destinationMode?new Vector2(330,530):new Vector2(820,assemblyMode?208:244)):
            new Vector2(assemblyMode?900:destinationMode?560:PanelWidth,assemblyMode?232:PanelHeight);
        internal void SetStudioAssembly(bool enabled)
        {
            if (StudioAssembly == enabled) return;
            StudioAssembly = enabled;
            dirty = true;
            Refresh();
        }
        /// <summary>포장 담당이 Initialize 뒤 지정하는 읽기 폭(UI 단위). 0은 일반 HUD 배치. 주문·시계는 그대로다.</summary>
        public void SetReadingWidth(float width) {readingWidth=Mathf.Max(0,width);dirty=true;Refresh();}
        /// <summary>학교 기본 레시피 버튼이 호출한다. 확정 주문을 수정하지 않고 공통 기본 구성/주문을 번갈아 보여준다.</summary>
        public void ToggleRecipeHelp() {recipeHelp=!recipeHelp;dirty=true;Refresh();}
        /// <summary>HUD가 조립창 열기/닫기 때 호출한다. 조립 버튼과 재료 통에 공간을 남기고 내용은 스크롤한다.</summary>
        public void SetAssemblyMode(bool value) {if(assemblyMode==value)return;assemblyMode=value;dirty=true;Refresh();}
        /// <summary>HUD Start에서 한 번 연결. 기존 패널/닫기 버튼의 이벤트를 보존한다. Refresh는 활성 화면에서 호출한다.</summary>
        public void Initialize(Stage1Run source,Text legacy,Button close)
        {
            run=source;art=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
            legacy.gameObject.SetActive(false);DeliveryReadableStyle.FramePanel(gameObject);
            title=Label(transform,"Title","주문 요청사항",12,6,168,30,18);
            closeRect=(RectTransform)close.transform;
            var arrow=close.GetComponent<Image>();arrow.sprite=OrderHudAtlas.RedClose();arrow.preserveAspect=true;
            var closeLabel=close.GetComponentInChildren<Text>(true);if(closeLabel!=null)closeLabel.gameObject.SetActive(false);
            if(run!=null && !run.IsTutorial)tabs=Rect(transform,"Orders",180,6,260,32);
            var viewport=Rect(transform,"OrderViewport",8,44,PanelWidth-16,PanelHeight-52);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color=Color.clear;
            scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=28;
            content=Rect(viewport,"Details",0,0,PanelWidth-16,PanelHeight-52);scroll.viewport=viewport;scroll.content=content;
            footer=Label(transform,"ScrollHint","아래로 스크롤하여 나머지 재료를 확인하세요",12,PanelHeight-22,PanelWidth-24,18,12);
            footer.gameObject.SetActive(false);
            if(UsesWrittenRequests) {
                recipeButton=DeliveryReadableStyle.CreateButton(transform,"BasicRecipeHelp","기본 레시피");
                recipeButton.onClick.AddListener(ToggleRecipeHelp);
            }
        }
        /// <summary>HUD가 배달 상호작용 중 실제 배달지 ID로 호출한다. 자동 모드에서는 해당 집/반의 주문만 표시한다.
        /// 주문이 없으면 false이므로 HUD가 닫는다. 선택 탭/전달 대상/정산에는 영향을 주지 않는다.</summary>
        public bool SetDestinationMode(bool automatic,string id)
        {
            if(destinationMode!=automatic || destinationId!=id){dirty=true;recipeHelp=false;}
            destinationMode=automatic;destinationId=id;
            if(tabs!=null)tabs.gameObject.SetActive(!automatic);
            return !automatic || (id!=null && run?.Batch!=null && run.Batch.OrderIds.Any(key=>run.Batch.Delivery.ReadOrder(key).destinationId==id));
        }
        /// <summary>활성 주문서의 표시만 갱신한다. 새 화면은 Initialize 뒤 호출하고 변경 시 현재 주문을 다시 읽는다.
        /// 이벤트 구독/해제 없이 HUD·포장 화면이 활성 동안 호출하며 봉투·주문·시간을 변경하지 않는다.</summary>
        public void Refresh()
        {
            if(run?.Batch==null)return;
            var session=run.Batch.Delivery;var ids=run.Batch.OrderIds;var key=string.Join("|",ids);
            if(UsesWrittenRequests && !destinationMode && selected!=run.ViewedOrderIndex){selected=run.ViewedOrderIndex;dirty=true;}
            if(revision==session.Revision && batchKey==key && !dirty)return;
            if(batchKey!=key){selected=UsesWrittenRequests?run.ViewedOrderIndex:0;recipeHelp=false;}
            if(destinationMode)selected=System.Array.FindIndex(ids,id=>session.ReadOrder(id).destinationId==destinationId);
            revision=session.Revision;batchKey=key;dirty=false;Clear(content);
            if(ids.Length==0 || destinationMode && selected<0){displayedOrder=null;return;}
            selected=Mathf.Clamp(selected,0,ids.Length-1);displayedOrder=session.ReadOrder(ids[selected]);
            if(tabs!=null && !destinationMode) {
                Clear(tabs);
                for(int i=0;i<ids.Length;i++) {
                    int index=i;var order=session.ReadOrder(ids[i]);
                    string destination=run.IsSchool?order.destinationId.Substring(0,1)+"-"+int.Parse(order.destinationId.Substring(1)):run.DestinationLabel(order.destinationId);
                    var button=DeliveryReadableStyle.CreateButton(tabs,"Order"+i,(selected==i?"● ":"")+destination+(session.IsCompleted(ids[i])?" 완료":""));
                    float tabWidth = StudioAssembly ? 108 : 82;
                    Place((RectTransform)button.transform,i*(tabWidth+5),0,tabWidth,StudioAssembly ? 34 : 30);
                    var text=button.GetComponentInChildren<Text>();DeliveryReadableStyle.TextStyle(text,13);
                    text.resizeTextForBestFit=true;text.resizeTextMinSize=StudioAssembly?14:10;text.resizeTextMaxSize=StudioAssembly?17:13;
                    text.fontSize=text.resizeTextMaxSize;
                    button.onClick.AddListener(()=>{selected=index;run.ViewedOrderIndex=index;recipeHelp=false;dirty=true;Refresh();});
                }
            }
            LayoutHeader();
            if(WrittenOrder)SchoolWrittenOrder(displayedOrder);
            else if (StudioAssembly) StudioAssemblyOrder(displayedOrder);
            else PictureOrder(displayedOrder);
        }
        void LayoutHeader()
        {
            var size=PanelSize;bool secondRow=readingWidth>0 && !destinationMode;
            DeliveryReadableStyle.TextStyle(title, StudioAssembly ? 22 : 18);
            Place(title.rectTransform, 12, 6, StudioAssembly ? 190 : 168, StudioAssembly ? 38 : 30);
            float top=StudioAssembly?49:secondRow?82:assemblyMode && !WrittenOrder?36:44;
            Place(closeRect,size.x-42,5,34,34);
            if(tabs!=null)Place(tabs,StudioAssembly?192:secondRow?8:180,secondRow?44:6,StudioAssembly?339:260,StudioAssembly?34:32);
            Place(scroll.viewport,8,top,size.x-16,size.y-top-8);
            Place(footer.rectTransform,12,size.y-22,size.x-24,18);footer.gameObject.SetActive(false);
            if(recipeButton!=null) {
                recipeButton.gameObject.SetActive(WrittenOrder);
                Place((RectTransform)recipeButton.transform,size.x-(StudioAssembly?225:readingWidth>0?158:destinationMode?130:174),6,StudioAssembly?166:readingWidth>0?148:120,StudioAssembly?38:readingWidth>0?34:30);
                DeliveryReadableStyle.TextStyle(recipeButton.GetComponentInChildren<Text>(),StudioAssembly?21:readingWidth>0?18:14);
                recipeButton.GetComponentInChildren<Text>().text=recipeHelp?"주문 보기":"기본 레시피";
            }
        }
        void PictureOrder(DeliveryOrder order)
        {
            bool tight=assemblyMode && readingWidth<=0;
            float width=PanelSize.x-16,left=Mathf.Floor(width*(tight?.68f:.64f)),right=left+16;
            string destination=run.IsTutorial?run.TutorialSource.DestinationLabel:run.DestinationLabel(order.destinationId);
            Label(content,"Destination","배달지: "+destination+(run.Batch.Delivery.IsCompleted(order.orderId)?" · 완료":""),8,0,left-8,24,16);
            Label(content,"ContentsHeading","구성 요소",8,tight?22:26,left-8,tight?20:22,tight?14:16);
            var foods=Amounts(order.expected.foods);
            int columns=Mathf.Min(4,Mathf.Max(1,foods.Length));float cell=(left-8)/columns;
            float foodTop=tight?44:50,foodHeight=tight?28:64;
            for(int i=0;i<foods.Length;i++)ItemCard("Food_"+i,foods[i],8+i%columns*cell,foodTop+i/columns*foodHeight,cell-4,foodHeight-2,tight);
            float y=foodTop+Mathf.Ceil(foods.Length/(float)columns)*foodHeight+4;
            for(int b=0;b<order.expected.burgers.Count;b++) {
                Label(content,b==0?"CookingHeading":"BurgerTitle_"+b,"햄버거 "+(b+1)+" · 구성 재료",8,y,left-8,22,14);y+=tight?22:24;
                // 조립대의 왼쪽 통부터: 패티, 양상추, 토마토, 치즈, 양파, 올리브, 소스, 빵.
                var ingredients=Amounts(order.expected.burgers[b].ingredients).OrderBy(a=>IngredientPosition(a.id)).ToArray();
                int ingredientColumns=tight?6:readingWidth>0?3:4;float ingredientCell=(left-8)/ingredientColumns;float row=tight?42:50;
                for(int i=0;i<ingredients.Length;i++)ItemCard((b==0?"Item_":"Burger"+b+"_")+ingredients[i].id,ingredients[i],8+i%ingredientColumns*ingredientCell,y+i/ingredientColumns*row,ingredientCell-4,row-2);
                y+=Mathf.Ceil(ingredients.Length/(float)ingredientColumns)*row+(tight?0:8);
            }
            float deliveryBottom = DeliveryConditions(order, right);
            if(!tight)Label(content,"ActionLegend","초록: 할 행동\n빨강: 금지 행동",right,deliveryBottom+8,width-right-4,44,13);
            var line=Rect(content,"SectionDivider",left+6,2,1,Mathf.Max(y,deliveryBottom+(tight?6:56))-4).gameObject.AddComponent<Image>();
            line.color=new Color(.61f,.36f,.12f,.35f);line.raycastTarget=false;
            FinishLayout(Mathf.Max(y,deliveryBottom+(tight?8:58)),true);
        }
        // 일반 주문: 원문 아래에 음식·조리·배달을 놓고, 재료 통과 같은 순서로 하단에 전체 수량을 표시한다.
        void StudioAssemblyOrder(DeliveryOrder order)
        {
            const int cookingX = 370, deliveryX = 622;
            float width = PanelSize.x - 16;
            var request = Label(content,"SpecialRequest",order.requestText.Replace('\n',' '),8,0,width-16,60,18);
            float textHeight = Mathf.Ceil(request.preferredHeight) + 4;
            request.rectTransform.sizeDelta = new Vector2(width-16,textHeight);
            float y = textHeight + 8;
            Label(content,"Destination",run.DestinationLabel(order.destinationId)+" · 구성 요소",8,y,346,28,20);
            var foods = Amounts(order.expected.foods);
            for (int i=0; i<foods.Length; i++)
            {
                float cell = 350f / foods.Length;
                var tile = Rect(content,"Food_"+i,8+i*cell,y+33,cell-4,84);
                var icon = Rect(tile,"Icon",(cell-66)*.5f,0,34,34).gameObject.AddComponent<Image>();
                icon.sprite=art?.Food(foods[i].id); icon.preserveAspect=true; icon.raycastTarget=false;
                Label(tile,"Quantity","×"+foods[i].count,(cell-66)*.5f+37,0,33,34,17);
                var name=Name(foods[i]).Replace(" 캔","\n캔").Replace(" 페트","\n페트");
                Label(tile,"Name",name,0,35,cell-4,49,16).alignment=TextAnchor.UpperCenter;
            }
            StudioCookingRule(cookingX,y);
            Label(content,"DeliveryHeading","배달",deliveryX,y,240,28,20);
            Chip("HandOver",ActionIcon(3),"직접 전달",deliveryX,y+30,false);
            bool cash = order.payment == DeliveryPayment.Cash;
            Chip("SchoolPayment",cash?SchoolGuideArt.Load()?.cash:art?.Food("bag"),cash?"현금 결제":"선결제",deliveryX,y+64,false);
            Label(content,"OrderPrice",$"{order.displayPrice:N0}원",deliveryX+122,y+64,120,34,17);
            foreach (int x in new[]{cookingX-10,deliveryX-10})
                Rect(content,"SectionDivider",x,y,1,116).gameObject.AddComponent<Image>().color=new Color(.61f,.36f,.12f,.35f);
            y += 124;
            for (int b=0; b<order.expected.burgers.Count; b++)
            {
                Label(content,"BurgerTitle_"+b,"햄버거 "+(b+1)+" · 전체 재료",8,y,width-16,26,18);
                y += 28;
                var ingredients = Amounts(order.expected.burgers[b].ingredients).OrderBy(item=>IngredientPosition(item.id)).ToArray();
                // 긴 소스 이름과 다음 칸의 수량이 붙지 않도록 이름 길이에 따라 한 줄의 폭을 나눈다.
                float weights=ingredients.Sum(item=>4+Name(item).Length);
                float left=6;
                for (int i=0; i<ingredients.Length; i++)
                {
                    var item=ingredients[i];
                    float cell=(width-12)*(4+Name(item).Length)/weights;
                    var tile=Rect(content,(b==0?"Item_":"Burger"+b+"_")+item.id,left,y,cell,63);
                    left+=cell;
                    var icon=Rect(tile,"Icon",(cell-34)*.5f,0,34,34).gameObject.AddComponent<Image>();
                    icon.sprite=art?.Food(item.id);icon.preserveAspect=true;icon.raycastTarget=false;
                    var label=Label(tile,"NameQuantity",Name(item)+" ×"+item.count,3,35,cell-6,26,17);
                    label.alignment=TextAnchor.UpperCenter;label.resizeTextForBestFit=true;label.resizeTextMinSize=14;label.resizeTextMaxSize=17;
                }
                y += 63;
            }
            FinishLayout(y,true);
        }

        void StudioCookingRule(float x,float y)
        {
            Label(content,"CookingHeading","조리",x,y,232,28,20);
            Label(content,"BasicConvention","조립 순서 무관",x,y+30,232,31,18);
        }

        float DeliveryConditions(DeliveryOrder order, float right)
        {
            float width = PanelSize.x - 16;
            Label(content,"DeliveryHeading","배달",right,0,width-right-4,24,16);
            int action=0;
            if((order.forbidden&DeliveryAction.Bell)!=0)ActionChip("NoBell",0,"벨 금지",true,right,ref action);
            if((order.forbidden&DeliveryAction.Knock)!=0)ActionChip("NoKnock",1,"노크 금지",true,right,ref action);
            if((order.forbidden&DeliveryAction.Door)!=0)ActionChip("NoDoor",2,"문 앞 금지",true,right,ref action);
            if((order.forbidden&DeliveryAction.Hand)!=0)ActionChip("NoHand",3,"전달 금지",true,right,ref action);
            if((order.required&DeliveryAction.Bell)!=0)ActionChip("Ring",0,"벨 누르기",false,right,ref action);
            if((order.required&DeliveryAction.Knock)!=0)ActionChip("Knock",1,"노크하기",false,right,ref action);
            if((order.required&DeliveryAction.Door)!=0)ActionChip("AtDoor",2,"문 앞",false,right,ref action);
            if((order.required&DeliveryAction.Hand)!=0)ActionChip("HandOver",3,"직접 전달",false,right,ref action);
            float deliveryBottom=28+action*36;
            if(UsesWrittenRequests) {
                if((order.required&DeliveryAction.Door)==0) {
                    Chip("SchoolPayment",order.payment==DeliveryPayment.Cash?SchoolGuideArt.Load()?.cash:art?.Food("bag"),order.payment==DeliveryPayment.Cash?"현금 결제":"선결제",right,deliveryBottom,false);deliveryBottom+=36;
                }
                Label(content,"OrderPrice",$"주문 금액 {order.displayPrice:N0}원",right,deliveryBottom,width-right-4,26,14);
                deliveryBottom+=30;
            }
            return deliveryBottom;
        }
        static Amount[] Amounts(System.Collections.Generic.IEnumerable<Amount> source) => source.GroupBy(a=>a.id)
            .Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).Where(a=>a.count>0).ToArray();
        static int IngredientPosition(string id)
        {
            string[] positions={"patty","lettuce","tomato","cheese","onion","olives","ketchup","mustard","mayonnaise","bun"};
            int index=System.Array.IndexOf(positions,id);return index<0?positions.Length:index;
        }
        // 이름과 수량을 같은 줄에 붙여 위아래의 다른 재료 수량으로 오해하지 않게 한다.
        void ItemCard(string objectName,Amount item,float x,float y,float width,float height,bool inline=false)
        {
            bool tight=assemblyMode && readingWidth<=0;float iconSize=tight?20:28;
            var card=Rect(content,objectName,x,y,width,height);
            var icon=Rect(card,"Icon",inline?0:(width-iconSize)/2,1,iconSize,iconSize).gameObject.AddComponent<Image>();
            icon.sprite=art?.Food(item.id);icon.preserveAspect=true;icon.raycastTarget=false;
            const float indent = 26;
            var label=Label(card,"NameQuantity",Name(item)+" ×"+item.count,inline?indent:0,inline?0:iconSize+2,inline?width-indent:width,inline?height:height-iconSize-2,tight?14:13);
            label.alignment=inline?TextAnchor.MiddleLeft:TextAnchor.UpperCenter;label.resizeTextForBestFit=true;label.resizeTextMinSize=tight?13:10;label.resizeTextMaxSize=tight?14:13;
            label.fontSize=label.resizeTextMaxSize;
        }
        void ActionChip(string name,int icon,string caption,bool forbidden,float x,ref int index)
        {Chip(name,ActionIcon(icon),caption,x,28+index*36,forbidden);index++;}
        void Chip(string name,Sprite sprite,string caption,float x,float y,bool forbidden)
        {
            var icon=Rect(content,name+"Icon",x,y+3,28,28).gameObject.AddComponent<Image>();icon.sprite=sprite;icon.preserveAspect=true;icon.raycastTarget=false;
            var text=Label(content,name+"Caption",caption,x+34,y,PanelSize.x-16-x-38,34,StudioAssembly?20:15);
            text.color=forbidden?new Color(.65f,.18f,.08f):new Color(.15f,.36f,.20f);
        }
        Sprite ActionIcon(int index) => art!=null && art.actions!=null && index<art.actions.Length?art.actions[index]:null;
        void SchoolWrittenOrder(DeliveryOrder order)
        {
            float width=PanelSize.x-32;
            var heading=Label(content,"Destination",recipeHelp?"기본 햄버거 레시피":run.DestinationLabel(order.destinationId)+" · 주문",8,0,width,30,StudioAssembly?23:readingWidth>0?22:18);
            if(run.Batch.Delivery.IsCompleted(order.orderId) && !recipeHelp)heading.text+=" · 배달 완료";
            string text=recipeHelp?"빵은 아래·위 2개입니다.\n패티, 치즈, 양상추, 토마토, 양파, 올리브는 각각 1개입니다.\n케첩, 머스터드, 마요네즈는 각각 1번 넣습니다.\n\n추가하거나 뺄 재료는 손님의 주문 문장을 읽어 주세요.":order.requestText;
            var original=Label(content,recipeHelp?"BasicRecipe":"SchoolOriginalRequest",text,8,38,width,400,StudioAssembly?25:readingWidth>0?26:assemblyMode?22:20);
            original.alignment=TextAnchor.UpperLeft;original.lineSpacing=1.18f;
            float height=Mathf.Max(64,original.preferredHeight+10);original.rectTransform.sizeDelta=new Vector2(width,height);
            float bottom=38+height+8;
            if(StudioAssembly)
            {
                if(!recipeHelp){StudioCookingRule(8,bottom);bottom+=64;}
            }
            FinishLayout(bottom,StudioAssembly);
        }
        void FinishLayout(float height,bool showHint)
        {
            bool overflow=showHint && height>scroll.viewport.rect.height;
            if(overflow)footer.text=StudioAssembly?"아래로 스크롤하여 나머지 내용을 확인하세요":"아래로 스크롤하여 나머지 재료를 확인하세요";
            if(overflow)scroll.viewport.sizeDelta-=new Vector2(0,18);
            footer.gameObject.SetActive(overflow);
            content.sizeDelta=new Vector2(PanelSize.x-16,Mathf.Max(scroll.viewport.rect.height,height));
            scroll.StopMovement();scroll.verticalNormalizedPosition=1;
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
