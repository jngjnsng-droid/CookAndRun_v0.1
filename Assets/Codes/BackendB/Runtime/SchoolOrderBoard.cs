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
        /// <summary>튜토리얼 표시 담당이 첫 주문 재료 설명 중 가리킬 변경 내역. 주문창 갱신 전이나 다른 스테이지에서는 null이다.</summary>
        public RectTransform TutorialChangesRow { get; private set; }
        /// <summary>튜토리얼 표시 담당이 사이드·음료 설명 중 가리킬 음식 목록 제목. 주문서가 표시되지 않으면 사용하지 않는다.</summary>
        public RectTransform TutorialFoodsHeading { get; private set; }
        internal const int StudioWidth = 1120;
        /// <summary>튜토리얼 주방·조립의 Stage형 주문창 폭(UI 단위). 재료를 3열로 줄여 상단 안내 카드·버튼과 나란히 둔다.</summary>
        public const int TutorialStudioWidth = 800;
        Text tutorialChanges;
        RectTransform numberLesson;
        bool showNumberLesson;
        const float NumberLessonWidth = 300;
        bool TutorialStudio => StudioAssembly && run != null && run.IsTutorial;
        bool cooking;
        int studioHeight;
        Vector2 tutorialKitchenSize;
        bool TutorialKitchen => tutorialKitchenSize.x > 0;

        internal void SetTutorialKitchenSize(Vector2 size)
        {
            if (tutorialKitchenSize == size) return;
            tutorialKitchenSize = size;
            dirty = true;
            Refresh();
        }

        bool StudioAssembly => studioHeight > 0;
        Button recipeButton, foodTab, deliveryTab;
        DeliveryOrder displayedOrder;
        int selected,revision=-1;
        string batchKey,destinationId;
        bool dirty=true,destinationMode,assemblyMode,recipeHelp;
        float readingWidth;
        bool UsesWrittenRequests => run!=null && (run.IsSchool || run.IsStudio);
        bool WrittenOrder => UsesWrittenRequests && (recipeHelp || displayedOrder?.awkwardKorean==true);
        bool UsesSectionTabs => !cooking && !destinationMode && !WrittenOrder;
        bool showingDelivery;
        /// <summary>배달 이동 중 직접 펼친 탭 주문창. 캐릭터를 가리지 않도록 글자·간격을 줄이고 높이를 내용에 맞춘다. 포장 화면은 제외한다.</summary>
        bool CompactTravel => UsesSectionTabs && readingWidth <= 0;
        internal const float TravelScale = .75f;
        float K => CompactTravel ? TravelScale : 1f;
        int F(int size) => Mathf.RoundToInt(size * K);
        float travelHeight = 360;
        /// <summary>HUD/포장 표시 담당이 매 프레임 읽는 크기. 교환학생 원문은 기존 세로 응대/가로 조리 배치를 유지한다.</summary>
        public Vector2 PanelSize => TutorialKitchen ? tutorialKitchenSize : StudioAssembly ? new Vector2(TutorialStudio ? TutorialStudioWidth : StudioWidth, studioHeight) : readingWidth>0?new Vector2(readingWidth,500):
            CompactTravel ? new Vector2(Mathf.Round(PanelWidth * TravelScale), travelHeight) : WrittenOrder?
            (destinationMode?new Vector2(330,530):new Vector2(820,assemblyMode?208:244)):
            new Vector2(assemblyMode?820:destinationMode?560:PanelWidth,
                assemblyMode ? 232 : UsesSectionTabs ? 500 : PanelHeight);
        internal void SetCookingLayoutHeight(int height)
        {
            if (studioHeight == height) return;
            studioHeight = height;
            dirty = true;
            Refresh();
        }
        internal void SetCooking(bool value)
        {
            if (cooking == value) return;
            cooking = value;
            dirty = true;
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
            arrow.enabled = true;
            close.targetGraphic = arrow;
            var closeLabel=close.GetComponentInChildren<Text>(true);if(closeLabel!=null)closeLabel.gameObject.SetActive(false);
            if(run!=null && !run.IsTutorial)tabs=Rect(transform,"Orders",180,6,260,32);
            foodTab = DeliveryReadableStyle.CreateButton(transform, "FoodSection", "음식 · 재료");
            deliveryTab = DeliveryReadableStyle.CreateButton(transform, "DeliverySection", "배달 조건");
            foodTab.onClick.AddListener(() => ShowSection(false));
            deliveryTab.onClick.AddListener(() => ShowSection(true));
            var viewport=Rect(transform,"OrderViewport",8,44,PanelWidth-16,PanelHeight-52);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color=Color.clear;
            scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=28;
            content=Rect(viewport,"Details",0,0,PanelWidth-16,PanelHeight-52);scroll.viewport=viewport;scroll.content=content;
            footer=Label(transform,"ScrollHint","아래로 스크롤하여 나머지 재료를 확인하세요",12,PanelHeight-22,PanelWidth-24,18,12);
            footer.gameObject.SetActive(false);
            // 튜토리얼 첫 주문의 변경 내역은 제목 줄 오른쪽에 크게 고정해 조립 중에도 스크롤 없이 읽는다.
            tutorialChanges=Label(transform,"TutorialChanges","",212,6,360,34,22);
            tutorialChanges.fontStyle=FontStyle.Bold;tutorialChanges.color=new Color(.58f,.19f,.035f);
            tutorialChanges.gameObject.SetActive(false);
            if(UsesWrittenRequests) {
                recipeButton=DeliveryReadableStyle.CreateButton(transform,"BasicRecipeHelp","기본 레시피");
                recipeButton.onClick.AddListener(ToggleRecipeHelp);
            }
            LayoutHeader();
        }
        internal void SetNumberLessonVisible(bool visible)
        {
            showNumberLesson = visible;
            if (visible && numberLesson == null)
            {
                numberLesson = Rect(transform, "OrderNumberLesson", 0, 0, NumberLessonWidth, 36);
                DeliverySharedArtwork.Panel(numberLesson.gameObject);
                numberLesson.GetComponent<Image>().raycastTarget = false;
                for (int i = 0; i < 3; i++)
                    DeliverySharedArtwork.Picture(numberLesson, "Key" + (i + 1), art?.OrderNumberKey(i),
                        new Vector2(22 + i * 33 - NumberLessonWidth / 2, 0), new Vector2(30, 30));
                Label(numberLesson, "Caption", "숫자키로 주문 바꾸기", 110, 0, 184, 36, 20);
            }
            if (numberLesson != null) numberLesson.gameObject.SetActive(visible && !destinationMode);
            if (visible) dirty = true;
        }
        /// <summary>HUD가 배달 상호작용 중 실제 배달지 ID로 호출한다. 자동 모드에서는 해당 집/반의 주문만 표시한다.
        /// 주문이 없으면 false이므로 HUD가 닫는다. 선택 탭/전달 대상/정산에는 영향을 주지 않는다.</summary>
        public bool SetDestinationMode(bool automatic,string id)
        {
            if(destinationMode!=automatic || destinationId!=id){dirty=true;recipeHelp=false;showingDelivery=false;}
            destinationMode=automatic;destinationId=id;
            if(tabs!=null)tabs.gameObject.SetActive(!automatic);
            if (numberLesson != null) numberLesson.gameObject.SetActive(showNumberLesson && !automatic);
            return !automatic || (id!=null && run?.Batch!=null && run.Batch.OrderIds.Any(key=>
                run.Batch.Delivery.ReadOrder(key).destinationId==id && (run.stageData==null || !run.Batch.Delivery.IsCompleted(key))));
        }
        /// <summary>활성 주문서의 표시만 갱신한다. 새 화면은 Initialize 뒤 호출하고 변경 시 현재 주문을 다시 읽는다.
        /// 이벤트 구독/해제 없이 HUD·포장 화면이 활성 동안 호출하며 봉투·주문·시간을 변경하지 않는다.</summary>
        public void Refresh()
        {
            if(run?.Batch==null)return;
            var session=run.Batch.Delivery;var ids=run.Batch.OrderIds;var key=string.Join("|",ids);
            if(!destinationMode && selected!=run.ViewedOrderIndex){selected=run.ViewedOrderIndex;dirty=true;}
            if(revision==session.Revision && batchKey==key && !dirty)return;
            if(batchKey!=key){selected=run.ViewedOrderIndex;recipeHelp=false;showingDelivery=false;}
            if(destinationMode)selected=System.Array.FindIndex(ids,id=>session.ReadOrder(id).destinationId==destinationId &&
                (run.stageData==null || !session.IsCompleted(id)));
            revision=session.Revision;batchKey=key;dirty=false;Clear(content);
            if(ids.Length==0 || destinationMode && selected<0){displayedOrder=null;return;}
            selected=Mathf.Clamp(selected,0,ids.Length-1);displayedOrder=session.ReadOrder(ids[selected]);
            if(tabs!=null && !destinationMode) {
                Clear(tabs);
                for(int i=0;i<ids.Length;i++) {
                    int index=i;var order=session.ReadOrder(ids[i]);
                    string destination=run.StageNumber == 4 ? "주문 " + (i + 1) : run.IsSchool?order.destinationId.Substring(0,1)+"-"+int.Parse(order.destinationId.Substring(1)):run.DestinationLabel(order.destinationId);
                    var button=DeliveryReadableStyle.CreateButton(tabs,"Order"+i,(selected==i?"● ":"")+destination+(session.IsCompleted(ids[i])?" 완료":""));
                    float tabWidth = StudioAssembly ? 144 : UsesSectionTabs ? Mathf.Min(120*K,(PanelSize.x-24)/ids.Length-6) : 82;
                    Place((RectTransform)button.transform,i*(tabWidth+6),0,tabWidth,UsesSectionTabs ? 38*K : StudioAssembly ? 38 : 30);
                    if (UsesSectionTabs) SetTabTint(button, selected == i);
                    var text=button.GetComponentInChildren<Text>();DeliveryReadableStyle.TextStyle(text,13);
                    text.resizeTextForBestFit=true;text.resizeTextMinSize=UsesSectionTabs?F(15):StudioAssembly?18:readingWidth>0?13:10;
                    text.resizeTextMaxSize=UsesSectionTabs?F(20):StudioAssembly?22:readingWidth>0?17:13;
                    text.fontSize=text.resizeTextMaxSize;
                    button.onClick.AddListener(() => SelectOrder(index, true));
                }
            }
            LayoutHeader();
            if(WrittenOrder)SchoolWrittenOrder(displayedOrder);
            else if (StudioAssembly) StudioAssemblyOrder(displayedOrder);
            else if (UsesSectionTabs) DrawSection();
            else PictureOrder(displayedOrder);
        }
        internal void SelectViewedOrder(int index)
        {
            if (isActiveAndEnabled && tabs != null && !destinationMode) SelectOrder(index, false);
        }
        void SelectOrder(int index, bool selectParkDelivery)
        {
            var batch = run?.Batch;
            if (batch == null || index >= batch.OrderIds.Length) return;
            run.ViewedOrderIndex = index;
            if (selectParkDelivery && run.StageNumber == 4 && !batch.Delivery.IsCompleted(batch.OrderIds[index]))
                run.SelectedOrder = index;
            recipeHelp = false;
            dirty = true;
            Refresh();
        }
        void ShowSection(bool delivery)
        {
            if (!UsesSectionTabs || displayedOrder == null || showingDelivery == delivery) return;
            showingDelivery = delivery;
            dirty = true;
            Refresh();
        }
        void LayoutHeader()
        {
            var size=PanelSize;bool secondRow=UsesSectionTabs || readingWidth>0 && !destinationMode;
            DeliveryReadableStyle.TextStyle(title, UsesSectionTabs ? F(25) : StudioAssembly ? 24 : readingWidth>0?23:18);
            Place(title.rectTransform, 12, 6*K, 190, UsesSectionTabs ? 34*K : StudioAssembly || readingWidth>0 ? 34 : 30);
            float top=StudioAssembly?49:secondRow?82:assemblyMode && !WrittenOrder?36:44;
            var closeArt = closeRect.GetComponent<Image>().sprite;
            float closeHeight = 34 * K;
            float closeWidth = closeArt == null ? closeHeight : closeHeight * closeArt.rect.width / closeArt.rect.height;
            Place(closeRect,size.x-closeWidth-8,5*K,closeWidth,closeHeight);
            if (numberLesson != null)
            {
                Place(numberLesson, size.x - closeWidth - 16 - NumberLessonWidth * K, 5 * K, NumberLessonWidth, 36);
                numberLesson.localScale = Vector3.one * K;
            }
            tutorialChanges.gameObject.SetActive(TutorialStudio && !string.IsNullOrEmpty(tutorialChanges.text));
            Place(tutorialChanges.rectTransform,212,8,Mathf.Max(1,size.x-212-closeWidth-20),34);
            if(tabs!=null)Place(tabs,StudioAssembly?212:secondRow?8:180,secondRow?44*K:6,StudioAssembly?450:260,StudioAssembly?38:32*K);
            foodTab.gameObject.SetActive(UsesSectionTabs);
            deliveryTab.gameObject.SetActive(UsesSectionTabs);
            if (UsesSectionTabs)
            {
                float sectionY = (tabs == null ? 45 : 91) * K;
                LayoutSectionButton(foodTab, "음식 · 재료", 12, sectionY, !showingDelivery, K);
                LayoutSectionButton(deliveryTab, "배달 조건", 12 + 164 * K, sectionY, showingDelivery, K);
                top = sectionY + 48 * K;
            }
            Place(scroll.viewport,8,top,size.x-16,size.y-top-8);
            Place(footer.rectTransform,12,size.y-22,size.x-24,18);footer.gameObject.SetActive(false);
            if(recipeButton!=null) {
                recipeButton.gameObject.SetActive(WrittenOrder);
                int recipeWidth = StudioAssembly ? 166 : readingWidth > 0 ? 148 : 120;
                Place((RectTransform)recipeButton.transform,size.x-closeWidth-recipeWidth-16,6,recipeWidth,StudioAssembly?38:readingWidth>0?34:30);
                DeliveryReadableStyle.TextStyle(recipeButton.GetComponentInChildren<Text>(),StudioAssembly?21:readingWidth>0?18:14);
                recipeButton.GetComponentInChildren<Text>().text=recipeHelp?"주문 보기":"기본 레시피";
            }
        }
        static void SetTabTint(Button button, bool active)
        {
            button.targetGraphic.color = active ? new Color32(255, 230, 178, 255) : Color.white;
        }

        static void LayoutSectionButton(Button button, string caption, float x, float y, bool active, float scale)
        {
            SetTabTint(button, active);
            Place((RectTransform)button.transform, x, y, 154 * scale, 40 * scale);
            var label = button.GetComponentInChildren<Text>();
            label.text = active ? "● " + caption : caption;
            DeliveryReadableStyle.TextStyle(label, Mathf.RoundToInt(21 * scale));
        }
        void DrawSection()
        {
            var order = displayedOrder;
            bool park = run.StageNumber == 4;
            float width = PanelSize.x - 16;
            if (showingDelivery)
            {
                FinishLayout(DeliveryConditions(order, 8) + 12 * K, true);
                return;
            }
            string destination = park ? "주문 " + (selected + 1) :
                run.IsTutorial ? run.TutorialSource.DestinationLabel : run.DestinationLabel(order.destinationId);
            if (run.Batch.Delivery.IsCompleted(order.orderId)) destination += " · 완료";
            float line = 32 * K, ingredientLine = 34 * K;
            Label(content, "Destination", destination + " · 주문 음식", 8, 0, width - 16, line, F(22));
            var foods = Amounts(order.expected.foods);
            float cell = (width - 16) / 2;
            for (int i = 0; i < foods.Length; i++)
                ItemCard("Food_" + i, foods[i], 8 + i % 2 * cell, line + i / 2 * line, cell - 6, line, true);
            float y = line + 4 * K + Mathf.Ceil(foods.Length / 2f) * line;
            if (run.StageNumber == 4 && !string.IsNullOrWhiteSpace(order.requestText))
            {
                var request = Label(content, "SpecialRequest", order.requestText, 8, y, width - 16, 100, F(19));
                request.alignment = TextAnchor.UpperLeft;
                float height = request.preferredHeight + 8;
                request.rectTransform.sizeDelta = new Vector2(width - 16, height);
                y += height;
            }
            for (int b = 0; b < order.expected.burgers.Count; b++)
            {
                var burger = order.expected.burgers[b];
                string heading = park ? $"햄버거 {b + 1} · 전체 재료 총 {burger.ingredients.Sum(item => item.count)}개" :
                    order.expected.burgers.Count == 1 ? "조리 · 구성 재료" : $"햄버거 {b + 1} · 구성 재료";
                Label(content, park ? "TotalIngredients_" + b : b == 0 ? "CookingHeading" : "BurgerTitle_" + b,
                    heading, 8, y, width - 16, line, F(22));
                y += line;
                y = AddLayerOrder(order, b, 8, y, width - 16);
                if (run.IsStudio && burger.layers?.Count is not > 0)
                {
                    Label(content, "AssemblyOrder", "조립 순서 무관", 8, y, width - 16, 25 * K, F(19));
                    y += 25 * K;
                }
                var ingredients = Amounts(burger.ingredients).OrderBy(a => IngredientPosition(a.id)).ToArray();
                // 이동 중 주문창은 재료를 3열로 줄여 높이를 낮춘다. 포장 화면은 기존 2열이다.
                int ingredientColumns = CompactTravel ? 3 : 2;
                float ingredientCell = (width - 16) / ingredientColumns;
                for (int i = 0; i < ingredients.Length; i++)
                    ItemCard((b == 0 ? "Item_" : $"Burger{b}_") + ingredients[i].id, ingredients[i],
                        8 + i % ingredientColumns * ingredientCell, y + i / ingredientColumns * ingredientLine, ingredientCell - 6, ingredientLine, true);
                y += Mathf.Ceil(ingredients.Length / (float)ingredientColumns) * ingredientLine + 6 * K;
            }
            FinishLayout(y, true);
        }
        void PictureOrder(DeliveryOrder order)
        {
            bool tight=assemblyMode && readingWidth<=0;
            bool park = run.StageNumber == 4;
            float width=PanelSize.x-16,left=cooking ? width-8 : Mathf.Floor(width*(readingWidth>0?.57f:tight?.68f:.64f)),right=left+16;
            // 조립 중에는 왼쪽 주문서의 첫 줄에 실제 변경사항이 항상 보이게 한다.
            float startY = 0;
            if (TutorialKitchen && order.expected.burgers.Count > 0)
            {
                var change = Label(content, "CookingHeading", TutorialBurgerConvention.Changes(order.expected.burgers[0]),
                    8, 0, width - 16, 32, 22);
                change.fontStyle = FontStyle.Bold;
                change.color = new Color(.58f, .19f, .035f);
                startY = Mathf.Max(32, Mathf.Ceil(change.preferredHeight) + 6);
                change.rectTransform.sizeDelta = new Vector2(width - 16, startY);
                TutorialChangesRow = change.rectTransform;
            }
            if (TutorialKitchen) left = width - 8;
            string destination=run.IsTutorial?run.TutorialSource.DestinationLabel:run.DestinationLabel(order.destinationId);
            Label(content,"Destination",(run.StageNumber == 4 ? "주문 " + (selected + 1) : "배달지: " + destination)+(run.Batch.Delivery.IsCompleted(order.orderId)?" · 완료":""),8,startY,left-8,24,16);
            var foodsHeading = Label(content,"ContentsHeading","구성 요소",8,startY+(tight?22:26),left-8,tight?20:22,tight?14:16);
            if (run.IsTutorial) TutorialFoodsHeading = foodsHeading.rectTransform;
            var foods=Amounts(order.expected.foods);
            int columns=Mathf.Min(TutorialKitchen ? 2 : 4,Mathf.Max(1,foods.Length));float cell=(left-8)/columns;
            bool packing = readingWidth > 0;
            if (packing) { columns = 2; cell = (left-8)/columns; }
            float foodTop=startY+(tight?44:50),foodHeight=tight?28:packing?38:64;
            for(int i=0;i<foods.Length;i++)ItemCard("Food_"+i,foods[i],8+i%columns*cell,foodTop+i/columns*foodHeight,cell-4,foodHeight-2,tight || packing);
            float y=foodTop+Mathf.Ceil(foods.Length/(float)columns)*foodHeight+4;
            for(int b=0;b<order.expected.burgers.Count;b++) {
                var heading = Label(content, b == 0 && !TutorialKitchen && !destinationMode ? "CookingHeading" : "BurgerTitle_" + b,
                    "햄버거 " + (b + 1) + " · 구성 재료", 8, y, left - 8, 22, 14);
                if (run.IsTutorial && !TutorialKitchen && b == 0 && !destinationMode && readingWidth == 0)
                {
                    heading.text = "버거 변경 · " + TutorialBurgerConvention.Changes(order.expected.burgers[b]);
                    heading.fontSize = 18;
                    heading.fontStyle = FontStyle.Bold;
                    heading.color = new Color(.58f, .19f, .035f);
                    TutorialChangesRow = heading.rectTransform;
                    TutorialChangesRow.sizeDelta = new Vector2(left - 8, Mathf.Max(26, heading.preferredHeight));
                }
                if (park && !cooking)
                {
                    heading.name = "TotalIngredients_" + b;
                    heading.text = $"햄버거 {b + 1} · 전체 재료 총 {order.expected.burgers[b].ingredients.Sum(item => item.count)}개";
                }
                y += heading.rectTransform.rect.height + (tight ? 0 : 2);
                if (!run.IsTutorial && (!destinationMode || run.StageNumber != 3))
                    y = AddLayerOrder(order, b, 8, y, left-8);
                // 조립대의 왼쪽 통부터: 패티, 양상추, 토마토, 치즈, 양파, 올리브, 소스, 빵.
                var ingredients=Amounts(order.expected.burgers[b].ingredients).OrderBy(a=>IngredientPosition(a.id)).ToArray();
                int ingredientColumns=TutorialKitchen?3:tight?6:readingWidth>0?3:4;float ingredientCell=(left-8)/ingredientColumns;float row=tight?42:50;
                for(int i=0;i<ingredients.Length;i++)ItemCard((b==0?"Item_":"Burger"+b+"_")+ingredients[i].id,ingredients[i],8+i%ingredientColumns*ingredientCell,y+i/ingredientColumns*row,ingredientCell-4,row-2);
                y+=Mathf.Ceil(ingredients.Length/(float)ingredientColumns)*row+(tight?0:8);
            }
            if (TutorialKitchen || cooking) { FinishLayout(y, true); return; }
            float deliveryBottom = DeliveryConditions(order, right);
            if (park) deliveryBottom = AddParkRequest(order, right, deliveryBottom+4, width-right-4, 15);
            if(!tight)Label(content,"ActionLegend","초록: 할 행동\n빨강: 금지 행동",right,deliveryBottom+8,width-right-4,44,13);
            var line=Rect(content,"SectionDivider",left+6,startY+2,1,Mathf.Max(y,deliveryBottom+(tight?6:56))-startY-4).gameObject.AddComponent<Image>();
            line.color=new Color(.61f,.36f,.12f,.35f);line.raycastTarget=false;
            FinishLayout(Mathf.Max(y,deliveryBottom+(tight?8:58)),true);
        }
        // 조립대의 재료 통 위에 음식과 조리 조건을 나란히 놓는다.
        void StudioAssemblyOrder(DeliveryOrder order)
        {
            const int foodX = 10, ingredientsX = 324;
            int columns = TutorialStudio ? 3 : 5;
            float ingredientsWidth = columns * 153;
            string destination = run.IsTutorial ? run.TutorialSource.DestinationLabel : run.StageNumber == 4 ? "주문 " + (selected+1) : run.DestinationLabel(order.destinationId);
            var foodsHeading = Label(content,"Destination",destination+" · 주문 음식",foodX,0,300,30,22);
            if (TutorialStudio)
            {
                TutorialFoodsHeading = foodsHeading.rectTransform;
                tutorialChanges.text = order.expected.burgers.Count > 0 ? TutorialBurgerConvention.Changes(order.expected.burgers[0]) : "";
                TutorialChangesRow = tutorialChanges.text.Length > 0 ? tutorialChanges.rectTransform : null;
                LayoutHeader();
            }
            var foods = Amounts(order.expected.foods);
            for (int i=0; i<foods.Length; i++)
                ItemCard("Food_"+i,foods[i],foodX,32+i*32,300,32,true);

            float y = 0;
            for (int b=0; b<order.expected.burgers.Count; b++)
            {
                string heading = order.expected.burgers.Count == 1 ? "조리 · 구성 재료" : $"조리 · 햄버거 {b + 1}";
                Label(content,b==0?"CookingHeading":"BurgerTitle_"+b,heading,ingredientsX,y,Mathf.Min(680,ingredientsWidth),30,22);
                y += 30;
                y = AddLayerOrder(order, b, ingredientsX, y, Mathf.Min(765,ingredientsWidth));
                if (run.IsStudio && b == 0 && order.expected.burgers[b].layers?.Count is not > 0)
                {
                    Label(content,"AssemblyOrder","조립 순서 무관",ingredientsX,y,765,24,18);
                    y += 24;
                }
                var ingredients = Amounts(order.expected.burgers[b].ingredients).OrderBy(item=>IngredientPosition(item.id)).ToArray();
                for (int i=0; i<ingredients.Length; i++)
                    ItemCard((b==0?"Item_":"Burger"+b+"_")+ingredients[i].id, ingredients[i],
                        ingredientsX+i%columns*153,y+i/columns*34,150,33,true);
                y += Mathf.Ceil(ingredients.Length/(float)columns)*34;
            }
            float bottom = Mathf.Max(32+foods.Length*32, y)+4;
            var rule=Rect(content,"SectionDivider",ingredientsX-10,2,2,bottom-2).gameObject.AddComponent<Image>();
            rule.color=new Color(.61f,.36f,.12f,.35f);rule.raycastTarget=false;
            FinishLayout(bottom,true);
        }
        float AddParkRequest(DeliveryOrder order, float x, float y, float width, int fontSize)
        {
            if (run.StageNumber != 4 || string.IsNullOrWhiteSpace(order.requestText)) return y;
            var request = Label(content, "SpecialRequest", order.requestText, x, y, width, 24, fontSize);
            request.alignment = TextAnchor.UpperLeft;
            request.rectTransform.sizeDelta = new Vector2(width, Mathf.Max(24, request.preferredHeight));
            return y + request.rectTransform.sizeDelta.y + 8;
        }

        float AddLayerOrder(DeliveryOrder order, int burger, float x, float y, float width)
        {
            if (order.ignoreBurgerLayerOrder || order.expected.burgers[burger].layers?.Count is not > 0) return y;
            var label = Label(content, "LayerOrder_" + burger,
                "아래→위: " + DeliveryJudge.LayerDescription(order.expected.burgers[burger]), x, y, width, 100, UsesSectionTabs ? F(19) : StudioAssembly ? 18 : 15);
            label.alignment = TextAnchor.UpperLeft;
            float height = Mathf.Max(22 * K, label.preferredHeight + 5 * K);
            label.rectTransform.sizeDelta = new Vector2(width, height);
            return y + height;
        }

        float DeliveryConditions(DeliveryOrder order, float right)
        {
            float width = PanelSize.x - 16;
            float chipRow = 36 * K, chipTop = 28 * K;
            Label(content,"DeliveryHeading",UsesSectionTabs ? "배달 조건" : "배달",right,0,width-right-4,chipTop,UsesSectionTabs?F(22):16);
            float headingHeight = chipTop;
            if (run.StageNumber == 4)
            {
                Label(content,"RecipientHeading","인상착의",right,chipTop,width-right-4,22*K,UsesSectionTabs?F(18):15);
                Label(content,"RecipientAppearance",run.stageData.ResidentAppearance(order.customerId),right,50*K,width-right-4,36*K,UsesSectionTabs?F(20):15);
                headingHeight = 88 * K;
            }
            int oldChildCount = content.childCount;
            int action=0;
            if((order.forbidden&DeliveryAction.Bell)!=0)ActionChip("NoBell",0,"벨 금지",true,right,ref action);
            if((order.forbidden&DeliveryAction.Knock)!=0)ActionChip("NoKnock",1,"노크 금지",true,right,ref action);
            if((order.forbidden&DeliveryAction.Door)!=0)ActionChip("NoDoor",2,"문 앞 금지",true,right,ref action);
            if((order.forbidden&DeliveryAction.Hand)!=0)ActionChip("NoHand",3,"전달 금지",true,right,ref action);
            if((order.required&DeliveryAction.Bell)!=0)ActionChip("Ring",0,"벨 누르기",false,right,ref action);
            if((order.required&DeliveryAction.Knock)!=0)ActionChip("Knock",1,"노크하기",false,right,ref action);
            if((order.required&DeliveryAction.Door)!=0)ActionChip("AtDoor",2,"문 앞",false,right,ref action);
            if((order.required&DeliveryAction.Hand)!=0)ActionChip("HandOver",3,"직접 전달",false,right,ref action);
            float deliveryBottom=headingHeight+action*chipRow;
            if (headingHeight != chipTop)
                for (int child = oldChildCount; child < content.childCount; child++)
                    ((RectTransform)content.GetChild(child)).anchoredPosition -= new Vector2(0, headingHeight - chipTop);
            if (destinationMode && run.StageNumber == 3 && action > 0)
            {
                var rows = content.Cast<RectTransform>().Skip(oldChildCount).ToArray();
                var group = Rect(content,"DeliveryConditions",right,chipTop,width-right,action*chipRow);
                foreach (var row in rows)
                {
                    var position = row.anchoredPosition;
                    row.SetParent(group,false);
                    row.anchoredPosition = position + new Vector2(-right,chipTop);
                }
                DeliveryConditionBlur.Apply(group);
            }
            if(UsesWrittenRequests) {
                if((order.required&DeliveryAction.Door)==0) {
                    Chip("SchoolPayment",order.payment==DeliveryPayment.Cash?SchoolGuideArt.Load()?.cash:art?.Food("bag"),order.payment==DeliveryPayment.Cash?"현금 결제":"선결제",right,deliveryBottom,false);deliveryBottom+=chipRow;
                }
                if (!StudioAssembly)
                {
                    Label(content,"OrderPrice",$"주문 금액 {order.displayPrice:N0}원",right,deliveryBottom,width-right-4,26*K,UsesSectionTabs?F(19):14);
                    deliveryBottom+=30*K;
                }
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
            bool tight=assemblyMode && readingWidth<=0;
            float iconSize=UsesSectionTabs?28*K:StudioAssembly?32:tight?20:28;
            var card=Rect(content,objectName,x,y,width,height);
            var icon=Rect(card,"Icon",inline?0:(width-iconSize)/2,StudioAssembly?(height-iconSize)/2:1,iconSize,iconSize).gameObject.AddComponent<Image>();
            icon.sprite=art?.Food(item.id);icon.preserveAspect=true;icon.raycastTarget=false;
            float indent = UsesSectionTabs ? 34 * K : StudioAssembly ? 37 : 26;
            var label=Label(card,"NameQuantity",Name(item)+" ×"+item.count,inline?indent:0,inline?0:iconSize+2,inline?width-indent:width,inline?height:height-iconSize-2,tight?14:13);
            label.alignment=inline?TextAnchor.MiddleLeft:TextAnchor.UpperCenter;label.resizeTextForBestFit=true;label.resizeTextMinSize=StudioAssembly?19:tight?13:10;label.resizeTextMaxSize=StudioAssembly?21:tight?14:13;
            if (UsesSectionTabs)
            {
                label.resizeTextMinSize = F(18);
                label.resizeTextMaxSize = F(21);
            }
            label.fontSize=label.resizeTextMaxSize;
        }
        void ActionChip(string name,int icon,string caption,bool forbidden,float x,ref int index)
        {Chip(name,ActionIcon(icon),caption,x,28*K+index*36*K,forbidden);index++;}
        void Chip(string name,Sprite sprite,string caption,float x,float y,bool forbidden)
        {
            var icon=Rect(content,name+"Icon",x,y+3*K,28*K,28*K).gameObject.AddComponent<Image>();icon.sprite=sprite;icon.preserveAspect=true;icon.raycastTarget=false;
            var text=Label(content,name+"Caption",caption,x+34*K,y,PanelSize.x-16-x-38*K,34*K,UsesSectionTabs?F(21):StudioAssembly?20:15);
            text.color=forbidden?new Color(.65f,.18f,.08f):new Color(.15f,.36f,.20f);
        }
        Sprite ActionIcon(int index) => art!=null && art.actions!=null && index<art.actions.Length?art.actions[index]:null;
        void SchoolWrittenOrder(DeliveryOrder order)
        {
            float width=PanelSize.x-32;
            var heading=Label(content,"Destination",recipeHelp?"기본 햄버거 레시피":run.DestinationLabel(order.destinationId)+" · 주문",8,0,width,30,StudioAssembly?23:readingWidth>0?22:18);
            if(run.Batch.Delivery.IsCompleted(order.orderId) && !recipeHelp)heading.text+=" · 배달 완료";
            string text=recipeHelp?"빵은 아래·위 2개입니다.\n패티, 치즈, 양상추, 토마토, 양파, 올리브는 각각 1개입니다.\n케첩, 머스터드, 마요네즈는 각각 1번 넣습니다.\n\n추가하거나 뺄 재료는 손님의 주문 문장을 읽어 주세요.":cooking?SchoolOrderWording.Describe(order,order.awkwardKorean,false):order.requestText;
            var original=Label(content,recipeHelp?"BasicRecipe":"SchoolOriginalRequest",text,8,38,width,400,StudioAssembly?25:readingWidth>0?26:assemblyMode?22:20);
            original.alignment=TextAnchor.UpperLeft;original.lineSpacing=1.18f;
            float height=Mathf.Max(64,original.preferredHeight+10);original.rectTransform.sizeDelta=new Vector2(width,height);
            FinishLayout(38+height+8,false);
        }
        void FinishLayout(float height,bool showHint)
        {
            if (CompactTravel)
            {
                // 이동 중 주문창은 실제 내용 높이만큼만 펼친다. 너무 긴 주문은 최대 높이에서 기존 스크롤을 사용한다.
                float top = ((tabs == null ? 45 : 91) + 48) * K;
                float fitted = Mathf.Clamp(Mathf.Ceil(top + height + 10), 200, 440);
                if (!Mathf.Approximately(fitted, travelHeight)) { travelHeight = fitted; LayoutHeader(); }
            }
            bool overflow=showHint && height>scroll.viewport.rect.height;
            if(overflow)scroll.viewport.sizeDelta-=new Vector2(0,18);
            footer.gameObject.SetActive(overflow);
            content.sizeDelta=new Vector2(PanelSize.x-16,Mathf.Max(scroll.viewport.rect.height,height));
            scroll.StopMovement();scroll.verticalNormalizedPosition=1;
            content.anchoredPosition = Vector2.zero;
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
