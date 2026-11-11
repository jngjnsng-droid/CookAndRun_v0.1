using System;
using System.Linq;
using CookAndRun.Cooking;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Presentation
{
    /// <summary>상점의 표시·구매 요청만 담당한다. 잔액/구매 저장은 기존 A 관리자가 소유한다.</summary>
    public sealed class StoreScreen : MonoBehaviour
    {
        [Serializable] public sealed class Product
        {
            public string id;
            public RectTransform card;
            public Image artwork;
            public Text title, description, price;
            public Button buy;
        }
        public RectTransform window;
        public Text heading, wallet, message;
        public Button back;
        public Product[] products;
        public KitchenCookingConfig cooking;
        [Header("상점 배경과 탁자 안내")]
        public Image shopBackdrop;
        public Image originalComposition;
        public GameObject catalogLayer;
        public Button openShop, closeCatalog;
        public RectTransform walletBadge;
        public Vector2 counterAnchor = new Vector2(.5f, .325f);
        [Range(0, 1)] public float catalogTopAnchor = .43f;
        public bool IsCatalogOpen => catalogLayer != null && catalogLayer.activeSelf;
        [Header("상점 주인 대사: 이미지에는 글자를 넣지 않는다")]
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
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetDialogue() => nextDialogue = 0;
        void Start()
        {
            // 씬의 새 인스턴스에서 한 번만 진행한다. 구매/화면 갱신/재활성화는 대사를 넘기지 않는다.
            if (dialogueText == null || merchantLines == null || merchantLines.Length == 0) return;
            dialogueText.text = merchantLines[nextDialogue % merchantLines.Length];
            nextDialogue = (nextDialogue + 1) % merchantLines.Length;
        }
        void OnEnable()
        {
            GameplayLoadingBridge.ShopChanged += Refresh;
            SetCatalog(false);
            Refresh(); Layout();
        }
        void OnDisable() { GameplayLoadingBridge.ShopChanged -= Refresh; }
        void LateUpdate() => Layout();
        void Refresh()
        {
            wallet.text = "보유 금액  " + GameplayLoadingBridge.ShopSession.Wallet.ToString("N0") + "원";
            bool ready = !leaving && !GameplayLoadingBridge.IsSceneSwitching && !GameplayLoadingBridge.IsTransitionActive &&
                GameplayLoadingBridge.ShopSession.LoadingDepth == 0 && !GameplayLoadingBridge.IsSystemMenuOpen && GameplayLoadingBridge.ShopSession.State == SessionState.Shop;
            back.interactable = ready;
            if (openShop != null) openShop.interactable = ready && !IsCatalogOpen;
            if (closeCatalog != null) closeCatalog.interactable = ready && IsCatalogOpen;
            foreach (var product in products)
            {
                var offer = GameplayLoadingBridge.ShopOffers?.FirstOrDefault(x => x != null && x.id == product.id);
                int level = GameplayLoadingBridge.ShopSession.GetPurchaseLevel(product.id);
                bool upgrade = product.id == ProgressionSettings.SpatulaId;
                bool maximum = offer != null && level >= offer.maxLevel;
                product.title.text = (offer?.displayName ?? "상품 설정 없음") + (upgrade ? $"  Lv.{Mathf.Clamp(level, 0, 5)}/5" : "");
                product.price.text = offer == null ? "-" : offer.price.ToString("N0") + "원";
                product.description.text = Description(product.id, offer?.effectDescription);
                product.buy.GetComponentInChildren<Text>().text = maximum ? (upgrade ? "최대 레벨" : "구매 완료") : upgrade ? "강화하기" : "구매하기";
                product.buy.interactable = ready && IsCatalogOpen && offer != null && !maximum && GameplayLoadingBridge.ShopSession.Wallet >= offer.price;
            }
        }
        string Description(string id, string fallback)
        {
            if (cooking == null) return fallback ?? "";
            if (id == ProgressionSettings.FryerSpeedMachineId)
            {
                float before = cooking.cookSeconds * 1.5f;
                float after = before * Mathf.Clamp(cooking.purchasedFryerTimeMultiplier, .1f, 1f);
                return $"감자튀김 조리 {before:0.#}초 → {after:0.#}초\n완성 후 탐 대기 시간 유지";
            }
            int level = Mathf.Clamp(GameplayLoadingBridge.ShopSession.GetPurchaseLevel(ProgressionSettings.SpatulaId), 0, 5);
            float current = cooking.PattyCookSeconds(level);
            if (id == ProgressionSettings.SpatulaId)
                return level == 5 ? $"패티 조리 {current:0.#}초 · 최대 레벨\n완성 후 탐 대기 시간 유지" :
                    $"현재 {current:0.#}초 · 다음 Lv.{level + 1}: {cooking.PattyCookSeconds(level + 1):0.#}초\n레벨당 1초 단축 · 최대 5레벨";
            return $"패티를 {current:0.#}초 동안 자동 조리\n완성 즉시 트레이로 이송";
        }
        /// <summary>기존 구매 버튼 OnClick. 성공 여부·구매 상태를 관리자에서 읽으며 금액을 재차 차감하지 않는다.</summary>
        public void BuyFryer() => Buy(ProgressionSettings.FryerSpeedMachineId);
        public void BuyPattyMachine() => Buy(ProgressionSettings.AutoPattyMachineId);
        /// <summary>뒤집개 강화 버튼. 저장/한도/차감은 기존 구매 관리자에게 한 번 요청한다.</summary>
        public void BuySpatula() => Buy(ProgressionSettings.SpatulaId);
        void Buy(string id)
        {
            if (leaving || !IsCatalogOpen) return;
            bool success = GameplayLoadingBridge.TryBuy(id);
            message.text = success ? "구매 완료! 다음 조리부터 적용됩니다." : "지금은 구매할 수 없습니다.";
            if (success) CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Packed);
            Refresh();
        }
        /// <summary>상점 뒤로 버튼 OnClick. 기존 선택 화면 복귀 요청을 한 번만 보내며 구매 내역은 보존한다.</summary>
        public void BackToSelection()
        {
            if (leaving || !back.interactable) return;
            leaving = GameplayLoadingBridge.ReturnToStageSelection(); Refresh();
        }
        /// <summary>탁자의 상점 열기 버튼. 기존 상품 오브젝트를 보여 주며 구매나 별도 상품 생성을 수행하지 않는다.</summary>
        public void OpenCatalog()
        {
            if (leaving || IsCatalogOpen || openShop == null || !openShop.interactable) return;
            SetCatalog(true); Refresh(); Layout();
        }
        /// <summary>목록 닫기 버튼. 구매 내역을 유지한 채 상점 배경과 탁자 안내로 돌아간다.</summary>
        public void CloseCatalog() { SetCatalog(false); Refresh(); }
        void SetCatalog(bool visible)
        {
            if (catalogLayer != null) catalogLayer.SetActive(visible);
            if (openShop != null) openShop.gameObject.SetActive(!visible);
        }
        void Layout()
        {
            if (window == null || shopBackdrop == null || shopBackdrop.sprite == null || openShop == null || walletBadge == null) return;
            var canvas = (RectTransform)transform;
            var area = canvas.rect.size;
            var art = shopBackdrop.sprite.rect.size;
            float fit = Mathf.Min(area.x / art.x, area.y / art.y);
            var displayed = art * fit;
            shopBackdrop.rectTransform.sizeDelta = displayed;
            // 상하 확장 배경과 별개로 원본 3:1 구도를 기준 삼아 UI의 화면 위치·크기를 유지한다.
            float referenceWidth = Mathf.Min(area.x, area.y * 3f);
            var interactionArea = new Vector2(referenceWidth, referenceWidth / 3f);
            if (originalComposition != null) originalComposition.rectTransform.sizeDelta = interactionArea;
            var openRect = (RectTransform)openShop.transform;
            openRect.anchorMin = openRect.anchorMax = Vector2.one * .5f;
            Place(openRect, Vector2.Scale(interactionArea, counterAnchor - Vector2.one * .5f),
                new Vector2(420, 74) * Mathf.Clamp(interactionArea.x / 1920f, .6f, 1.1f));
            walletBadge.anchorMin = walletBadge.anchorMax = Vector2.one;
            walletBadge.pivot = Vector2.one;
            Place(walletBadge, new Vector2(-24, -24), new Vector2(Mathf.Min(500, area.x - 48), 74));
            var backRect = (RectTransform)back.transform;
            backRect.anchorMin = backRect.anchorMax = Vector2.zero; backRect.pivot = Vector2.zero;
            float backWidth = area.x < area.y ? 320 : 340;
            Place(backRect, new Vector2(24, 24), new Vector2(backWidth, 64));
            message.rectTransform.anchorMin = message.rectTransform.anchorMax = Vector2.zero;
            message.rectTransform.pivot = new Vector2(0, .5f);
            Place(message.rectTransform, new Vector2(backWidth + 48, 56), new Vector2(Mathf.Max(120, area.x - backWidth - 72), 64));
            LayoutDialogue(area, interactionArea);
            LayoutCatalog(area, interactionArea);
        }
        void LayoutDialogue(Vector2 area, Vector2 displayed)
        {
            if (dialogueBubble == null || dialogueBubble.sprite == null) return;
            float width = Mathf.Min(600, area.x - 48);
            float height = width * dialogueBubble.sprite.rect.height / dialogueBubble.sprite.rect.width;
            float aboveMerchant = displayed.y * .5f + 12 + height * .5f;
            float insideScreen = area.y * .5f - 20 - height * .5f;
            Place(dialogueBubble.rectTransform, new Vector2(0, Mathf.Min(aboveMerchant, insideScreen)), new Vector2(width, height));
        }
        void LayoutCatalog(Vector2 area, Vector2 displayed)
        {
            bool portrait = area.x < area.y;
            Vector2 size = portrait ? new Vector2(880, 1000) : new Vector2(1740, 540);
            window.sizeDelta = size;
            float top = displayed.y * (catalogTopAnchor - .5f);
            float belowCounter = Mathf.Max(1, top + area.y * .5f - 104);
            float scale = Mathf.Max(.05f, Mathf.Min(1, (area.x - 48) / size.x, (area.y - 184) / size.y, belowCounter / size.y));
            window.localScale = Vector3.one * scale;
            window.anchoredPosition = new Vector2(0, top - size.y * scale * .5f);
            Place(heading.rectTransform, new Vector2(-90, portrait ? 400 : 200), new Vector2(portrait ? 500 : 760, 60));
            Place((RectTransform)closeCatalog.transform, new Vector2(portrait ? 300 : 680, portrait ? 400 : 200), new Vector2(180, 50));
            for (int i = 0; i < products.Length; i++)
            {
                var p = products[i];
                Place(p.card, portrait ? new Vector2(0, 250 - i * 250) : new Vector2((i - 1) * 560, -40),
                    portrait ? new Vector2(760, 230) : new Vector2(530, 340));
                Place(p.artwork.rectTransform, portrait ? new Vector2(-250, 0) : new Vector2(-175, 0), portrait ? new Vector2(170, 185) : new Vector2(140, 190));
                Place(p.title.rectTransform, new Vector2(portrait ? 105 : 70, portrait ? 80 : 108), new Vector2(portrait ? 490 : 340, portrait ? 42 : 60));
                Place(p.description.rectTransform, new Vector2(portrait ? 105 : 70, portrait ? 20 : 15), new Vector2(portrait ? 490 : 340, portrait ? 70 : 110));
                Place(p.price.rectTransform, new Vector2(portrait ? 105 : 70, portrait ? -38 : -65), new Vector2(portrait ? 490 : 340, 44));
                Place((RectTransform)p.buy.transform, new Vector2(portrait ? 105 : 70, portrait ? -82 : -122), new Vector2(portrait ? 450 : 320, portrait ? 44 : 48));
            }
        }
        static void Place(RectTransform rect, Vector2 position, Vector2 size) { rect.anchoredPosition = position; rect.sizeDelta = size; }
    }
}
