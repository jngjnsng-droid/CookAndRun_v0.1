using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>실제 주문의 음식과 재료를 표시한다. Stage 4 탭은 플레이어가 시도할 주문도 선택한다.
    /// 각 주문의 수령인 ID와 정산은 변경하지 않는다. HUD가 활성화된 동안 Refresh를 호출한다.</summary>
    public sealed class Stage1OrderBoard : MonoBehaviour
    {
        /// <summary>HUD 배치 담당이 사용하는 가로 주문창 기준 크기(UI 단위). 화면이 좁으면 비율을 유지해 축소한다.</summary>
        public const float PanelWidth=820, PanelHeight=224;
        /// <summary>스테이지3 주방 표시 담당: 같은 세 열/재료 목록을 스크롤 없이 담는 확장 높이(UI 단위).</summary>
        public const float KitchenPanelHeight=348;
        /// <summary>현관 HUD 배치 담당이 사용하는 주문 요약 폭(UI 단위). 음식·재료 수량·배달 조건을 표시한다.</summary>
        public const float ResidentialPanelWidth=620;
        /// <summary>현관 HUD 배치 담당의 주문 요약 높이(UI 단위). 여러 버거의 재료는 내부 스크롤로 확인한다.</summary>
        public const float ResidentialPanelHeight=252;
        public static float HeightFor(Stage1Run run) => run!=null && run.IsSchool?244:PanelHeight;
        const float ContentWidth=804, ViewHeight=172;
        bool expandedKitchen;
        float parkViewHeight;
        bool IdentifyByAppearance => run?.StageNumber == 4;
        bool IsParkDelivery => IdentifyByAppearance && SceneManager.GetActiveScene().name == "Stage4_Delivery";
        float StandardViewHeight => destinationMode ? ResidentialPanelHeight - 52 : expandedKitchen ? KitchenPanelHeight - 52 : ViewHeight;
        float CurrentViewHeight => IsParkDelivery ? Mathf.Max(StandardViewHeight, parkViewHeight) : StandardViewHeight;
        internal float ParkPanelHeight => CurrentViewHeight + 52;
        /// <summary>HUD 배치 담당이 스테이지3에서 true로 호출한다. 주방·배달·조립의 요청 표시를 확장하며 주문 선택·내용·시간은 변경하지 않는다.</summary>
        public void SetKitchenLayout(bool expanded)
        {
            if(expandedKitchen==expanded)return;expandedKitchen=expanded;dirty=true;
        }
        SchoolOrderBoard schoolBoard;
        internal void SetStudioAssemblyHeight(int height) => schoolBoard?.SetStudioAssemblyHeight(height);
        Stage1Run run;
        DeliveryArtAssets art;
        RectTransform tabs,content;
        ScrollRect scroll;
        int selected,revision=-1;
        string batchKey;
        bool dirty=true, destinationMode;
        bool assemblyMode;
        float readingWidth;
        string destinationId;
        /// <summary>HUD 표시 전용: 학교 손님 응대 중에는 얼굴을 가리지 않는 왼쪽 세로 주문창을 사용한다.</summary>
        public Vector2 PanelSize => schoolBoard!=null?schoolBoard.PanelSize: readingWidth>0?new Vector2(readingWidth,500):new Vector2(PanelWidth,HeightFor(run));
        /// <summary>포장 표시 담당이 Initialize 뒤 지정하는 메모 폭(UI 단위). 0은 일반 HUD 배치다. 주문/시간은 변경하지 않는다.</summary>
        public void SetReadingWidth(float width) {
            if(schoolBoard!=null){schoolBoard.SetReadingWidth(width);return;}readingWidth=Mathf.Max(0,width);dirty=true;Refresh();}
        /// <summary>기본 레시피 버튼 담당. 전체 주문의 정답 대신 공통 기본 구성만 보여준다. 다시 누르면 원문으로 돌아간다.</summary>
        public void ToggleRecipeHelp() => schoolBoard?.ToggleRecipeHelp();
        /// <summary>HUD 배치 담당: 조립 중 핵심 구성/요청을 먼저 보이고 원문은 아래 스크롤로 옮긴다. 주문 데이터는 유지한다.</summary>
        public void SetAssemblyMode(bool value) {
            if(schoolBoard!=null){schoolBoard.SetAssemblyMode(value);return;}if(assemblyMode==value)return;assemblyMode=value;dirty=true;scroll.viewport.sizeDelta=PanelSize-new Vector2(16,52);Refresh();}
        /// <summary>HUD Start에서 한 번 연결. 기존 패널/닫기 버튼의 이벤트를 보존한다.</summary>
        public void Initialize(Stage1Run source,Text legacy,Button close)
        {
            if(source!=null && (source.IsTutorial || source.IsSchool || source.IsStudio || source.StageNumber==1)){run=source;schoolBoard=gameObject.AddComponent<SchoolOrderBoard>();schoolBoard.Initialize(source,legacy,close);return;}
            run=source;art=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
            legacy.gameObject.SetActive(false);
            DeliveryReadableStyle.FramePanel(gameObject);
            if(run!=null) {
                Label(transform,"Title","주문 요청사항",12,6,174,30,18);
                var closeRect=(RectTransform)close.transform;
                Place(closeRect,PanelWidth-42,5,34,34);
                var arrow=close.GetComponent<Image>();arrow.sprite=OrderHudAtlas.RedClose();arrow.preserveAspect=true;
                var closeLabel=close.GetComponentInChildren<Text>(true);if(closeLabel!=null)closeLabel.gameObject.SetActive(false);
                tabs=Rect(transform,"Orders",204,6,260,32);
                var compactViewport=Rect(transform,"OrderViewport",8,44,ContentWidth,HeightFor(run)-52);
                compactViewport.gameObject.AddComponent<RectMask2D>();
                var compactHit=compactViewport.gameObject.AddComponent<Image>();compactHit.color=Color.clear;
                scroll=compactViewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;
                scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=28;
                content=Rect(compactViewport,"Details",0,0,ContentWidth,ViewHeight);scroll.viewport=compactViewport;scroll.content=content;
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
            var footer=Label(transform,"Footer","",28,562,704,30,19);
            footer.alignment=TextAnchor.MiddleCenter;
        }
        /// <summary>HUD가 배달 화면에서 호출한다. 자동 모드에서는 해당 배달지 주문만 표시하며 다른 주문 탭은 숨긴다.
        /// id는 DeliveryOrder.destinationId다. 일치 주문이 없으면 false로 닫도록 안내하며 전달 대상/정산은 변경하지 않는다.</summary>
        public bool SetDestinationMode(bool automatic,string id)
        {
            if(schoolBoard!=null)return schoolBoard.SetDestinationMode(automatic,id);
            if(destinationMode!=automatic || destinationId!=id)dirty=true;
            destinationMode=automatic;destinationId=id;
            if(tabs!=null)tabs.gameObject.SetActive(!automatic);
            if(run!=null && scroll!=null)scroll.viewport.sizeDelta=new Vector2(destinationMode?ResidentialPanelWidth-16:ContentWidth,CurrentViewHeight);
            return !automatic || (id!=null && run.Batch.OrderIds.Any(key=>MatchesDestination(key,id)));
        }
        bool MatchesDestination(string key,string id)=>run.Batch.Delivery.ReadOrder(key).destinationId==id &&
            (run.stageData==null || !run.Batch.Delivery.IsCompleted(key));
        /// <summary>활성 주문서의 표시만 갱신한다. 봉투/주문 변경 또는 탭 변경 때만 UI를 다시 구성한다.</summary>
        public void Refresh()
        {
            if(schoolBoard!=null){schoolBoard.Refresh();return;}
            if(run==null || run.Batch==null)return;
            var session=run.Batch.Delivery;var key=string.Join("|",run.Batch.OrderIds);
            if(IdentifyByAppearance && !destinationMode && selected!=run.ViewedOrderIndex){selected=run.ViewedOrderIndex;dirty=true;}
            if(revision==session.Revision && batchKey==key && !dirty)return;
            if(batchKey!=key || IdentifyByAppearance && !destinationMode)selected=IdentifyByAppearance?run.ViewedOrderIndex:0;
            if(destinationMode)selected=System.Array.FindIndex(run.Batch.OrderIds,id=>MatchesDestination(id,destinationId));
            revision=session.Revision;batchKey=key;dirty=false;
            Clear(content);
            var compactIds=run.Batch.OrderIds;
            if(destinationMode && selected<0){Label(content,"NoOrder",run.DestinationLabel(destinationId)+" · 이 집에 등록된 주문이 없습니다.",8,0,ContentWidth-16,42,18);return;}
            selected=Mathf.Clamp(selected,0,Mathf.Max(0,compactIds.Length-1));
            if(tabs!=null && !destinationMode)
            {
                Clear(tabs);
                for(int i=0;i<compactIds.Length;i++)
                {
                    int index=i;var value=session.ReadOrder(compactIds[i]);
                    var button=DeliveryReadableStyle.CreateButton(tabs,"Order"+i,
                        (selected==i?"● ":"")+(IdentifyByAppearance?"주문 "+(i+1):run.DestinationLabel(value.destinationId))+
                        (session.IsCompleted(compactIds[i])?" 완료":""));
                    Place((RectTransform)button.transform,i*87,0,82,30);
                    var text=button.GetComponentInChildren<Text>();DeliveryReadableStyle.TextStyle(text,readingWidth>0?17:13);
                    text.resizeTextForBestFit=true;text.resizeTextMinSize=10;text.resizeTextMaxSize=readingWidth>0?17:13;
                    button.onClick.AddListener(()=>
                    {
                        selected=index;run.ViewedOrderIndex=index;
                        if (IdentifyByAppearance && !session.IsCompleted(compactIds[index]))
                            run.SelectedOrder = index;
                        dirty=true;Refresh();
                    });
                }
            }
            if(compactIds.Length>0)CompactOrder(session.ReadOrder(compactIds[selected]));
        }
        void CompactOrder(DeliveryOrder order)
        {
            if(order?.expected==null)return;
            if(destinationMode){ResidentialOrder(order);return;}
            string destination=run.DestinationLabel(order.destinationId);
            string orderHeading = IdentifyByAppearance ? "주문 " + (selected + 1) : "배달지: " + destination;
            Label(content,"Destination",orderHeading+
                (run.Batch.Delivery.IsCompleted(order.orderId)?" · 완료":""),8,0,244,26,16);
            Label(content,"ContentsHeading","구성 요소",8,30,244,24,16);
            var foods=order.expected.foods.GroupBy(a=>a.id)
                .Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).ToArray();
            for(int i=0;i<foods.Length;i++) {
                ItemCard("Food_"+i,foods[i],4+i%3*84,58+i/3*90,78,82,32,13,14);
            }
            Label(content,"CookingHeading","조리",278,0,244,24,16);
            bool ordered=order.expected.burgers.Any(b=>b.layers?.Count>0);
            string convention = order.strictBurgerRecipe ? "조립 순서 · 아래에서 위로" :
                ordered ? "특수 주문: 아래→위 순서대로" : "기본: 전 재료 1개 · 빵은 위아래";
            Label(content,"BasicConvention",convention,278,26,244,24,13);
            float cookingBottom=52;
            bool parkDelivery = IsParkDelivery;
            float minimumSequenceHeight = expandedKitchen && !parkDelivery ? 64 : 96;
            for(int b=0;b<order.expected.burgers.Count;b++) {
                if(order.expected.burgers.Count>1){Label(content,"BurgerChanges_"+b,"햄버거 "+(b+1),278,cookingBottom,244,24,14);cookingBottom+=26;}
                if(order.expected.burgers[b].layers?.Count>0) {
                    var sequence=Label(content,"LayerOrder_"+b,DeliveryJudge.LayerDescription(order.expected.burgers[b]),278,cookingBottom,244,100,15);
                    sequence.fontSize=expandedKitchen?17:15;
                    float height=Mathf.Max(minimumSequenceHeight,sequence.preferredHeight+8);sequence.rectTransform.sizeDelta=new Vector2(244,height);cookingBottom+=height;
                    continue;
                }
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
            float actionTop = AddDeliveryHeading(order, 548, 244);
            int action=0;
            if((order.forbidden&DeliveryAction.Bell)!=0)ActionChip("NoBell",0,"벨 금지",true,ref action,actionTop);
            if((order.forbidden&DeliveryAction.Knock)!=0)ActionChip("NoKnock",1,"노크 금지",true,ref action,actionTop);
            if((order.forbidden&DeliveryAction.Door)!=0)ActionChip("NoDoor",2,"문 앞 금지",true,ref action,actionTop);
            if((order.forbidden&DeliveryAction.Hand)!=0)ActionChip("NoHand",3,"전달 금지",true,ref action,actionTop);
            if((order.required&DeliveryAction.Bell)!=0)ActionChip("Ring",0,"벨 누르기",false,ref action,actionTop);
            if((order.required&DeliveryAction.Knock)!=0)ActionChip("Knock",1,"노크하기",false,ref action,actionTop);
            if((order.required&DeliveryAction.Door)!=0)ActionChip("AtDoor",2,"문 앞",false,ref action,actionTop);
            if((order.required&DeliveryAction.Hand)!=0)ActionChip("HandOver",3,"직접 전달",false,ref action,actionTop);
            float summaryBottom=Mathf.Max(58+Mathf.Ceil(foods.Length/3f)*90,cookingBottom,actionTop+Mathf.Ceil(action/2f)*40);
            foreach(float x in new[]{260f,530f}) {
                var line=Rect(content,"SectionDivider",x,2,1,summaryBottom-6).gameObject.AddComponent<Image>();
                line.color=new Color(.61f,.36f,.12f,.35f);line.raycastTarget=false;
            }
            float y=summaryBottom+12;
            string requestText = order.requestText;
            bool hasRequest = run.stageData != null && !string.IsNullOrWhiteSpace(requestText);
            if((ordered || run.StageNumber==4) && hasRequest) {
                // 주문 원문을 먼저 읽고 바로 아래의 세 열에서 조리·배달 조건을 확인한다.
                var special=Label(content,"SpecialRequest",requestText,8,0,ContentWidth-16,64,expandedKitchen?16:14);
                float height=Mathf.Max(expandedKitchen?40:64,special.preferredHeight+8);special.rectTransform.sizeDelta=new Vector2(ContentWidth-16,height);
                foreach(Transform child in content)if(child!=special.transform) {
                    var rect=(RectTransform)child;rect.anchoredPosition+=Vector2.down*(height+8);
                }
                y+=height+8;
            }
            else if(hasRequest) {
                var special=Label(content,"SpecialRequest",requestText,8,y,ContentWidth-16,28,14);
                float height=Mathf.Max(24,special.preferredHeight+4);special.rectTransform.sizeDelta=new Vector2(ContentWidth-16,height);y+=height+4;
            }
            // 핵심 요청 아래에 기존 순서로 재료 목록을 배치한다.
            for(int b=0;b<order.expected.burgers.Count;b++) {
                var ingredients=order.expected.burgers[b].ingredients.GroupBy(a=>a.id)
                    .Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).Where(a=>a.count>0).ToArray();
                string title = "햄버거 "+(b+1)+" · 전체 재료";
                if (parkDelivery) title += $" 총 {ingredients.Sum(item => item.count)}개";
                Label(content,"BurgerTitle_"+b,title,8,y,ContentWidth-16,26,14);y+=30;
                for(int i=0;i<ingredients.Length;i++) {
                    var item=ingredients[i];var tile=Rect(content,"Item_"+item.id,4+i%10*79,y+i/10*(expandedKitchen?56:68),76,expandedKitchen?52:64);
                    var icon=Rect(tile,"Icon",22,0,32,32).gameObject.AddComponent<Image>();
                    icon.sprite=art!=null?art.Food(item.id):null;icon.preserveAspect=true;icon.raycastTarget=false;
                    var name=Label(tile,"Name",Name(item)+(expandedKitchen?" ×"+item.count:""),0,33,76,expandedKitchen?20:16,expandedKitchen?15:13);name.alignment=TextAnchor.MiddleCenter;
                    if(!expandedKitchen){var count=Label(tile,"Quantity","×"+item.count,0,49,76,15,13);count.alignment=TextAnchor.MiddleCenter;}
                }
                y+=Mathf.Ceil(ingredients.Length/10f)*(expandedKitchen?56:68)+(expandedKitchen?4:8);
            }
            SizeOrderContent(ContentWidth, y + (expandedKitchen ? 0 : 8));
        }
        float AddDeliveryHeading(DeliveryOrder order, float x, float width)
        {
            Label(content, "DeliveryHeading", "배달", x, 0, width, 24, 16);
            if (!IdentifyByAppearance) return 30;

            Label(content, "RecipientHeading", "인상착의", x, 28, width, 22, 15);
            Label(content, "RecipientAppearance", run.stageData.ResidentAppearance(order.customerId), x, 52, width, 22, 15);
            return 77;
        }
        void ResidentialOrder(DeliveryOrder order)
        {
            const float width=ResidentialPanelWidth-16;
            string destination=run.DestinationLabel(order.destinationId);
            Label(content,"Destination",IdentifyByAppearance?"주문 "+(selected+1):"배달지: "+destination,8,0,274,26,16);
            Label(content,"ContentsHeading","구성 요소",8,30,274,24,16);
            var foods=order.expected.foods.GroupBy(a=>a.id)
                .Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).ToArray();
            for(int i=0;i<foods.Length;i++) {
                float x=8+i%3*94,top=58+i/3*76;
                TutorialIcon("FoodIcon_"+i,art!=null?art.Food(foods[i].id):null,x+23,top,38);
                var label=Label(content,"FoodName_"+i,Name(foods[i])+" ×"+foods[i].count,x,top+40,92,30,14);
                label.alignment=TextAnchor.UpperCenter;
            }
            float actionTop = AddDeliveryHeading(order, 310, 284);
            int action=0;
            foreach(var rule in new[]{DeliveryAction.Bell,DeliveryAction.Knock,DeliveryAction.Door,DeliveryAction.Hand}) {
                bool forbidden=(order.forbidden&rule)!=0,required=(order.required&rule)!=0;
                if(!forbidden && !required)continue;
                int icon=rule==DeliveryAction.Bell?0:rule==DeliveryAction.Knock?1:rule==DeliveryAction.Door?2:3;
                string caption=rule==DeliveryAction.Bell?"벨":rule==DeliveryAction.Knock?"노크":rule==DeliveryAction.Door?"문 앞":"직접 전달";
                TutorialChip("DeliveryRule_"+rule,ActionIcon(icon),caption+(forbidden?" 금지":required && icon<2?" 하기":""),302+action%2*128,actionTop+action/2*40,forbidden,16);
                action++;
            }
            float summaryBottom=Mathf.Max(58+Mathf.Ceil(foods.Length/3f)*76,actionTop+Mathf.Ceil(action/2f)*40);
            if(run.StageNumber==3 || IsParkDelivery) {
                float groupTop = actionTop - 2;
                var group=Rect(content,"DeliveryConditions",302,groupTop,282,Mathf.Max(40,Mathf.Ceil(action/2f)*40)+4);
                var rules=content.Cast<Transform>().Where(t=>t.name.StartsWith("DeliveryRule_")).ToArray();
                foreach(var rule in rules) {
                    var child=(RectTransform)rule;var position=child.anchoredPosition;
                    child.SetParent(group,false);child.anchoredPosition=position+new Vector2(-302,groupTop);
                }
                if (run.StageNumber == 3) DeliveryConditionBlur.Apply(group);
            }
            var divider=Rect(content,"SectionDivider",290,2,1,summaryBottom-6).gameObject.AddComponent<Image>();
            divider.color=new Color(.61f,.36f,.12f,.35f);divider.raycastTarget=false;
            float y=summaryBottom+8;
            bool parkDelivery = IsParkDelivery;
            int ingredientColumns = parkDelivery ? 7 : 8;
            float ingredientPitch = parkDelivery ? (width - 16) / ingredientColumns : 73;
            float ingredientTileWidth = ingredientPitch - 1;
            for(int b=0;b<order.expected.burgers.Count;b++) {
                if(order.expected.burgers.Count>1){Label(content,"BurgerTitle_"+b,"햄버거 "+(b+1),8,y,width-16,24,15);y+=26;}
                var burger = order.expected.burgers[b];
                if (order.strictBurgerRecipe)
                {
                    var sequence = Label(content, "LayerOrder_" + b, "아래→위: " + DeliveryJudge.LayerDescription(burger), 8, y, width - 16, 60, 16);
                    float height = Mathf.Max(parkDelivery ? 54 : 28, sequence.preferredHeight + 8);
                    sequence.rectTransform.sizeDelta = new Vector2(width - 16, height);
                    y += height;
                }
                var ingredients=burger.ingredients.GroupBy(a=>a.id)
                    .Select(g=>new Amount(g.Key,Name(g.First()),g.Sum(a=>a.count))).Where(a=>a.count>0).ToArray();
                if (parkDelivery)
                {
                    Label(content, "TotalIngredients_" + b, $"전체 재료 총 {ingredients.Sum(item => item.count)}개", 8, y, width - 16, 26, 14);
                    y += 30;
                }
                for(int i=0;i<ingredients.Length;i++) {
                    var item = ingredients[i];
                    var tile = Rect(content, "Item_" + b + "_" + item.id, 8 + i % ingredientColumns * ingredientPitch,
                        y + i / ingredientColumns * 58, ingredientTileWidth, 54);
                    var icon = Rect(tile, "Icon", (ingredientTileWidth - 32) * .5f, 0, 32, 32).gameObject.AddComponent<Image>();
                    icon.sprite=art!=null?art.Food(item.id):null;icon.preserveAspect=true;icon.raycastTarget=false;
                    var label=Label(tile,"Name",Name(item)+" ×"+item.count,0,33,ingredientTileWidth,21,14);
                    label.alignment=TextAnchor.MiddleCenter;
                }
                y += Mathf.Ceil((float)ingredients.Length / ingredientColumns) * 58 + 4;
            }
            SizeOrderContent(width, y);
        }
        void SizeOrderContent(float width, float height)
        {
            // 공원 배달에서는 재료 마지막 줄 아래까지 여백을 확보한다.
            if (IsParkDelivery) parkViewHeight = height + 8;
            content.sizeDelta = new Vector2(width, Mathf.Max(CurrentViewHeight, height));
            scroll.viewport.sizeDelta = new Vector2(width, CurrentViewHeight);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1;
        }
        void ActionChip(string name,int icon,string caption,bool forbidden,ref int index,float y)
        {
            TutorialChip(name,ActionIcon(icon),caption,540+index%2*126,y+index/2*40,forbidden);index++;
        }
        // 수량은 다음 줄 재료 위에 떠 있지 않도록 같은 카드의 아이콘 바로 옆에 둔다.
        // 튜토리얼/본편 요약과 학교 세로 목록 모두 확정 주문의 이름·수량을 그대로 표시한다.
        void ItemCard(string objectName,Amount item,float x,float y,float width,float height,float iconSize,int nameSize,int quantitySize)
        {
            var card=Rect(content,objectName,x,y,width,height);
            var background=card.gameObject.AddComponent<Image>();
            background.color=new Color(.98f,.90f,.70f,.65f);background.raycastTarget=false;
            var icon=Rect(card,"Icon",5,6,iconSize,iconSize).gameObject.AddComponent<Image>();
            icon.sprite=art!=null?art.Food(item.id):null;icon.preserveAspect=true;icon.raycastTarget=false;
            var quantity=Label(card,"Quantity","× "+item.count,width-35,6+(iconSize-26)/2,32,26,quantitySize);
            quantity.alignment=TextAnchor.MiddleCenter;
            quantity.horizontalOverflow=HorizontalWrapMode.Overflow;
            var badge=Rect(card,"QuantityBackground",width-35,6+(iconSize-26)/2,32,26).gameObject.AddComponent<Image>();
            badge.color=new Color(.94f,.75f,.38f,.65f);badge.raycastTarget=false;
            badge.transform.SetSiblingIndex(quantity.transform.GetSiblingIndex());
            float nameTop=iconSize+12;
            var label=Label(card,"Name",Name(item),3,nameTop,width-6,height-nameTop-4,nameSize);
            label.alignment=TextAnchor.UpperCenter;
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
