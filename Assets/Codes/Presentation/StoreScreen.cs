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
        public const string AutoPattyDescription = "구운 패티 → 트레이";
        /// <summary>상점/편집 미리보기에서 공통으로 사용하는 자동 감자튀김 기계 설명 문구.</summary>
        public const string AutoFryDescription = "튀긴 감자 → 포장대";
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
            /// <summary>상점과 편집 미리보기에서 쓰는 제목. 강화 장비에만 영구 보유 레벨(미강화는 0)을 붙인다.</summary>
            public string TitleAtLevel(int owned, string fallbackName = "장비")
            {
                string name = string.IsNullOrEmpty(catalogTitle) ? fallbackName : catalogTitle;
                return IsUpgrade(id) ? $"{name} - Lv. {owned}" : name;
            }
            /// <summary>상점과 편집 미리보기에서 구매 가능 여부와 별개로 표시할 버튼 문구. 완료 상태는 비활성으로 표시한다.</summary>
            public string ActionLabel(bool complete)
            {
                if (IsUpgrade(id)) return complete ? "최대 레벨" : "강화하기";
                return complete ? "설치 완료" : "설치하기";
            }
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
        Product[] cachedProducts;
        Button cachedBack;
        Vector2 lastLayoutSize;
        bool layoutDirty = true;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetDialogue() => nextDialogue = 0;
        void Start()
        {
            foreach (var p in products)
            {
                var frame = p.card.Find("CasualFrame")?.GetComponent<Graphic>();
                if (frame != null) frame.raycastTarget = true;
                BindHint(p.card.gameObject, p);
                foreach (var button in p.card.GetComponentsInChildren<Button>(true)) BindHint(button.gameObject, p);
            }
            if (dialogueText == null || merchantLines == null || merchantLines.Length == 0) return;
            dialogueText.text = merchantLines[nextDialogue % merchantLines.Length];
            nextDialogue = (nextDialogue + 1) % merchantLines.Length;
        }
        void BindHint(GameObject target, Product product)
        {
            var hint = target.AddComponent<StoreProductHint>();
            hint.store = this;
            hint.product = product;
        }

        internal void DescribeProduct(Product product)
        {
            if (!IsCatalogOpen || dialogueText == null) return;
            dialogueText.text = product.id switch
            {
                ProgressionSettings.SpatulaId => "손님이 줄을 섰네요! 패티 굽는 시간부터 줄여 볼까요?",
                ProgressionSettings.FryerSpeedMachineId => "버거는 다 됐는데 감자가 아직이죠? 이 튀김기가 빨라요.",
                ProgressionSettings.PattyBurnGuardId => "콜라 챙기다 패티 태웠죠? 다 익은 뒤 꺼낼 여유가 생겨요.",
                ProgressionSettings.FryBurnGuardId => "버거 쌓느라 바쁘죠? 감자가 다 익어도 조금 더 버텨요.",
                ProgressionSettings.AutoPattyMachineId => "패티는 여기 맡겨요. 다 구우면 트레이에 차곡차곡 쌓아 줘요.",
                ProgressionSettings.AutoFryMachineId => "감자 튀기고 포장대까지! 그동안 봉투를 챙겨요.",
                _ => product.catalogDescription
            };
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
                layoutDirty = true;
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
            wallet.text = "보유 금액\n" + session.Wallet.ToString("N0") + "원";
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
                bool maximum = offer != null && owned >= offer.maxLevel;
                int? price = offer?.GetNextPrice(owned);
                product.title.text = product.TitleAtLevel(owned, offer?.displayName ?? "장비");
                product.price.text = maximum ? "" : price.HasValue ? price.Value.ToString("N0") + "원" : "가격 미정";
                product.description.text = product.previewOnly ? product.catalogDescription : Description(product.id, owned, applied, offer?.maxLevel ?? ProgressionSettings.MaxUpgradeLevel);
                product.buyLabel.text = product.previewOnly || offer == null ? "준비 중" : product.ActionLabel(maximum);
                product.buy.interactable = ready && IsCatalogOpen && !product.previewOnly && price.HasValue && session.Wallet >= price.Value;
                if (product.appliedLevelLabel != null)
                {
                    bool canChooseLevel = owned >= 2;
                    product.lowerLevel.gameObject.SetActive(canChooseLevel);
                    product.higherLevel.gameObject.SetActive(canChooseLevel);
                    product.appliedLevelLabel.gameObject.SetActive(canChooseLevel);
                    if (product.levelBackground != null) product.levelBackground.gameObject.SetActive(canChooseLevel);
                    product.appliedLevelLabel.text = $"적용 단계 {applied}";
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
        /// <summary>상점/편집 미리보기의 시간 표시 전용 조회. 적용 중인 시간과 다음 구매로 해금할 단계의 시간을 초 단위로 읽는다. 최대 보유 시 현재 효과만 표시한다.</summary>
        public string GetUpgradeDescription(string id, int owned, int applied, int maximum)
        {
            if (cooking == null || !IsUpgrade(id)) return "";
            bool burnGuard = id == ProgressionSettings.PattyBurnGuardId || id == ProgressionSettings.FryBurnGuardId;
            string current = (burnGuard ? "완성 후 여유\n" : "") + $"{EffectSeconds(id, applied):0.#}초";
            if (owned >= maximum) return current;
            int next = owned + 1;
            string level = applied == owned ? "" : $"{next}단계 ";
            return $"{current} → {level}{EffectSeconds(id, next):0.#}초";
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
            if (!IsUpgrade(id))
                message.text = success ? "설치 완료! 다음 조리부터 사용할 수 있어요." : "지금은 설치할 수 없습니다.";
            else if (!success)
                message.text = "지금은 강화할 수 없습니다.";
            else
                message.text = GameplayLoadingBridge.ShopSession.GetPurchaseLevel(id) >= 2
                    ? "강화 완료! 적용할 단계를 골라 주세요." : "강화 완료! 다음 조리부터 사용할 수 있어요.";
            if (success) CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.PurchaseSuccess);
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
            float badgeWidth = Mathf.Min(375, area.x * .42f);
            Place(walletBadge, new Vector2(-24, -14), new Vector2(badgeWidth, badgeWidth * 576 / 2121));
            SetTextSize(wallet, 31, 18);
            backRect.anchorMin = backRect.anchorMax = backRect.pivot = Vector2.one;
            float backWidth = Mathf.Min(192, badgeWidth);
            Place(backRect, new Vector2(-24, -28 - walletBadge.rect.height), new Vector2(backWidth, backWidth * 528 / 1980));
            var titleRect = heading.rectTransform;
            titleRect.anchorMin = titleRect.anchorMax = titleRect.pivot = new Vector2(0, 1);
            float titleWidth = Mathf.Min(298, area.x * .39f);
            Place(titleRect, new Vector2(24, -16), new Vector2(titleWidth, titleWidth * 763 / 2061));
            message.rectTransform.anchorMin = message.rectTransform.anchorMax = Vector2.zero;
            message.rectTransform.pivot = new Vector2(0, .5f);
            Place(message.rectTransform, new Vector2(24, 26), new Vector2(Mathf.Max(120, area.x - 48), 42));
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
                Rect illustration = StoreRoundedGraphic.ArtworkSlot(p.card.rect);
                Place(p.artwork.rectTransform, illustration.center, illustration.size - Vector2.one * 16);
                Place(p.title.rectTransform, new Vector2(0, portrait ? 272 : 82), new Vector2(486, portrait ? 126 : 54));
                Place(p.description.rectTransform, portrait ? new Vector2(0, -25) : new Vector2(56, 1), new Vector2(portrait ? 500 : 398, portrait ? 158 : 94));
                Place(p.price.rectTransform, portrait ? new Vector2(0, -220) : new Vector2(-200, -84), new Vector2(portrait ? 270 : 140, portrait ? 56 : 40));
                Place(p.buyRect, portrait ? new Vector2(0, -285) : new Vector2(183, -84), new Vector2(portrait ? 460 : 176, portrait ? 64 : 44));
                SetTextSize(p.title, portrait ? 48 : 36, portrait ? 44 : 32);
                p.title.verticalOverflow = VerticalWrapMode.Truncate;
                SetTextSize(p.description, portrait ? 54 : 43, portrait ? 39 : 28);
                p.description.color = new Color(.11f, .29f, .20f);
                p.description.lineSpacing = .9f; p.description.verticalOverflow = VerticalWrapMode.Overflow;
                SetTextSize(p.price, portrait ? 46 : 30, portrait ? 42 : 28);
                SetTextSize(p.buyLabel, portrait ? 42 : 30, portrait ? 38 : 26);
                if (p.appliedLevelLabel == null) continue;
                float y = portrait ? -154 : -84;
                Place(p.lowerLevelRect, new Vector2(portrait ? -150 : -115, y), new Vector2(portrait ? 90 : 44, portrait ? 76 : 40));
                Place(p.appliedLevelLabel.rectTransform, new Vector2(portrait ? 0 : -23, y), new Vector2(portrait ? 200 : 134, portrait ? 76 : 40));
                if (p.levelBackground != null) Place(p.levelBackground.rectTransform, p.appliedLevelLabel.rectTransform.anchoredPosition, p.appliedLevelLabel.rectTransform.sizeDelta);
                Place(p.higherLevelRect, new Vector2(portrait ? 150 : 67, y), new Vector2(portrait ? 90 : 44, portrait ? 76 : 40));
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
