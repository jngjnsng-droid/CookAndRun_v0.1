using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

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
        private readonly Button[] foodSlots = new Button[30];
        private readonly Image[] foodIcons = new Image[30];
        private readonly Image[] selections = new Image[30];
        private readonly int[] slotIndices = new int[30];
        private readonly List<Button> bagSlots = new List<Button>();
        private readonly Dictionary<FoodItem, Sprite> icons = new Dictionary<FoodItem, Sprite>();
        private readonly List<Sprite> owned = new List<Sprite>();
        private Sprite paperBag;
        private int page;
        private bool subscribed;
        private RectTransform foodDetailsPanel;
        private Text foodDetailsText;
        private int hoveredSlot = -1;
        /// <summary>포장대 안내 담당이 생성 후 읽는 F 안내 Sprite. 이 View가 해제하므로 외부에서 Destroy하지 않는다.</summary>
        public Sprite DepositSprite { get; private set; }
        /// <summary>포장대 담당이 읽는 C 안내 Sprite. 포장대 근처에서만 월드에 표시하며 이 View가 해제한다.</summary>
        public Sprite OpenSprite { get; private set; }
        /// <summary>설치 담당이 한 번 호출. 현재 State를 즉시 읽어 화면을 만들고 Changed를 구독한다. 비활성화 시 구독을 해제한다.</summary>
        public void Initialize(PackingController controller)
        {
            owner = controller;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 24);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            DepositSprite = Load("DepositPrompt", new Rect(90, 145, 1990, 460), new Vector2(2173, 724));
            paperBag = Load("delivery_food_icons", new Rect(35, 660, 335, 360), new Vector2(1448, 1086));
            var config = Resources.Load<KitchenCookingConfig>("KitchenCookingConfig");
            if (config != null)
            {
                for (int i = 0; i < 4; i++) OwnIcon((FoodItem)((int)FoodItem.ColaCan + i), KitchenFoodSprites.Beverage(config, i));
                OwnIcon(FoodItem.FrenchFries, KitchenFoodSprites.CookedFries(config));
                OwnIcon(FoodItem.Burger, KitchenFoodSprites.Crop(config.burgerInventoryTexture, new Rect(1688,230,350,310), new Vector2(2170,725), "PackedBurger"));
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
            var bag = Rect("DeliveryBag", root, Vector2.one * 0.5f, new Vector2(-510, 40), new Vector2(700, 467));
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
            bagDetails = Label("BagContents", root, new Vector2(-510,-410), new Vector2(740,150), 23);
            var panelRect = Rect("PackingInventory", root, Vector2.one * 0.5f, new Vector2(370,0), new Vector2(600,900)); panel = panelRect.gameObject;
            Picture(panelRect, Load("PackingPanel"));
            // 제공된 1024×1536 이미지의 5열×2행 슬롯 세 구역 위에 클릭 영역을 얹는다.
            float[] centersX = { 220, 367, 512, 660, 807 };
            float[] centersY = { 389, 514, 789, 914, 1189, 1314 };
            for (int category = 0; category < 3; category++) for (int i = 0; i < 10; i++)
            {
                int slot = category * 10 + i;
                var rect = PixelRect("PackingFood" + slot, panelRect, centersX[i % 5], centersY[category * 2 + i / 5], 117, 108);
                var mark = rect.gameObject.AddComponent<Image>(); mark.color = Color.clear; selections[slot] = mark;
                var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = mark; foodSlots[slot] = button;
                button.transition = Selectable.Transition.None;
                rect.gameObject.AddComponent<PackingFoodHover>().Bind(this, slot);
                var iconRect = Rect("Food", rect, Vector2.one * 0.5f, Vector2.zero, new Vector2(55,55));
                foodIcons[slot] = Picture(iconRect, null);
                button.onClick.AddListener(() => { if (slotIndices[slot] >= 0) owner.ToggleSelection(slotIndices[slot]); });
            }
            var close = PixelRect("ClosePacking", panelRect, 846, 128, 98, 98);
            var closeImage = close.gameObject.AddComponent<Image>(); closeImage.color = Color.clear;
            var closeButton = close.gameObject.AddComponent<Button>(); closeButton.targetGraphic = closeImage;
            closeButton.onClick.AddListener(() => owner.SetOpen(false));
            var pack = PixelRect("PackSelected", panelRect, 512, 1442, 290, 105);
            var packImage = Picture(pack, Load("PackButton", new Rect(195,140,1780,450), new Vector2(2172,724)));
            packButton = pack.gameObject.AddComponent<Button>(); packButton.targetGraphic = packImage; packImage.raycastTarget = true;
            packButton.onClick.AddListener(() => owner.TryPackSelected());
            pageLabel = Label("PackingPage", panelRect, new Vector2(0,-470), new Vector2(250,40), 22);
            MakeTextButton("PreviousPage", panelRect, new Vector2(-200,-470), "◀", () => { page = Mathf.Max(0,page-1); Refresh(); });
            MakeTextButton("NextPage", panelRect, new Vector2(200,-470), "▶", () => { page = Mathf.Min(PageCount()-1,page+1); Refresh(); });
            message = Label("PackingMessage", root, new Vector2(0,490), new Vector2(1750,60), 26);
            foodDetailsPanel = Rect("PackingFoodDetails", root, Vector2.one * 0.5f, Vector2.zero, new Vector2(350, 400));
            var detailBackground = foodDetailsPanel.gameObject.AddComponent<Image>();
            detailBackground.color = new Color(1f, 0.96f, 0.83f); detailBackground.raycastTarget = false;
            var outline = foodDetailsPanel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.3f, 0.14f, 0.03f); outline.effectDistance = new Vector2(3, -3);
            foodDetailsText = Label("FoodDescription", foodDetailsPanel, Vector2.zero, new Vector2(310, 360), 26);
            foodDetailsText.alignment = TextAnchor.UpperLeft;
            foodDetailsText.color = new Color(0.2f, 0.09f, 0.02f);
            foodDetailsText.supportRichText = true;
            foodDetailsText.GetComponent<Outline>().enabled = false;
            foodDetailsPanel.gameObject.SetActive(false);
            Subscribe(); Refresh(); SetOpen(false);
        }
        private void OwnIcon(FoodItem kind, Sprite sprite) { icons[kind] = sprite; if (sprite != null) owned.Add(sprite); }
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
            HideFoodDetails(hoveredSlot);
            var groups = Groups(); int selectedCount = 0;
            for (int i = 0; i < owner.State.Count; i++) if (owner.IsSelected(i)) selectedCount++;
            for (int group = 0; group < 3; group++) for (int i = 0; i < 10; i++)
            {
                int slot = group * 10 + i; int index = page * 10 + i;
                int source = index < groups[group].Count ? groups[group][index] : -1;
                slotIndices[slot] = source; foodSlots[slot].interactable = source >= 0;
                selections[slot].color = source >= 0 && owner.IsSelected(source) ? new Color(1,0.65f,0.1f,0.65f) : Color.clear;
                Sprite icon = null; if (source >= 0) icons.TryGetValue(owner.State.GetItem(source), out icon);
                foodIcons[slot].sprite = icon; foodIcons[slot].enabled = icon != null;
            }
            for (int i = 0; i < bagSlots.Count; i++) bagSlots[i].gameObject.SetActive(i < owner.TotalBagCount);
            summary.text = "배달 가방 " + owner.TotalBagCount + "/" + owner.State.BagCapacity + "  ·  포장 대기 " + owner.State.Count + "개";
            pageLabel.text = (page+1) + " / " + PageCount() + "  ·  선택 " + selectedCount + "개";
            packButton.interactable = selectedCount > 0 && owner.TotalBagCount < owner.State.BagCapacity;
        }
        /// <summary>오른쪽 포장대 슬롯 hover/focus 담당. 현재 페이지의 실제 버거 기록/음료 종류를 읽기만 한다.</summary>
        public void ShowFoodDetails(int visibleSlot)
        {
            if (owner == null || !owner.IsOpen || visibleSlot < 0 || visibleSlot >= slotIndices.Length) return;
            int source = slotIndices[visibleSlot];
            if (source < 0 || source >= owner.State.Count) return;
            hoveredSlot = visibleSlot;
            FoodItem item = owner.State.GetItem(source);
            var text = new StringBuilder("<b>" + Name(item) + "</b>\n");
            var burger = owner.State.GetBurger(source);
            if (item == FoodItem.Burger && burger != null)
            {
                text.Append("구성 재료\n");
                var shown = new HashSet<BurgerIngredient>();
                foreach (var ingredient in burger.Layers)
                    if (shown.Add(ingredient)) text.Append(BurgerRecipe.GetIngredientName(ingredient))
                        .Append(" × ").Append(burger.CountOf(ingredient)).Append('\n');
            }
            else if (item == FoodItem.Burger) text.Append("저장된 재료 기록이 없습니다.");
            else text.Append("수량 × 1");
            foodDetailsText.text = text.ToString().TrimEnd();
            foodDetailsPanel.gameObject.SetActive(true);
            foodDetailsPanel.SetAsLastSibling();
            LayoutFoodDetails();
        }
        /// <summary>슬롯에서 벗어나거나 창/페이지가 바뀔 때 호출. 다른 슬롯으로 이미 이동했다면 새 상세는 닫지 않는다.</summary>
        public void HideFoodDetails(int visibleSlot)
        {
            if (visibleSlot != hoveredSlot) return;
            hoveredSlot = -1;
            if (foodDetailsPanel != null) foodDetailsPanel.gameObject.SetActive(false);
        }
        private void LateUpdate() { if (hoveredSlot >= 0) LayoutFoodDetails(); }
        private void LayoutFoodDetails()
        {
            var root = (RectTransform)canvas.transform;
            float height = Mathf.Min(root.rect.height - 32, foodDetailsText.preferredHeight + 40);
            foodDetailsPanel.sizeDelta = new Vector2(350, height);
            foodDetailsText.rectTransform.sizeDelta = new Vector2(310, height - 32);
            var panelRect = (RectTransform)panel.transform;
            float x = panelRect.anchoredPosition.x - panelRect.rect.width / 2 - 193;
            float y = panelRect.anchoredPosition.y + panelRect.rect.height / 2 - height / 2;
            foodDetailsPanel.anchoredPosition = new Vector2(
                Mathf.Clamp(x, root.rect.xMin + 191, root.rect.xMax - 191),
                Mathf.Clamp(y, root.rect.yMin + height / 2 + 16, root.rect.yMax - height / 2 - 16));
        }
        private void ShowBag(int index)
        {
            var delivery=CookAndRun.Delivery.Stage1Run.Instance?.Batch?.Delivery;
            int carried=delivery?.BagCount??0;
            if(index<carried) {
                bagDetails.text="봉투 "+(index+1)+" 내용\n"+CookAndRun.Delivery.DeliveryJudge.Describe(delivery.ReadBag(delivery.BagIds[index]).contents);
                return;
            }
            index-=carried;
            if (index < 0 || index >= owner.State.Bags.Count) return;
            var text = new StringBuilder("봉투 " + (index+1) + " 내용\n");
            foreach (var food in owner.State.Bags[index].Contents)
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
            bagDetails.text = text.ToString();
        }
        private static string Name(FoodItem item)
        {
            switch (item)
            {
                case FoodItem.Burger: return "햄버거";
                case FoodItem.FrenchFries: return "감자튀김";
                case FoodItem.ColaCan: return "콜라 캔";
                case FoodItem.ColaBottle: return "콜라 페트";
                case FoodItem.ZeroColaCan: return "제로콜라 캔";
                case FoodItem.ZeroColaBottle: return "제로콜라 페트";
                default: return item.ToString();
            }
        }
        /// <summary>컨트롤러 담당이 열기/닫기 직후 호출. 원래 인벤토리와 데이터는 건드리지 않고 포장 모달만 표시한다.</summary>
        public void SetOpen(bool open) { HideFoodDetails(hoveredSlot); if (canvas != null) canvas.enabled = open; if (panel != null) panel.SetActive(open); if (shade != null) shade.SetActive(open); if (open) Refresh(); }
        /// <summary>컨트롤러가 포장 창 표시 상태를 전달한다. 닫힌 동안 가방과 포장 인벤토리 전체를 숨기며 데이터는 유지한다.</summary>
        public void SetHudVisible(bool visible) { if (canvas != null) canvas.enabled = visible; }
        /// <summary>입력 결과 담당이 성공/실패 안내 문장을 전달. null은 빈 문장으로 처리한다.</summary>
        public void ShowMessage(string text) { if (message != null) message.text = text ?? ""; }
        private void Subscribe() { if (owner != null && !subscribed) { owner.Changed += Refresh; subscribed = true; } }
        private void OnEnable() { Subscribe(); if (canvas != null) Refresh(); }
        private void OnDisable() { if (owner != null && subscribed) owner.Changed -= Refresh; subscribed = false; }
        private void OnDestroy() { foreach (var sprite in owned) if (sprite != null) Destroy(sprite); if (font != null && font.name != "LegacyRuntime") Destroy(font); }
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
            var rect=Rect(name,parent,Vector2.one*0.5f,position,new Vector2(100,40)); var image=rect.gameObject.AddComponent<Image>(); image.color=new Color(0.25f,0.12f,0.04f);
            var button=rect.gameObject.AddComponent<Button>(); button.targetGraphic=image; button.onClick.AddListener(()=>action());
            Label("Label",rect,Vector2.zero,new Vector2(90,35),24).text=label;
        }
    }
}
