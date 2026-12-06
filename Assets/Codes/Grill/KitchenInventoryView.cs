using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Cooking
{
    /// <summary>CookInven 배경과 실제 보관 음식를 화면 중앙 아래에 표시한다. 지급 로직은 보관함에만 있다.</summary>
    public sealed class KitchenInventoryView : MonoBehaviour
    {
        private KitchenPattyInventory inventory;
        private KitchenCookingConfig settings;
        private BurgerDetailsPanel burgerDetails;
        private Image[] icons;
        private Button[] discardButtons;
        private GameRuleUI[] ruleWindows;
        private Sprite croppedFrame, croppedPatty;
        private Sprite[] itemSprites;
        private bool subscribed;
        private CanvasGroup packingVisibility;

        /// <summary>포장 화면이 열리는 동안 조리 보관함 표시와 클릭만 숨긴다. 닫을 때 false로 복원한다.</summary>
        public void SetCoveredByPacking(bool covered)
        {
            if (packingVisibility == null) packingVisibility = gameObject.AddComponent<CanvasGroup>();
            packingVisibility.alpha = covered ? 0 : 1;
            packingVisibility.blocksRaycasts = packingVisibility.interactable = !covered;
        }

        /// <summary>설치 담당이 한 번 호출. 대상 보관함/기존 이미지/레이아웃 설정을 연결하며 아이템은 지급하지 않는다.</summary>
        public void Initialize(KitchenPattyInventory target, KitchenCookingConfig config)
        {
            inventory = target;
            settings = config;
            ruleWindows = FindObjectsByType<GameRuleUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            gameObject.AddComponent<GraphicRaycaster>();
            canvas.sortingOrder = -1; // 기존 페이드 Canvas가 위를 덮도록 유지한다.
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var panel = new GameObject("CookInven", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(transform, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0);
            rect.pivot = new Vector2(0.5f, 0);
            rect.anchoredPosition = new Vector2(0, config.inventoryBottomMargin);
            rect.sizeDelta = config.inventorySize;
            var background = panel.GetComponent<Image>();
            background.raycastTarget = false;
            Sprite source = config.inventoryFrame;
            // 설정과 슬롯 좌표는 원본 PNG(2098×749) 기준이다.
            // Unity의 Max Size/플랫폼 설정으로 축소된 텍스처에는 같은 비율로 변환한다.
            Vector2 textureScale = new Vector2(source.texture.width / 2098f, source.texture.height / 749f);
            Rect originalCrop = config.inventoryTextureRect;
            Rect crop = new Rect(Vector2.Scale(originalCrop.position, textureScale),
                Vector2.Scale(originalCrop.size, textureScale));
            crop.xMin = Mathf.Clamp(crop.xMin, 0, source.texture.width - 1);
            crop.yMin = Mathf.Clamp(crop.yMin, 0, source.texture.height - 1);
            crop.xMax = Mathf.Clamp(crop.xMax, crop.xMin + 1, source.texture.width);
            crop.yMax = Mathf.Clamp(crop.yMax, crop.yMin + 1, source.texture.height);
            croppedFrame = Sprite.Create(source.texture, crop, new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            croppedFrame.name = "CookInven_RuntimeCrop";
            background.sprite = croppedFrame;
            // 배경 비율을 유지하고, 실제 슬롯 내부 중심(원본 텍스처 픽셀)을 기준으로 배치한다.
            float fit = Mathf.Min(config.inventorySize.x / originalCrop.width, config.inventorySize.y / originalCrop.height);
            rect.sizeDelta = originalCrop.size * fit;
            float[] slotCenters = { 178f, 427f, 677f, 925f, 1174f, 1421f, 1668f, 1917f };
            Sprite patty = config.cookedPatty;
            Rect pattyRect = patty.rect;
            croppedPatty = Sprite.Create(patty.texture,
                new Rect(pattyRect.x + 40, pattyRect.y + 6, 431, 203), new Vector2(0.5f, 0.5f), patty.pixelsPerUnit);
            croppedPatty.name = "CookedPatty_RuntimeCrop";
            itemSprites = new Sprite[(int)FoodItem.Burger + 1];
            itemSprites[(int)FoodItem.CookedPatty] = croppedPatty;
            for (int i = 0; i < 4; i++) itemSprites[(int)FoodItem.ColaCan + i] = KitchenFoodSprites.Beverage(config, i);
            itemSprites[(int)FoodItem.FrenchFries] = KitchenFoodSprites.CookedFries(config);
            itemSprites[(int)FoodItem.Burger] = KitchenFoodSprites.Crop(config.burgerInventoryTexture,
                new Rect(1688, 230, 350, 310), new Vector2(2170, 725), "CompletedBurger_Inventory");
            icons = new Image[inventory.Capacity];
            discardButtons = new Button[inventory.Capacity];
            for (int i = 0; i < icons.Length; i++)
            {
                var icon = new GameObject("FoodSlot" + (i + 1), typeof(RectTransform), typeof(Image));
                icon.transform.SetParent(panel.transform, false);
                var ir = (RectTransform)icon.transform;
                ir.anchorMin = ir.anchorMax = new Vector2((slotCenters[i] * textureScale.x - crop.x) / crop.width,
                    (374f * textureScale.y - crop.y) / crop.height);
                ir.sizeDelta = new Vector2(174f * fit * 0.82f, 160f * fit * 0.82f);
                ir.anchoredPosition = Vector2.zero;
                icons[i] = icon.GetComponent<Image>();
                icons[i].sprite = croppedPatty;
                icons[i].preserveAspect = true;
                icons[i].raycastTarget = true;
                var button = icon.AddComponent<Button>();
                button.targetGraphic = icons[i];
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                int slotIndex = i;
                button.onClick.AddListener(() => SelectSlot(slotIndex));
                discardButtons[i] = button;
            }
            Subscribe();
            Refresh(inventory.Count);
        }
        private void SelectSlot(int slotIndex)
        {
            if (inventory == null || Time.timeScale <= 0) return;
            var flow = CookAndRun.Progression.GameFlowController.Instance;
            if (flow != null && flow.IsLoading) return;
            foreach (var window in ruleWindows)
                if (window != null && window.IsOpen) return;
            var hud = CookAndRun.Delivery.Stage1Run.Instance == null ? null : CookAndRun.Delivery.Stage1Run.Instance.hud;
            if (hud != null && hud.ordersPanel.activeInHierarchy) return;
            var burger = inventory.GetBurger(slotIndex);
            if (burger != null)
            {
                if (burgerDetails == null)
                {
                    var details = new GameObject("BurgerDetails", typeof(RectTransform));
                    details.transform.SetParent(transform, false);
                    burgerDetails = details.AddComponent<BurgerDetailsPanel>();
                    burgerDetails.Initialize(settings.burgerDetailsCloseIcon);
                }
                burgerDetails.Show(burger, slotIndex + 1);
                return;
            }
            if (inventory.TryDiscardItem(slotIndex)) { CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Discard); CookAndRun.Feedback.GameFeedback.Pulse(icons[slotIndex].rectTransform); }
        }
        /// <summary>조립 표시 담당: 실제 새 버거 저장 성공 후 호출. 보관함에서 마지막 버거 칸을 찾아 강조하며 아이템을 지급하지 않는다.</summary>
        public static void CelebrateNewestBurger()
        {
            foreach(var view in FindObjectsByType<KitchenInventoryView>(FindObjectsSortMode.None)) {
                if(view.icons==null || view.inventory==null)continue;
                for(int i=view.icons.Length-1;i>=0;i--)if(view.inventory.GetItem(i)==FoodItem.Burger) {
                    CookAndRun.Feedback.GameFeedback.Pulse(view.icons[i].rectTransform);
                    CookAndRun.Feedback.GameFeedback.Celebrate(view.icons[i].rectTransform);break;
                }
            }
        }
        /// <summary>조리 표시 담당: 회수가 거절된 경우 기존 보관함만 강조한다. 재고/용량은 변경하지 않는다.</summary>
        public static void HighlightFull()
        {
            foreach(var view in FindObjectsByType<KitchenInventoryView>(FindObjectsSortMode.None))
                if(view.icons!=null)foreach(var icon in view.icons)CookAndRun.Feedback.GameFeedback.Pulse(icon.rectTransform,new Color(1,.35f,.15f));
        }
        private void OnEnable() { Subscribe(); if (inventory != null && icons != null) Refresh(inventory.Count); }
        private void Subscribe()
        {
            if (inventory == null || subscribed) return;
            inventory.Changed += Refresh;
            subscribed = true;
        }
        private void OnDisable()
        {
            if (inventory != null && subscribed) inventory.Changed -= Refresh;
            subscribed = false;
        }
        private void Refresh(int count)
        {
            if (icons == null) return;
            for (int i = 0; i < icons.Length; i++)
            {
                FoodItem item = inventory.GetItem(i);
                icons[i].sprite = itemSprites[(int)item];
                icons[i].enabled = item != FoodItem.None;
                discardButtons[i].interactable = item != FoodItem.None;
            }
        }
        private void OnDestroy()
        {
            Release(croppedFrame);
            Release(croppedPatty);
            if (itemSprites != null)
                for (int i = (int)FoodItem.ColaCan; i < itemSprites.Length; i++) Release(itemSprites[i]);
        }
        private void Release(Sprite sprite)
        {
            if (sprite == null || KitchenFoodSprites.IsSharedBeverage(sprite)) return;
            if (Application.isPlaying) Destroy(sprite); else DestroyImmediate(sprite);
        }
    }
}
