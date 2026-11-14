using System;
using System.Linq;
using CookAndRun.Cooking;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Presentation
{
    /// <summary>상점 표시와 구매/적용 단계 요청. 재화·저장은 기존 관리자가 소유한다.</summary>
    public sealed class StoreScreen : MonoBehaviour
    {
        /// <summary>상점/편집 미리보기에서 공통으로 사용하는 자동 패티 기계 설명 문구.</summary>
        public const string AutoPattyDescription = "패티를 자동으로 조리하고 트레이로 옮기는 기계";
        /// <summary>상점/편집 미리보기에서 공통으로 사용하는 자동 감자튀김 기계 설명 문구.</summary>
        public const string AutoFryDescription = "감자튀김을 자동으로 조리하고 포장대로 옮기는 기계";
        [Serializable] public sealed class Product
        {
            public string id;
            public RectTransform card;
            public Image artwork;
            public Text title, description, price;
            public Button buy;
            public string catalogTitle;
            [TextArea] public string catalogDescription;
            public bool previewOnly;
            public Button lowerLevel, higherLevel;
            public Text appliedLevelLabel;
            public StoreRoundedGraphic levelBackground;
            [NonSerialized] internal Text buyLabel, lowerLevelLabel, higherLevelLabel;
            [NonSerialized] internal RectTransform buyRect, lowerLevelRect, higherLevelRect;
            internal void CacheUiReferences()
            {
                buyRect = (RectTransform)buy.transform; buyLabel = buy.GetComponentInChildren<Text>(true);
                if (lowerLevel == null || higherLevel == null) return;
                lowerLevelRect = (RectTransform)lowerLevel.transform; higherLevelRect = (RectTransform)higherLevel.transform;
                lowerLevelLabel = lowerLevel.GetComponentInChildren<Text>(true); higherLevelLabel = higherLevel.GetComponentInChildren<Text>(true);
            }
        }
        public RectTransform window;
        public Text heading, wallet, message;
        public Button back;
        public Product[] products;
        public KitchenCookingConfig cooking;
        public Image shopBackdrop, originalComposition;
        public GameObject catalogLayer;
        public Button openShop, closeCatalog;
        public RectTransform walletBadge;
        public bool IsCatalogOpen => catalogLayer != null && catalogLayer.activeSelf;
        public Image merchant;
        public RectTransform merchantOcclusion;
        public Image dialogueBubble;
        public Text dialogueText;
        public string[] merchantLines = {
            "어서 오세요! 필요한 조리도구가 있나요?",
            "좋은 도구가 있으면 요리가 한결 편해지죠!",
            "오늘도 맛있는 햄버거를 만들어 볼까요?",
            "바쁜 주방에는 든든한 기계가 필요하죠!",
            "천천히 둘러보세요. 준비는 제가 도와드릴게요!"
        };
        static int nextDialogue;
        bool leaving;
        RectTransform rootRect, backRect;
        Text backLabel;
        Product[] cachedProducts;
        Button cachedBack;
        Vector2 lastLayoutSize;
        bool layoutDirty = true;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetDialogue() => nextDialogue = 0;
        void Start()
        {
            if (dialogueText == null || merchantLines == null || merchantLines.Length == 0) return;
            dialogueText.text = merchantLines[nextDialogue % merchantLines.Length];
            nextDialogue = (nextDialogue + 1) % merchantLines.Length;
        }
        void OnEnable()
        {
            CacheUiReferences();
            GameplayLoadingBridge.ShopChanged += Refresh;
            SetCatalog(true); Refresh(); Layout();
        }
        void OnDisable() { GameplayLoadingBridge.ShopChanged -= Refresh; }
        void OnValidate() { cachedProducts = null; cachedBack = null; layoutDirty = true; }
        void OnRectTransformDimensionsChange() => layoutDirty = true;
        void LateUpdate()
        {
            CacheUiReferences();
            if (layoutDirty || rootRect.rect.size != lastLayoutSize) Layout();
        }
        void CacheUiReferences()
        {
            if (rootRect == null) rootRect = (RectTransform)transform;
            if (cachedBack != back)
            {
                cachedBack = back; backRect = (RectTransform)back.transform;
                backLabel = back.GetComponentInChildren<Text>(true); layoutDirty = true;
            }
            if (cachedProducts == products) return;
            foreach (var product in products) product.CacheUiReferences();
            cachedProducts = products; layoutDirty = true;
        }
        static bool IsUpgrade(string id) => ProgressionSettings.IsUpgradeable(id);
        void Refresh()
        {
            CacheUiReferences();
            var session = GameplayLoadingBridge.ShopSession;
            var offers = GameplayLoadingBridge.ShopOffers;
            wallet.text = "보유 금액  " + session.Wallet.ToString("N0") + "원";
            bool ready = !leaving && !GameplayLoadingBridge.IsSceneSwitching && !GameplayLoadingBridge.IsTransitionActive &&
                session.LoadingDepth == 0 && !GameplayLoadingBridge.IsSystemMenuOpen && session.State == SessionState.Shop;
            back.interactable = ready;
            if (openShop != null) openShop.interactable = ready && !IsCatalogOpen;
            if (closeCatalog != null) closeCatalog.interactable = ready && IsCatalogOpen;
            foreach (var product in products)
            {
                product.card.gameObject.SetActive(true);
                var offer = offers?.FirstOrDefault(x => x != null && x.id == product.id);
                int owned = session.GetPurchaseLevel(product.id), applied = session.GetAppliedLevel(product.id);
                bool tool = IsUpgrade(product.id), maximum = offer != null && owned >= offer.maxLevel;
                product.title.text = string.IsNullOrEmpty(product.catalogTitle) ? offer?.displayName ?? "상품" : product.catalogTitle;
                product.price.text = offer == null ? "가격 미정" : offer.price.ToString("N0") + "원";
                product.description.text = product.previewOnly ? product.catalogDescription : Description(product.id, owned, applied, offer?.maxLevel ?? ProgressionSettings.MaxUpgradeLevel);
                product.buyLabel.text = product.previewOnly || offer == null ? "준비 중" :
                    maximum ? (tool ? "최대 레벨" : "구매 완료") : tool ? "강화하기" : "구매하기";
                product.buy.interactable = ready && IsCatalogOpen && !product.previewOnly && offer != null && !maximum && session.Wallet >= offer.price;
                if (product.appliedLevelLabel != null)
                {
                    product.appliedLevelLabel.text = owned == 0 ? "미보유" : $"적용 Lv.{applied}";
                    product.lowerLevel.interactable = ready && IsCatalogOpen && applied > 1;
                    product.higherLevel.interactable = ready && IsCatalogOpen && applied < Mathf.Min(ProgressionSettings.MaxUpgradeLevel, owned);
                }
            }
        }
        string Description(string id, int owned, int applied, int maximum)
        {
            if (cooking == null) return "";
            if (IsUpgrade(id)) return GetUpgradeDescription(id, owned, applied, maximum);
            if (id == ProgressionSettings.AutoFryMachineId)
                return AutoFryDescription;
            return AutoPattyDescription;
        }
        /// <summary>상점/편집 미리보기의 시간 표시 전용 조회. 현재 선택 단계와 그 다음 단계의 시간을 조리 설정에서 읽는다. owned는 기존 호출 호환용이며 표시에는 사용하지 않는다.</summary>
        public string GetUpgradeDescription(string id, int owned, int applied, int maximum)
        {
            if (cooking == null || !IsUpgrade(id)) return "";
            string current = $"현재: {EffectSeconds(id, applied):0.#}초";
            return applied >= maximum ? current : $"{current}\n다음 레벨: {EffectSeconds(id, applied + 1):0.#}초";
        }
        float EffectSeconds(string id, int level)
        {
            if (id == ProgressionSettings.SpatulaId) return cooking.PattyCookSeconds(level);
            if (id == ProgressionSettings.FryerSpeedMachineId) return cooking.FryerCookSeconds(level);
            return id == ProgressionSettings.PattyBurnGuardId ? cooking.PattyBurnAfterSeconds(level) : cooking.FryerBurnAfterSeconds(level);
        }
        /// <summary>기존 구매 버튼 연결. 저장/가격/구매 한도 처리는 관리자에게 한 번만 요청한다.</summary>
        public void BuyProduct(string id) => Buy(id);
        public void BuyFryer() => Buy(ProgressionSettings.FryerSpeedMachineId);
        public void BuyPattyMachine() => Buy(ProgressionSettings.AutoPattyMachineId);
        public void BuySpatula() => Buy(ProgressionSettings.SpatulaId);
        void Buy(string id)
        {
            var product = products.FirstOrDefault(x => x.id == id);
            if (leaving || !IsCatalogOpen || product == null || product.previewOnly || !product.buy.interactable) return;
            bool success = GameplayLoadingBridge.TryBuy(id);
            message.text = success ? "구매 완료! 적용 레벨을 선택할 수 있어요." : "지금은 구매할 수 없습니다.";
            if (success) CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Packed);
            else Refresh(); // 성공 시에는 관리자의 ShopChanged가 이미 표시를 갱신한다.
        }
        /// <summary>상점 − 버튼이 영구 상품 ID를 전달한다. 비용 없이 적용 단계를 1 낮추며 범위 밖/전환 중 요청은 무시한다.</summary>
        public void DecreaseAppliedLevel(string id) => ChangeLevel(id, -1);
        /// <summary>상점 + 버튼이 영구 상품 ID를 전달한다. 보유한 최대 3단계 안에서 1 높이며 실패하면 현재 선택을 유지한다.</summary>
        public void IncreaseAppliedLevel(string id) => ChangeLevel(id, 1);
        public void LowerSpatulaLevel() => ChangeLevel(ProgressionSettings.SpatulaId, -1);
        public void HigherSpatulaLevel() => ChangeLevel(ProgressionSettings.SpatulaId, 1);
        public void LowerFryerLevel() => ChangeLevel(ProgressionSettings.FryerSpeedMachineId, -1);
        public void HigherFryerLevel() => ChangeLevel(ProgressionSettings.FryerSpeedMachineId, 1);
        void ChangeLevel(string id, int delta)
        {
            if (leaving || !IsCatalogOpen) return;
            GameplayLoadingBridge.TrySetAppliedLevel(id, GameplayLoadingBridge.ShopSession.GetAppliedLevel(id) + delta);
        }
        /// <summary>기존 스테이지 선택 복귀 요청. 중복 전환을 막고 구매/적용 설정은 유지한다.</summary>
        public void BackToSelection()
        {
            if (leaving || !back.interactable) return;
            leaving = GameplayLoadingBridge.ReturnToStageSelection(); Refresh();
        }
        public void OpenCatalog()
        {
            if (leaving || IsCatalogOpen || openShop == null || !openShop.interactable) return;
            SetCatalog(true); Refresh(); Layout();
        }
        public void CloseCatalog() { SetCatalog(false); Refresh(); }
        void SetCatalog(bool visible)
        {
            layoutDirty = true;
            if (catalogLayer != null) catalogLayer.SetActive(visible);
            if (openShop != null) openShop.gameObject.SetActive(!visible);
        }
        /// <summary>상점 설치/편집 담당이 배치를 명시적으로 갱신할 때 호출한다. 화면만 갱신하며 구매·재고·저장은 변경하지 않는다.</summary>
        public void RefreshLayout() => Layout();
        void Layout()
        {
            if (window == null || shopBackdrop == null || shopBackdrop.sprite == null || walletBadge == null) return;
            CacheUiReferences();
            var area = rootRect.rect.size;
            var art = shopBackdrop.sprite.rect.size;
            var displayed = art * Mathf.Min(area.x / art.x, area.y / art.y);
            shopBackdrop.rectTransform.sizeDelta = displayed;
            LayoutMerchant(displayed);
            if (originalComposition != null) originalComposition.gameObject.SetActive(false);
            if (openShop != null)
                Place((RectTransform)openShop.transform, new Vector2(-displayed.x * .30f, -displayed.y * .28f), new Vector2(360, 64));
            walletBadge.anchorMin = walletBadge.anchorMax = walletBadge.pivot = Vector2.one;
            Place(walletBadge, new Vector2(-24, -24), new Vector2(Mathf.Min(500, area.x - 48), 74));
            backRect.anchorMin = backRect.anchorMax = backRect.pivot = Vector2.one;
            SetTextSize(backLabel, 34, 30);
            backLabel.rectTransform.offsetMin = new Vector2(16, 8); backLabel.rectTransform.offsetMax = new Vector2(-16, -8);
            Place(backRect, new Vector2(-24, -114), new Vector2(Mathf.Min(walletBadge.rect.width, backLabel.preferredWidth + 32), Mathf.Max(44, backLabel.preferredHeight + 16)));
            var titleRect = heading.rectTransform;
            titleRect.anchorMin = titleRect.anchorMax = titleRect.pivot = new Vector2(.5f, 1);
            SetTextSize(heading, area.x < area.y ? 80 : 64, area.x < area.y ? 64 : 48);
            float titleWidth = Mathf.Min(480, area.x - 48);
            float walletLeft = area.x * .5f - 24 - walletBadge.rect.width;
            // 좁은 화면에서만 제목을 복귀 버튼 아래로 내려 금액 표시와 겹치지 않게 한다.
            float titleTop = titleWidth * .5f + 24 > walletLeft ? 114 + backRect.rect.height + 24 : 24;
            Place(titleRect, new Vector2(0, -titleTop), new Vector2(titleWidth, 96));
            message.rectTransform.anchorMin = message.rectTransform.anchorMax = Vector2.zero;
            message.rectTransform.pivot = new Vector2(0, .5f);
            Place(message.rectTransform, new Vector2(24, 18), new Vector2(Mathf.Max(120, area.x - 48), 32));
            if (dialogueBubble != null && dialogueBubble.sprite != null)
            {
                float width = Mathf.Min(480, area.x * .32f);
                float height = width * dialogueBubble.sprite.rect.height / dialogueBubble.sprite.rect.width;
                var position = new Vector2(-displayed.x * .31f, displayed.y * .30f);
                if (merchant != null)
                {
                    var top = merchant.rectTransform.TransformPoint(new Vector3(0, merchant.rectTransform.rect.height * .5f));
                    position = (Vector2)rootRect.InverseTransformPoint(top) + new Vector2(0, height * .5f + 24);
                }
                position.x = Mathf.Clamp(position.x, -area.x * .5f + width * .5f + 16, area.x * .5f - width * .5f - 16);
                position.y = Mathf.Min(position.y, area.y * .5f - height * .5f - 16);
                Place(dialogueBubble.rectTransform, position, new Vector2(width, height));
                SetTextSize(dialogueText, 28, 20);
            }
            LayoutCatalog(area);
            lastLayoutSize = area; layoutDirty = false;
        }
        void LayoutMerchant(Vector2 displayed)
        {
            if (merchant == null || merchantOcclusion == null) return;
            // 카운터 윗선 아래의 하체를 가려 배경과 분리된 캐릭터가 뒤에 서 있도록 한다.
            merchantOcclusion.anchorMin = new Vector2(0, .35f);
            merchantOcclusion.anchorMax = new Vector2(.36f, 1);
            merchantOcclusion.offsetMin = merchantOcclusion.offsetMax = Vector2.zero;
            Place(merchant.rectTransform, new Vector2(displayed.x * .01f, -displayed.y * .26f),
                new Vector2(displayed.x * .31f, displayed.y * .58f));
        }
        void LayoutCatalog(Vector2 area)
        {
            bool portrait = area.x < area.y;
            var size = new Vector2(1240, portrait ? 2480 : 1000);
            float left = -area.x * .5f + area.x * .36f + 12, right = area.x * .5f - 24;
            float top = area.y * .5f - 184, bottom = -area.y * .5f + 48;
            window.sizeDelta = size;
            window.localScale = Vector3.one * Mathf.Max(.05f, Mathf.Min((right - left) / size.x, (top - bottom) / size.y));
            window.anchoredPosition = new Vector2((left + right) * .5f, (top + bottom) * .5f);
            for (int i = 0; i < products.Length; i++)
            {
                var p = products[i]; int row = i / 2, column = i % 2;
                Place(p.card, new Vector2(-300 + column * 600, (portrait ? 710 : 240) - row * (portrait ? 710 : 265)), new Vector2(560, portrait ? 700 : 240));
                Place(p.artwork.rectTransform, portrait ? new Vector2(-200, 250) : new Vector2(-225, 10), portrait ? new Vector2(130, 160) : new Vector2(90, 105));
                Place(p.title.rectTransform, portrait ? new Vector2(60, 245) : new Vector2(45, 73), new Vector2(portrait ? 380 : 430, portrait ? 180 : 84));
                Place(p.description.rectTransform, portrait ? new Vector2(0, 20) : new Vector2(45, -17), new Vector2(portrait ? 500 : 430, portrait ? 260 : 94));
                Place(p.price.rectTransform, portrait ? new Vector2(0, -220) : new Vector2(-220, -88), new Vector2(portrait ? 220 : 100, portrait ? 56 : 40));
                Place(p.buyRect, portrait ? new Vector2(0, -285) : new Vector2(180, -88), new Vector2(portrait ? 460 : 170, portrait ? 64 : 44));
                SetTextSize(p.title, portrait ? 48 : 36, portrait ? 44 : 32);
                p.title.verticalOverflow = VerticalWrapMode.Overflow;
                SetTextSize(p.description, portrait ? 42 : 28, portrait ? 38 : 26);
                p.description.lineSpacing = .9f; p.description.verticalOverflow = VerticalWrapMode.Overflow;
                SetTextSize(p.price, portrait ? 46 : 30, portrait ? 42 : 28);
                SetTextSize(p.buyLabel, portrait ? 42 : 30, portrait ? 38 : 26);
                if (p.appliedLevelLabel == null) continue;
                float y = portrait ? -154 : -88;
                Place(p.lowerLevelRect, new Vector2(portrait ? -150 : -136, y), new Vector2(portrait ? 90 : 44, portrait ? 76 : 40));
                Place(p.appliedLevelLabel.rectTransform, new Vector2(portrait ? 0 : -42, y), new Vector2(portrait ? 200 : 132, portrait ? 76 : 40));
                if (p.levelBackground != null) Place(p.levelBackground.rectTransform, p.appliedLevelLabel.rectTransform.anchoredPosition, p.appliedLevelLabel.rectTransform.sizeDelta);
                Place(p.higherLevelRect, new Vector2(portrait ? 150 : 52, y), new Vector2(portrait ? 90 : 44, portrait ? 76 : 40));
                SetTextSize(p.appliedLevelLabel, portrait ? 42 : 24, portrait ? 38 : 22);
                SetTextSize(p.lowerLevelLabel, portrait ? 46 : 30, portrait ? 42 : 26);
                SetTextSize(p.higherLevelLabel, portrait ? 46 : 30, portrait ? 42 : 26);
                p.lowerLevelLabel.rectTransform.offsetMin = p.higherLevelLabel.rectTransform.offsetMin = new Vector2(4, 1);
                p.lowerLevelLabel.rectTransform.offsetMax = p.higherLevelLabel.rectTransform.offsetMax = new Vector2(-4, -1);
            }
        }
        static void SetTextSize(Text text, int maximum, int minimum)
        {
            if (text == null) return;
            text.resizeTextForBestFit = true; text.fontSize = text.resizeTextMaxSize = maximum; text.resizeTextMinSize = minimum;
        }
        static void Place(RectTransform rect, Vector2 position, Vector2 size) { rect.anchoredPosition = position; rect.sizeDelta = size; }
    }
}
