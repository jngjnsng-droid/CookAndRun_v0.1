using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using CookAndRun.Delivery;

namespace CookAndRun.Cooking
{
    /// <summary>프론트 전용 포장 화면. 제공된 이미지로 클릭 영역만 연결하며 음식 상태 변경은 PackingController에 요청한다.</summary>
    public sealed class PackingView : MonoBehaviour
    {
        private PackingController owner;
        private Canvas canvas;
        private GameObject panel, shade;
        private Font font;
        private Text message, summary, pageLabel, bagDetails;
        private Button packButton;
        private Button unpackButton;
        private string selectedBagId;
        /// <summary>검증/표시 담당 읽기: 포장 대기 음식 선택 칸의 강조색. 선택 해제 칸은 투명이다.</summary>
        public static readonly Color SelectedSlotColor = new Color(1f, 0.6f, 0.16f, 0.92f);
        private RectTransform bagDetailsPanel;
        private ScrollRect bagDetailsScroll;
        private readonly Button[] foodSlots = new Button[30];
        private readonly Image[] foodIcons = new Image[30];
        private readonly Image[] selections = new Image[30];
        private readonly int[] slotIndices = new int[30];
        private readonly List<Button> bagSlots = new List<Button>();
        private readonly Dictionary<FoodItem, Sprite> icons = new Dictionary<FoodItem, Sprite>();
        private readonly List<Sprite> owned = new List<Sprite>();
        private Sprite paperBag;
        private RectTransform deliveryBag;
        private int page;
        private int focusedSlot = -1;
        private RectTransform keyboardFocus;
        private RectTransform selectedHover;
        private int PackFocusIndex => foodSlots.Length;
        private int FirstNoteFocusIndex => PackFocusIndex + 1;
        private int noteReturnSlot = -1;
        private readonly List<Image> focusEdges = new List<Image>(4);
        private static readonly Color FocusColor = new Color32(249, 143, 31, 255);
        private static readonly Color SelectedFocusColor = new Color32(187, 100, 16, 255);
        private bool subscribed;
        private RectTransform foodDetailsPanel;
        private Text foodDetailsText;
        private readonly Image[] detailIcons=new Image[11];
        private readonly Text[] detailNames=new Text[11],detailCounts=new Text[11];
        private readonly Dictionary<BurgerIngredient,Sprite> ingredientIcons=new Dictionary<BurgerIngredient,Sprite>();
        private int detailRows;
        private CookAndRun.Delivery.Stage1OrderBoard packingOrders;
        private GameObject packingOrderTab;
        private readonly List<Text> bagNoteLabels=new List<Text>();
        private readonly List<Button> noteButtons=new List<Button>();
        private KitchenInventoryView coveredKitchenInventory;
        /// <summary>안내/배치 담당 읽기: 기존 포장 인벤토리와 실제 음식 상세 영역. 초기화 전 null이며 음식 상태는 변경하지 않는다.</summary>
        public RectTransform InventoryRect => panel==null?null:panel.transform as RectTransform;
        public RectTransform FoodDetailsRect => foodDetailsPanel;
        public RectTransform PackButtonRect => packButton==null?null:packButton.transform as RectTransform;
        internal Button TutorialHomeNote => noteButtons.Count > 1 ? noteButtons[1] : null;
        internal RectTransform PackingOrdersRect => packingOrders != null ? (RectTransform)packingOrders.transform : null;
        internal Button TutorialPackedBag => bagSlots.FindLast(slot => slot.gameObject.activeInHierarchy);
        /// <summary>튜토리얼 표시 담당이 열린 포장창에서 읽는다. 현재 페이지에서 햄버거, 감자튀김, 음료 순으로 아직 선택하지 않은 음식 버튼과 해당 음식을 반환한다.
        /// 빈 칸만 있거나 이미 모두 선택했으면 null이다. 선택 상태와 재고는 변경하지 않는다.</summary>
        internal Button NextTutorialFood(out FoodItem food)
        {
            // Groups와 같은 세 구역(각 10칸)을 화면 위에서 아래로 확인한다.
            for (int i = 0; i < foodSlots.Length; i++)
            {
                int source = slotIndices[i];
                if (source < 0 || source >= owner.State.Count || owner.IsSelected(source)) continue;
                food = owner.State.GetItem(source);
                return foodSlots[i];
            }
            food = default;
            return null;
        }
        private int hoveredSlot = -1;
        private FoodItem detailItem;
        private BurgerRecipe detailBurger;
        /// <summary>포장대 안내 담당이 생성 후 읽는 F 안내 Sprite. 이 View가 해제하므로 외부에서 Destroy하지 않는다.</summary>
        public Sprite DepositSprite { get; private set; }
        /// <summary>포장대 담당이 읽는 C 안내 Sprite. 포장대 근처에서만 월드에 표시하며 이 View가 해제한다.</summary>
        public Sprite OpenSprite { get; private set; }
        /// <summary>설치 담당이 한 번 호출. 현재 State를 즉시 읽어 화면을 만들고 Changed를 구독한다. 비활성화 시 구독을 해제한다.</summary>
        public void Initialize(PackingController controller)
        {
            owner = controller;
            font = CookAndRun.Delivery.DeliveryReadableStyle.GameFont;
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            DepositSprite = Load("DepositPrompt", new Rect(90, 145, 1990, 460), new Vector2(2173, 724));
            paperBag = Load("delivery_food_icons", new Rect(35, 660, 335, 360), new Vector2(1448, 1086));
            var config = Resources.Load<KitchenCookingConfig>("KitchenCookingConfig");
            if (config != null)
            {
                for (int i = 0; i < 4; i++) OwnIcon((FoodItem)((int)FoodItem.ColaCan + i), KitchenFoodSprites.Beverage(config, i));
                OwnIcon(FoodItem.FrenchFries, KitchenFoodSprites.CookedFries(config));
            }
            // 완성 버튼에서 자른 이미지는 불투명 배경이 포장 칸의 선택색을 가린다.
            var burgerIcon = Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork")?.Food("burger");
            if (burgerIcon != null) icons[FoodItem.Burger] = burgerIcon;
            else if (config != null)
                OwnIcon(FoodItem.Burger, KitchenFoodSprites.Crop(config.burgerInventoryTexture, new Rect(1688,230,350,310), new Vector2(2170,725), "PackedBurger"));
            var assembly=Resources.Load<GameObject>("BurgerAssemblyOverlay")?.GetComponentInChildren<BurgerAssemblyController>(true);
            if(assembly!=null)foreach(BurgerIngredient ingredient in Enum.GetValues(typeof(BurgerIngredient))) {
                var sprite=assembly.IngredientArtwork(ingredient);
                if(ingredient==BurgerIngredient.Olives && sprite!=null) {
                    sprite=KitchenFoodSprites.Crop(sprite.texture,new Rect(0,0,sprite.texture.width,sprite.texture.height),new Vector2(sprite.texture.width,sprite.texture.height),"PackingOlives");owned.Add(sprite);
                }
                ingredientIcons[ingredient]=sprite;
            }
            var root = Rect("PackingCanvas", transform, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            canvas = root.gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 15;
            root.gameObject.AddComponent<GraphicRaycaster>();
            var scaler = root.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            var dim = Rect("PackingModalShade", root, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one;
            dim.gameObject.AddComponent<Image>().color = new Color(0,0,0,0.5f); shade = dim.gameObject;
            // Deliver의 배달 가방과 같은 3칸+2칸 배치. 좌측에 미리 표시하고 완성 봉투를 채운다.
            var bag = deliveryBag = Rect("DeliveryBag", root, Vector2.one * 0.5f, new Vector2(-510, 40), new Vector2(700, 467));
            bag.localScale = Vector3.one * .82f;
            Picture(bag, Load("delivery_bag"));
            float[] xs = { -127, 0, 127, -99, 99 }; float[] ys = { 6, 6, 6, -111, -111 };
            for (int i = 0; i < owner.State.BagCapacity; i++)
            {
                int slot = i;
                var rect = Rect("PackedBag" + i, bag, Vector2.one * 0.5f,
                    new Vector2(i < 5 ? xs[i] : (i % 5 - 2) * 100, i < 5 ? ys[i] : -170 - i / 5 * 90), new Vector2(98, 118));
                var image = Picture(rect, paperBag); var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image; image.raycastTarget = true;
                button.onClick.AddListener(() => ShowBag(slot)); bagSlots.Add(button);
            }
            OpenSprite = Load("OpenPrompt", new Rect(65,120,2040,520), new Vector2(2173,724));
            summary = Label("PackingCounts", root, new Vector2(-510, 310), new Vector2(650,60), 26);
            var panelRect = Rect("PackingInventory", root, Vector2.one * 0.5f, new Vector2(600,0), new Vector2(600,900)); panel = panelRect.gameObject;
            Picture(panelRect, Load("PackingPanel"));
            // 제공된 1024×1536 이미지의 5열×2행 슬롯 세 구역 위에 클릭 영역을 얹는다.
            float[] centersX = { 220, 367, 513, 658, 804 };
            float[] edgesTop = { 343, 469, 739, 868, 1141, 1268 };
            float[] edgesBottom = { 432, 557, 830, 958, 1230, 1356 };
            for (int category = 0; category < 3; category++) for (int i = 0; i < 10; i++)
            {
                int slot = category * 10 + i;
                int row = category * 2 + i / 5;
                var rect = PixelRect("PackingFood" + slot, panelRect, centersX[i % 5],
                    (edgesTop[row] + edgesBottom[row]) * .5f, 100, edgesBottom[row] - edgesTop[row] - 4);
                var mark = rect.gameObject.AddComponent<Image>(); mark.color = Color.clear; selections[slot] = mark;
                var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = mark; foodSlots[slot] = button;
                button.transition = Selectable.Transition.None;
                rect.gameObject.AddComponent<PackingFoodHover>().Bind(this, slot);
                var iconRect = Rect("Food", rect, Vector2.one * 0.5f, Vector2.zero, new Vector2(44,44));
                foodIcons[slot] = Picture(iconRect, null);
                button.onClick.AddListener(() =>
                {
                    if (slotIndices[slot] < 0) return;
                    FocusFoodSlot(slot);
                    owner.ToggleSelection(slotIndices[slot]);
                });
            }
            var close = PixelRect("ClosePacking", panelRect, 846, 128, 98, 98);
            var closeImage = close.gameObject.AddComponent<Image>(); closeImage.color = Color.clear;
            var closeButton = close.gameObject.AddComponent<Button>(); closeButton.targetGraphic = closeImage;
            closeButton.onClick.AddListener(() => owner.SetOpen(false));
            var pack = PixelRect("PackSelected", panelRect, 512, 1442, 290, 105);
            // 포장 패널 원본에 이미 버튼 그림이 있다. 클릭 영역만 연결해 이중 테두리/글자를 없앤다.
            var packImage = pack.gameObject.AddComponent<Image>();packImage.color=Color.clear;
            packButton = pack.gameObject.AddComponent<Button>(); packButton.targetGraphic = packImage; packImage.raycastTarget = true;
            packButton.transition = Selectable.Transition.None;
            packButton.onClick.AddListener(() => owner.TryPackSelected());
            pageLabel = Label("PackingPage", panelRect, new Vector2(0,-470), new Vector2(250,40), 22);
            MakeTextButton("PreviousPage", panelRect, new Vector2(-200,-470), "◀", () => { page = Mathf.Max(0,page-1); Refresh(); });
            MakeTextButton("NextPage", panelRect, new Vector2(200,-470), "▶", () => { page = Mathf.Min(PageCount()-1,page+1); Refresh(); });
            message = Label("PackingMessage", root, new Vector2(-510,-220), new Vector2(510,42), 22);
            foodDetailsPanel = Rect("PackingFoodDetails", root, Vector2.one * 0.5f, new Vector2(140, 380), new Vector2(292, 400));
            foodDetailsPanel.pivot = new Vector2(.5f, 1);
            var detailBackground = foodDetailsPanel.gameObject.AddComponent<Image>();
            detailBackground.color = new Color(1f, 0.96f, 0.83f); detailBackground.raycastTarget = false;
            var passthrough = foodDetailsPanel.gameObject.AddComponent<CanvasGroup>();
            passthrough.blocksRaycasts = false; passthrough.interactable = false;
            var outline = foodDetailsPanel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.3f, 0.14f, 0.03f); outline.effectDistance = new Vector2(3, -3);
            foodDetailsText = Label("FoodDescription", foodDetailsPanel, Vector2.zero, new Vector2(310, 360), 26);
            foodDetailsText.alignment = TextAnchor.UpperLeft;
            foodDetailsText.color = new Color(0.2f, 0.09f, 0.02f);
            foodDetailsText.supportRichText = true;
            foodDetailsText.GetComponent<Outline>().enabled = false;
            for(int i=0;i<detailIcons.Length;i++) {
                detailIcons[i]=Picture(Rect("IngredientIcon"+i,foodDetailsPanel,Vector2.one*.5f,Vector2.zero,new Vector2(48,32)),null);
                detailNames[i]=Label("IngredientName"+i,foodDetailsPanel,Vector2.zero,new Vector2(160,36),21);
                detailNames[i].alignment=TextAnchor.MiddleLeft;detailNames[i].color=DeliveryReadableStyle.Ink;
                detailCounts[i]=Label("IngredientCount"+i,foodDetailsPanel,Vector2.zero,new Vector2(48,36),21);
                detailCounts[i].alignment=TextAnchor.MiddleRight;detailCounts[i].color=DeliveryReadableStyle.Ink;
                detailNames[i].GetComponent<Outline>().enabled=detailCounts[i].GetComponent<Outline>().enabled=false;
            }
            foodDetailsPanel.gameObject.SetActive(false);
            BuildBagDetails(root, -510);
            Subscribe(); Refresh(); SetOpen(false);
        }
        private void BuildBagDetails(RectTransform root, float center)
        {
            bagDetailsPanel = Rect("PackedBagDetails", root, Vector2.one * .5f, new Vector2(center, -340), new Vector2(440, 222));
            DeliveryReadableStyle.FramePanel(bagDetailsPanel.gameObject);
            bagDetailsScroll = bagDetailsPanel.gameObject.AddComponent<ScrollRect>();
            bagDetailsScroll.horizontal = false;
            bagDetailsScroll.movementType = ScrollRect.MovementType.Clamped;
            bagDetailsScroll.scrollSensitivity = 26;
            var viewport = Rect("ContentsViewport", bagDetailsPanel, Vector2.one * .5f, new Vector2(0, 26), new Vector2(398, 144));
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            bagDetails = Label("BagContents", viewport, Vector2.zero, viewport.sizeDelta, 22);
            DeliveryReadableStyle.TextStyle(bagDetails, 22);
            bagDetails.GetComponent<Outline>().enabled = false;
            bagDetails.alignment = TextAnchor.UpperLeft;
            var contents = bagDetails.rectTransform;
            contents.anchorMin = contents.anchorMax = contents.pivot = new Vector2(.5f, 1);
            contents.anchoredPosition = Vector2.zero;
            bagDetailsScroll.viewport = viewport;
            bagDetailsScroll.content = contents;
            unpackButton = DeliveryReadableStyle.CreateButton(bagDetailsPanel, "UnpackBag", "봉투 풀기");
            DeliverySharedArtwork.Button(unpackButton);
            var unpackRect = (RectTransform)unpackButton.transform;
            unpackRect.anchorMin = unpackRect.anchorMax = unpackRect.pivot = Vector2.one * .5f;
            unpackRect.sizeDelta = new Vector2(200, 45);
            unpackRect.anchoredPosition = new Vector2(0, -76);
            bagDetailsPanel.gameObject.SetActive(false);
            unpackButton.onClick.AddListener(() =>
            {
                if (!owner.TryUnpack(selectedBagId)) return;
                ClearBagDetails();
            });
        }
        private void OwnIcon(FoodItem kind, Sprite sprite) { icons[kind] = sprite; if (sprite != null && !KitchenFoodSprites.IsSharedBeverage(sprite)) owned.Add(sprite); }
        private Sprite Load(string name, Rect? rect = null, Vector2? sourceSize = null)
        {
            var texture = Resources.Load<Texture2D>("Packing/" + name);
            if (texture == null) { Debug.LogError("포장 이미지 누락: " + name); return null; }
            Rect area = rect ?? new Rect(0,0,texture.width,texture.height);
            Vector2 source = sourceSize ?? new Vector2(texture.width,texture.height);
            var sprite = KitchenFoodSprites.Crop(texture, area, source, name); owned.Add(sprite); return sprite;
        }
        private List<int>[] Groups()
        {
            var groups = new[] { new List<int>(), new List<int>(), new List<int>() };
            for (int i = 0; i < owner.State.Count; i++)
            {
                FoodItem item = owner.State.GetItem(i);
                groups[item == FoodItem.Burger ? 0 : item == FoodItem.FrenchFries ? 1 : 2].Add(i);
            }
            return groups;
        }
        private int PageCount()
        {
            int count = 1; foreach (var group in Groups()) count = Mathf.Max(count, (group.Count + 9) / 10); return count;
        }
        private void Refresh()
        {
            if (owner == null || canvas == null) return;
            page = Mathf.Clamp(page, 0, PageCount()-1);
            var groups = Groups(); int selectedCount = 0;
            for (int i = 0; i < owner.State.Count; i++) if (owner.IsSelected(i)) selectedCount++;
            for (int group = 0; group < 3; group++) for (int i = 0; i < 10; i++)
            {
                int slot = group * 10 + i; int index = page * 10 + i;
                int source = index < groups[group].Count ? groups[group][index] : -1;
                if(slot==hoveredSlot && slotIndices[slot]!=source)HideFoodDetails(slot);
                slotIndices[slot] = source; foodSlots[slot].interactable = source >= 0;
                // 튜토리얼·1~5스테이지 공통: 선택한 햄버거·감자튀김·음료 칸을 진한 주황으로 채워 원화 배경 위에서도 분명히 보이게 한다.
                selections[slot].color = source >= 0 && owner.IsSelected(source) ? SelectedSlotColor : Color.clear;
                Sprite icon = null; if (source >= 0) icons.TryGetValue(owner.State.GetItem(source), out icon);
                foodIcons[slot].sprite = icon; foodIcons[slot].enabled = icon != null;
            }
            if (owner.IsOpen)
            {
                if (focusedSlot < 0 || (focusedSlot < PackFocusIndex && slotIndices[focusedSlot] < 0) ||
                    (focusedSlot == PackFocusIndex && selectedCount == 0))
                    FocusFoodSlot(System.Array.FindIndex(slotIndices, index => index >= 0));
                RefreshFocusColor();
                RefreshSelectedHover();
            }

            // 선택만 바뀌면 상세를 유지하되 포장으로 같은 칸의 음식이 교체되면 즉시 다시 읽는다.
            if (hoveredSlot >= 0) {
                int source=slotIndices[hoveredSlot];
                if(source >= 0 && (owner.State.GetItem(source)!=detailItem || !ReferenceEquals(owner.State.GetBurger(source),detailBurger))) {
                    int slot=hoveredSlot;HideFoodDetails(slot);ShowFoodDetails(slot);
                }
            }
            for (int i = 0; i < bagSlots.Count; i++) bagSlots[i].gameObject.SetActive(i < owner.TotalBagCount);
            summary.text = "배달 가방 " + owner.TotalBagCount + "/" + owner.State.BagCapacity + "  ·  포장 대기 " + owner.State.Count + "개";
            pageLabel.text = (page+1) + " / " + PageCount() + "  ·  선택 " + selectedCount + "개";
            packButton.interactable = selectedCount > 0 && owner.TotalBagCount < owner.State.BagCapacity;
            if(noteButtons.Count > 0 && Stage1Run.Instance is Stage1Run run) {
                var delivery=run.Batch?.Delivery;int carried=delivery?.BagCount??0;
                for(int i=0;i<bagNoteLabels.Count;i++) {
                    string id=i<carried?delivery.PackedBagIds[i]:i-carried<owner.State.Bags.Count?owner.State.Bags[i-carried].Id:null;
                    string note=run.ReadBagNote(id);
                    var label = bagNoteLabels[i];
                    label.text = note.Replace("학년 ", "-");
                    label.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(note));
                }
                for(int i=0;i<noteButtons.Count;i++) {
                    bool chosen=owner.BagNoteRoom==(i==0?0:100+i);
                    noteButtons[i].GetComponentInChildren<Text>().text=(chosen?"● ":"")+NoteCaption(run,i);
                }
            }
        }

        bool EnsureRunLayout()
        {
            if (packingOrders != null) return false;
            var run = Stage1Run.Instance;
            if (run == null || run.Batch == null) return false;

            // 주방 씬이 먼저 로드되더라도 실제 주문이 준비된 뒤 메모지 목록을 한 번만 만든다.
            canvas.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            BuildPackingOrders((RectTransform)canvas.transform, deliveryBag, run);
            bagDetailsPanel.anchoredPosition = new Vector2(deliveryBag.anchoredPosition.x, bagDetailsPanel.anchoredPosition.y);
            return true;
        }

        void BuildPackingOrders(RectTransform root,RectTransform bag,CookAndRun.Delivery.Stage1Run run)
        {
            bag.anchoredPosition=new Vector2(-237,20);bag.localScale=Vector3.one*.62f;
            summary.rectTransform.anchoredPosition=new Vector2(-237,260);summary.rectTransform.sizeDelta=new Vector2(430,60);summary.fontSize=22;
            message.rectTransform.anchoredPosition=new Vector2(-237,-196);message.rectTransform.sizeDelta=new Vector2(430,54);
            var memo=Rect(run.IsSchool ? "SchoolPackingOrder" : run.IsStudio ? "StudioPackingOrder" : "PackingOrder",root,Vector2.one*.5f,new Vector2(-700,130),new Vector2(480,500));
            memo.gameObject.AddComponent<Image>();
            var legacy=Label("Legacy",memo,Vector2.zero,Vector2.one,12);
            var close=Rect("Close",memo,Vector2.one*.5f,Vector2.zero,Vector2.one);close.gameObject.AddComponent<Image>();
            var closeButton=close.gameObject.AddComponent<Button>();
            packingOrders=memo.gameObject.AddComponent<CookAndRun.Delivery.Stage1OrderBoard>();
            packingOrders.Initialize(run,legacy,closeButton);
            packingOrders.SetReadingWidth(480);
            var openOrder = Rect("OpenPackingOrder", root, Vector2.one*.5f, new Vector2(-817,350), new Vector2(228,228f * 204 / 810));
            var openImage = Picture(openOrder, Stage1OrderBoard.CollapsedButtonArtwork);
            openImage.raycastTarget = true;
            var openButton = openOrder.gameObject.AddComponent<Button>();
            openButton.targetGraphic = openImage;
            Stage1OrderBoard.AddRequestKeycap(openOrder);
            openButton.onClick.AddListener(() => SetPackingOrdersOpen(true));
            closeButton.onClick.AddListener(() => SetPackingOrdersOpen(false));
            packingOrderTab = openOrder.gameObject;
            packingOrderTab.SetActive(false);
            Label("NoteHint",root,new Vector2(-695,-155),new Vector2(460,50),23).text=
                run.IsTutorial ? "배달지 메모지" : "다음 봉투에 붙일 배달지 메모";
            for(int i=0;i<6;i++) {
                if (i > 0 && string.IsNullOrEmpty(run.BagNoteDestination(i - 1))) break;
                int room=i==0?0:100+i;
                var button=DeliveryReadableStyle.CreateButton(root,"BagNote"+i,NoteCaption(run,i));
                var r=(RectTransform)button.transform;r.anchorMin=r.anchorMax=Vector2.one*.5f;r.pivot=Vector2.one*.5f;
                r.anchoredPosition=new Vector2(-849+i%3*154,-215-i/3*54);r.sizeDelta=new Vector2(142,44);
                var caption = button.GetComponentInChildren<Text>();
                caption.resizeTextForBestFit = true;
                caption.resizeTextMinSize = 12;
                caption.resizeTextMaxSize = 22;
                if (run.IsTutorial && room == 101)
                    StyleHomeMemo(button, r, caption);
                button.onClick.AddListener(()=>owner.SelectBagNote(room));noteButtons.Add(button);
            }
            foreach(var slot in bagSlots) {
                var label = Label("RoomNote", slot.transform, Vector2.zero, Vector2.one, 26);
                DeliverySharedArtwork.BagTag(label, new Vector2(0,-36), new Vector2(103,31), 26);
                if (run.IsTutorial)
                    label.transform.parent.GetComponent<Image>().color = HomeMemoColor;
                bagNoteLabels.Add(label);
            }
        }

        static readonly Color HomeMemoColor = new Color32(255,225,133,255);

        static void StyleHomeMemo(Button button, RectTransform rect, Text caption)
        {
            rect.sizeDelta = new Vector2(142, 64);
            button.targetGraphic.gameObject.SetActive(false);
            var paper = button.GetComponent<Image>();
            paper.enabled = true;
            paper.color = HomeMemoColor;
            button.targetGraphic = paper;
            var shadow = paper.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.22f,.13f,.05f,.55f);
            shadow.effectDistance = new Vector2(3,-3);
            var tape = Rect("MemoTape",rect,new Vector2(.5f,1),Vector2.zero,new Vector2(46,12));
            tape.localRotation = Quaternion.Euler(0,0,6);
            var tapeImage = tape.gameObject.AddComponent<Image>();
            tapeImage.color = new Color32(245,214,162,255);
            tapeImage.raycastTarget = false;
            caption.resizeTextMaxSize = 27;
        }
        internal void MoveFoodFocus(int horizontal, int vertical)
        {
            if (focusedSlot < 0) return;
            if (focusedSlot >= FirstNoteFocusIndex)
            {
                MoveNoteFocus(horizontal, vertical);
                return;
            }
            if (focusedSlot == PackFocusIndex)
            {
                if (vertical < 0)
                    FocusFoodSlot(System.Array.FindLastIndex(slotIndices, index => index >= 0));
                else if (horizontal < 0)
                    FocusNearestNote();
                return;
            }
            const int columns = 5;
            int row = focusedSlot / columns, column = focusedSlot % columns;
            int best = -1, bestDistance = int.MaxValue;
            for (int slot = 0; slot < slotIndices.Length; slot++)
            {
                if (slotIndices[slot] < 0) continue;
                int dx = slot % columns - column, dy = slot / columns - row;
                if (horizontal != 0 ? dy != 0 || dx * horizontal <= 0 : dy * vertical <= 0) continue;
                int distance = horizontal != 0 ? Mathf.Abs(dx) : Mathf.Abs(dy) * columns + Mathf.Abs(dx);
                if (distance >= bestDistance) continue;
                best = slot;
                bestDistance = distance;
            }
            if (best >= 0) FocusFoodSlot(best);
            else if (horizontal < 0) FocusNearestNote();
            else if (vertical > 0 && System.Array.Exists(slotIndices, index => index >= 0 && owner.IsSelected(index)))
                FocusFoodSlot(PackFocusIndex);
        }

        void FocusNearestNote()
        {
            if (noteButtons.Count == 0) return;
            noteReturnSlot = focusedSlot;
            float y = keyboardFocus.position.y;
            int nearest = 0;
            for (int i = 1; i < noteButtons.Count; i++)
            {
                var target = noteButtons[i].transform.position;
                var current = noteButtons[nearest].transform.position;
                float dy = Mathf.Abs(target.y - y);
                float best = Mathf.Abs(current.y - y);
                if (dy < best || (Mathf.Approximately(dy, best) && target.x > current.x)) nearest = i;
            }
            FocusFoodSlot(FirstNoteFocusIndex + nearest);
        }

        void MoveNoteFocus(int horizontal, int vertical)
        {
            const int columns = 3;
            int index = focusedSlot - FirstNoteFocusIndex;
            int next = index + horizontal + vertical * columns;
            bool inGrid = next >= 0 && next < noteButtons.Count &&
                (vertical != 0 || next / columns == index / columns);
            if (inGrid) FocusFoodSlot(FirstNoteFocusIndex + next);
            else if (horizontal > 0)
            {
                int slot = noteReturnSlot;
                if (slot < 0 || (slot < PackFocusIndex && slotIndices[slot] < 0))
                    slot = System.Array.FindIndex(slotIndices, index => index >= 0);
                FocusFoodSlot(slot);
            }
        }

        internal void ToggleFocusedFood()
        {
            if (focusedSlot < 0) return;
            if (focusedSlot >= FirstNoteFocusIndex)
            {
                noteButtons[focusedSlot - FirstNoteFocusIndex].onClick.Invoke();
                return;
            }
            if (focusedSlot == PackFocusIndex)
            {
                packButton.onClick.Invoke();
                return;
            }
            int item = slotIndices[focusedSlot];
            if (!owner.ToggleSelection(item) || !owner.IsSelected(item)) return;

            const int slotsPerCategory = 10;
            int nextCategory = (focusedSlot / slotsPerCategory + 1) * slotsPerCategory;
            for (int slot = nextCategory; slot < slotIndices.Length; slot++)
            {
                int nextItem = slotIndices[slot];
                if (nextItem < 0 || owner.IsSelected(nextItem)) continue;
                FocusFoodSlot(slot);
                break;
            }
        }

        internal void FocusNextBag()
        {
            const int burgerSlots = 10;
            int firstBurger = System.Array.FindIndex(slotIndices, 0, burgerSlots, index => index >= 0);
            if (firstBurger < 0 && page > 0 && Groups()[0].Count > 0)
            {
                page = 0;
                Refresh();
                firstBurger = System.Array.FindIndex(slotIndices, 0, burgerSlots, index => index >= 0);
            }
            FocusFoodSlot(firstBurger >= 0 ? firstBurger : System.Array.FindIndex(slotIndices, index => index >= 0));
        }

        private void FocusFoodSlot(int slot)
        {
            focusedSlot = slot;
            if (slot < 0)
            {
                if (keyboardFocus != null) keyboardFocus.gameObject.SetActive(false);
                return;
            }
            Transform target = slot >= FirstNoteFocusIndex ? noteButtons[slot - FirstNoteFocusIndex].transform :
                slot == PackFocusIndex ? packButton.transform : foodSlots[slot].transform;
            if (keyboardFocus == null)
            {
                keyboardFocus = CreateFocusBorder("PackingKeyboardFocus", target, FocusColor, focusEdges);
            }
            keyboardFocus.SetParent(target, false);
            keyboardFocus.anchorMin = Vector2.zero;
            keyboardFocus.anchorMax = Vector2.one;
            keyboardFocus.offsetMin = keyboardFocus.offsetMax = Vector2.zero;
            keyboardFocus.SetAsLastSibling();
            keyboardFocus.gameObject.SetActive(true);
            RefreshFocusColor();
            RefreshSelectedHover();
        }
        void RefreshFocusColor()
        {
            bool selected = focusedSlot >= 0 && focusedSlot < PackFocusIndex &&
                slotIndices[focusedSlot] >= 0 && owner.IsSelected(slotIndices[focusedSlot]);
            foreach (var edge in focusEdges) edge.color = selected ? SelectedFocusColor : FocusColor;
        }

        void RefreshSelectedHover()
        {
            bool visible = hoveredSlot >= 0 && hoveredSlot != focusedSlot &&
                slotIndices[hoveredSlot] >= 0 && owner.IsSelected(slotIndices[hoveredSlot]);
            if (!visible)
            {
                if (selectedHover != null) selectedHover.gameObject.SetActive(false);
                return;
            }
            var target = foodSlots[hoveredSlot].transform;
            if (selectedHover == null)
                selectedHover = CreateFocusBorder("SelectedHover", target, SelectedFocusColor);
            selectedHover.SetParent(target, false);
            selectedHover.SetAsLastSibling();
            selectedHover.gameObject.SetActive(true);
        }

        static RectTransform CreateFocusBorder(string name, Transform parent, Color color, List<Image> edges = null)
        {
            var border = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero);
            border.anchorMin = Vector2.zero;
            border.anchorMax = Vector2.one;
            border.offsetMin = border.offsetMax = Vector2.zero;
            AddFocusEdge(border, Vector2.zero, Vector2.right, new Vector2(0, 5), color, edges);
            AddFocusEdge(border, Vector2.up, Vector2.one, new Vector2(0, -5), color, edges);
            AddFocusEdge(border, Vector2.zero, Vector2.up, new Vector2(5, 0), color, edges);
            AddFocusEdge(border, Vector2.right, Vector2.one, new Vector2(-5, 0), color, edges);
            return border;
        }

        static void AddFocusEdge(RectTransform border, Vector2 min, Vector2 max, Vector2 inward, Color color, List<Image> edges)
        {
            var edge = new GameObject("Edge", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            edge.transform.SetParent(border, false);
            edge.rectTransform.anchorMin = min;
            edge.rectTransform.anchorMax = max;
            edge.rectTransform.offsetMin = Vector2.Min(Vector2.zero, inward);
            edge.rectTransform.offsetMax = Vector2.Max(Vector2.zero, inward);
            edge.raycastTarget = false;
            edge.color = color;
            edges?.Add(edge);
        }

        internal void ReadOrderShortcuts()
        {
            if (packingOrders == null) return;
            if (UnityEngine.InputSystem.Keyboard.current?.rKey.wasPressedThisFrame == true)
                SetPackingOrdersOpen(!packingOrders.gameObject.activeSelf);
            else
                packingOrders.ReadTabShortcut(sectionNumbers: true);
        }

        private void SetPackingOrdersOpen(bool open)
        {
            packingOrders.gameObject.SetActive(open);
            packingOrderTab.SetActive(!open);
            if (open) packingOrders.Refresh();
        }
        static string NoteCaption(Stage1Run run, int index)
        {
            if (index == 0) return "없음";
            if (run.IsSchool) return "1-" + index;
            return run.BagNoteLabel(run.BagNoteDestination(index - 1));
        }
        /// <summary>오른쪽 포장대 슬롯 hover/focus 담당. 현재 페이지의 실제 버거 기록/음료 종류를 읽기만 한다.</summary>
        public void ShowFoodDetails(int visibleSlot)
        {
            if (owner == null || !owner.IsOpen || visibleSlot < 0 || visibleSlot >= slotIndices.Length) return;
            if(hoveredSlot==visibleSlot && foodDetailsPanel.gameObject.activeSelf)return;
            int source = slotIndices[visibleSlot];
            if (source < 0 || source >= owner.State.Count) return;
            hoveredSlot = visibleSlot;
            FoodItem item = owner.State.GetItem(source);
            foodDetailsText.text="<b>"+Name(item)+"</b>";
            detailRows=0;
            var burger = owner.State.GetBurger(source);
            detailItem=item;detailBurger=burger;
            if (item == FoodItem.Burger && burger != null)
            {
                foodDetailsText.text+="\n구성 재료";
                var shown = new HashSet<BurgerIngredient>();
                foreach (var ingredient in burger.Layers)
                    if (shown.Add(ingredient))AddDetailRow(ingredientIcons.TryGetValue(ingredient,out var icon)?icon:null,BurgerRecipe.GetIngredientName(ingredient),burger.CountOf(ingredient));
            }
            else if (item == FoodItem.Burger)foodDetailsText.text+="\n저장된 재료 기록이 없습니다.";
            else AddDetailRow(icons.TryGetValue(item,out var icon)?icon:null,Name(item),1);
            for(int i=0;i<detailIcons.Length;i++){bool show=i<detailRows;detailIcons[i].gameObject.SetActive(show);detailNames[i].gameObject.SetActive(show);detailCounts[i].gameObject.SetActive(show);}
            foodDetailsPanel.gameObject.SetActive(true);
            RefreshSelectedHover();
            LayoutFoodDetails();
        }
        private void AddDetailRow(Sprite icon,string label,int count)
        {
            int i=detailRows++;detailIcons[i].sprite=icon;detailIcons[i].enabled=icon!=null;
            detailNames[i].text=label;detailCounts[i].text="× "+count;
        }
        /// <summary>슬롯에서 벗어나거나 창/페이지가 바뀔 때 호출. 다른 슬롯으로 이미 이동했다면 새 상세는 닫지 않는다.</summary>
        public void HideFoodDetails(int visibleSlot)
        {
            if (visibleSlot != hoveredSlot) return;
            hoveredSlot = -1;
            RefreshSelectedHover();
            if (foodDetailsPanel != null) foodDetailsPanel.gameObject.SetActive(false);
            if(foodDetailsText!=null)foodDetailsText.text="";
            detailRows=0;
        }
        private void LateUpdate()
        {
            if (owner == null || !owner.IsOpen) return;
            if (EnsureRunLayout()) Refresh();
            if (Stage1Run.Instance?.IsTutorial == true && DeliveryUiLayout.Visible(DeliveryUiLayout.GuideCard))
            {
                var root = (RectTransform)canvas.transform;
                float left = DeliveryUiLayout.Bounds(DeliveryUiLayout.GuideCard, root).xMax + 16;
                float available = Mathf.Max(1, root.rect.xMax - 16 - left);
                float scale = Mathf.Min(1, available / InventoryRect.rect.width);
                InventoryRect.localScale = Vector3.one * scale;
                InventoryRect.anchoredPosition = new Vector2(left + InventoryRect.rect.width * scale * .5f, 0);
            }
            if (packingOrders != null) packingOrders.Refresh();
            if (hoveredSlot >= 0) LayoutFoodDetails();
        }
        private void LayoutFoodDetails()
        {
            float height=80+detailRows*38;
            foodDetailsPanel.sizeDelta=new Vector2(292,height);
            var header=foodDetailsText.rectTransform;header.anchorMin=header.anchorMax=header.pivot=new Vector2(.5f,1);
            header.anchoredPosition=new Vector2(0,-14);header.sizeDelta=new Vector2(260,62);foodDetailsText.fontSize=22;
            for(int i=0;i<detailRows;i++) {
                foreach(var rect in new[]{detailIcons[i].rectTransform,detailNames[i].rectTransform,detailCounts[i].rectTransform})rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);
                float y=-86-i*38;
                detailIcons[i].rectTransform.anchoredPosition=new Vector2(-110,y);
                detailNames[i].rectTransform.anchoredPosition=new Vector2(-6,y);
                detailCounts[i].rectTransform.anchoredPosition=new Vector2(107,y);
            }
        }
        /// <summary>포장 컨트롤러: 실제 저장 전에 현재 선택된 음식의 표시 자료만 복사한다. 상태는 변경하지 않는다.</summary>
        public CookAndRun.Feedback.PackingSnapshot CapturePacking()
        {
            var selectedIcons=new List<Image>();
            for(int i=0;i<foodIcons.Length;i++)if(slotIndices[i]>=0&&owner.IsSelected(slotIndices[i]))selectedIcons.Add(foodIcons[i]);
            return CookAndRun.Feedback.GameFeedback.CapturePacking(selectedIcons,PackButtonRect,paperBag,(RectTransform)panel.transform);
        }
        /// <summary>포장 컨트롤러: 저장 성공/화면 갱신 뒤 실제 새 봉투 칸에 효과를 연결한다. 잘못된 칸은 무시한다.</summary>
        public void PlayPacking(CookAndRun.Feedback.PackingSnapshot snapshot, int bagIndex)
        {
            if(bagIndex>=0&&bagIndex<bagSlots.Count)CookAndRun.Feedback.GameFeedback.Pack(snapshot,(RectTransform)bagSlots[bagIndex].transform);
        }
        private void ShowBag(int index)
        {
            HideFoodDetails(hoveredSlot);
            if(index>=0&&index<bagSlots.Count)CookAndRun.Feedback.GameFeedback.Pulse((RectTransform)bagSlots[index].transform);
            var run=CookAndRun.Delivery.Stage1Run.Instance;
            var delivery=run?.Batch?.Delivery;
            int carried=delivery?.BagCount??0;
            if(index<carried) {
                var ids=delivery.PackedBagIds;
                ShowBagDetails(ids[index], "봉투 " + (index+1) + " 내용\n" + DeliveryJudge.Describe(delivery.ReadBag(ids[index]).contents));
                return;
            }
            int slotNumber=index+1;
            index-=carried;
            if (index < 0 || index >= owner.State.Bags.Count) return;
            var bag = owner.State.Bags[index];
            var text = new StringBuilder("봉투 " + slotNumber + " 내용\n");
            foreach (var food in bag.Contents)
            {
                text.Append(Name(food.Item));
                if (food.Burger != null)
                {
                    text.Append(" (");
                    for (int i = 0; i < food.Burger.Layers.Count; i++)
                    { if (i > 0) text.Append(", "); text.Append(BurgerRecipe.GetIngredientName(food.Burger.Layers[i])); }
                    text.Append(")");
                }
                text.Append("  ");
            }
            ShowBagDetails(bag.Id, text.ToString());
        }
        private void ShowBagDetails(string id, string text)
        {
            selectedBagId = id;
            message.text = "";
            bagDetails.text = text;
            bagDetails.rectTransform.sizeDelta = new Vector2(bagDetailsScroll.viewport.rect.width,
                Mathf.Max(bagDetailsScroll.viewport.rect.height, bagDetails.preferredHeight + 4));
            bagDetailsPanel.gameObject.SetActive(true);
            bagDetailsScroll.StopMovement();
            bagDetails.rectTransform.anchoredPosition = Vector2.zero;
        }
        private void ClearBagDetails()
        {
            selectedBagId = null;
            bagDetailsPanel.gameObject.SetActive(false);
            bagDetails.text = "";
        }
        private static string Name(FoodItem item)
        {
            switch (item)
            {
                case FoodItem.Burger: return "햄버거";
                case FoodItem.FrenchFries: return "감자튀김";
                case FoodItem.ColaCan: return "일반 콜라 캔";
                case FoodItem.ColaBottle: return "일반 콜라 페트";
                case FoodItem.ZeroColaCan: return "제로 콜라 캔";
                case FoodItem.ZeroColaBottle: return "제로 콜라 페트";
                default: return item.ToString();
            }
        }
        /// <summary>컨트롤러 담당이 열기/닫기 직후 호출. 원래 인벤토리와 데이터는 건드리지 않고 포장 모달만 표시한다.</summary>
        public void SetOpen(bool open)
        {
            HideFoodDetails(hoveredSlot);
            if (canvas != null) canvas.enabled = open;
            if (panel != null) panel.SetActive(open);
            if (shade != null) shade.SetActive(open);
            if (open)
            {
                EnsureRunLayout();
                coveredKitchenInventory = FindFirstObjectByType<KitchenInventoryView>();
                coveredKitchenInventory?.SetCoveredByPacking(true);
                Refresh();
            }
            else
            {
                FocusFoodSlot(-1);
                RestoreKitchenInventory();
                if (bagDetailsPanel != null) ClearBagDetails();
            }
        }
        /// <summary>컨트롤러가 포장 창 표시 상태를 전달한다. 닫힌 동안 가방과 포장 인벤토리 전체를 숨기며 데이터는 유지한다.</summary>
        public void SetHudVisible(bool visible) { if(!visible)HideFoodDetails(hoveredSlot);if (canvas != null) canvas.enabled = visible; }
        /// <summary>입력 결과 담당이 성공/실패 안내 문장을 전달. null은 빈 문장으로 처리한다.</summary>
        public void ShowMessage(string text) { if (message != null) message.text = text ?? ""; }
        private void Subscribe() { if (owner != null && !subscribed) { owner.Changed += Refresh; subscribed = true; } }
        private void OnEnable() { Subscribe(); if (canvas != null) Refresh(); }
        private void OnDisable() { HideFoodDetails(hoveredSlot);RestoreKitchenInventory();if (owner != null && subscribed) owner.Changed -= Refresh; subscribed = false; }
        private void RestoreKitchenInventory()
        {
            if(coveredKitchenInventory!=null)coveredKitchenInventory.SetCoveredByPacking(false);
            coveredKitchenInventory=null;
        }
        private void OnDestroy() { foreach (var sprite in owned) if (sprite != null) Destroy(sprite); }
        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent,false);
            rect.anchorMin = rect.anchorMax = anchor; rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
        private static RectTransform PixelRect(string name, Transform parent, float x, float y, float width, float height)
            => Rect(name,parent,Vector2.one*0.5f,new Vector2(x-512,768-y)*(600f/1024),new Vector2(width,height)*(600f/1024));
        private static Image Picture(RectTransform rect, Sprite sprite)
        { var image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false; return image; }
        private Text Label(string name, Transform parent, Vector2 position, Vector2 size, int fontSize)
        {
            var text = Rect(name,parent,Vector2.one*0.5f,position,size).gameObject.AddComponent<Text>();
            text.font=font; text.fontSize=fontSize; text.alignment=TextAnchor.MiddleCenter; text.color=new Color(1,0.96f,0.8f); text.raycastTarget=false;
            text.gameObject.AddComponent<Outline>().effectDistance=new Vector2(1,-1); return text;
        }
        private void MakeTextButton(string name, Transform parent, Vector2 position, string label, Action action)
        {
            var button = DeliveryReadableStyle.CreateButton(parent, name, label);
            DeliverySharedArtwork.Button(button);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(100,40);
            button.onClick.AddListener(() => action());
        }
    }
}
