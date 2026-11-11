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
        bool leaving;
        void OnEnable()
        {
            GameplayLoadingBridge.ShopChanged += Refresh;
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
            foreach (var product in products)
            {
                var offer = GameplayLoadingBridge.ShopOffers?.FirstOrDefault(x => x != null && x.id == product.id);
                bool owned = GameplayLoadingBridge.ShopSession.GetPurchaseLevel(product.id) > 0;
                product.title.text = offer?.displayName ?? "상품 설정 없음";
                product.price.text = offer == null ? "-" : offer.price.ToString("N0") + "원";
                product.description.text = Description(product.id, offer?.effectDescription);
                product.buy.GetComponentInChildren<Text>().text = owned ? "구매 완료" : "구매하기";
                product.buy.interactable = ready && offer != null && !owned && GameplayLoadingBridge.ShopSession.Wallet >= offer.price;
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
            return $"패티를 {cooking.cookSeconds:0.#}초 동안 자동 조리\n완성 즉시 트레이로 이송";
        }
        /// <summary>기존 구매 버튼 OnClick. 성공 여부·구매 상태를 관리자에서 읽으며 금액을 재차 차감하지 않는다.</summary>
        public void BuyFryer() => Buy(ProgressionSettings.FryerSpeedMachineId);
        public void BuyPattyMachine() => Buy(ProgressionSettings.AutoPattyMachineId);
        void Buy(string id)
        {
            if (leaving) return;
            bool success = GameplayLoadingBridge.TryBuy(id);
            message.text = success ? "구매 완료! 다음 조리부터 적용됩니다." : GameplayLoadingBridge.ShopSession.GetPurchaseLevel(id) > 0 ? "이미 구매한 기계입니다." : "지금은 구매할 수 없습니다.";
            if (success) CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Packed);
            Refresh();
        }
        /// <summary>상점 뒤로 버튼 OnClick. 기존 선택 화면 복귀 요청을 한 번만 보내며 구매 내역은 보존한다.</summary>
        public void BackToSelection()
        {
            if (leaving || !back.interactable) return;
            leaving = GameplayLoadingBridge.ReturnToStageSelection(); Refresh();
        }
        void Layout()
        {
            if (window == null || !(window.parent is RectTransform parent)) return;
            bool portrait = parent.rect.width < parent.rect.height;
            Vector2 size = portrait ? new Vector2(920, 1500) : new Vector2(1440, 1100);
            window.sizeDelta = size;
            window.localScale = Vector3.one * Mathf.Max(.05f, Mathf.Min(1, (parent.rect.width - 32) / size.x, (parent.rect.height - 32) / size.y));
            Place(heading.rectTransform, new Vector2(0, portrait ? 500 : 300), new Vector2(portrait ? 760 : 1200, 70));
            Place(wallet.rectTransform, new Vector2(0, portrait ? 425 : 230), new Vector2(portrait ? 760 : 1200, 52));
            Place(message.rectTransform, new Vector2(portrait ? 0 : 210, portrait ? -540 : -420), new Vector2(portrait ? 760 : 680, 60));
            Place((RectTransform)back.transform, new Vector2(portrait ? 0 : -420, portrait ? -625 : -420), new Vector2(portrait ? 500 : 340, 64));
            for (int i = 0; i < products.Length; i++)
            {
                var p = products[i];
                Place(p.card, portrait ? new Vector2(0, 170 - i * 440) : new Vector2(-330 + i * 660, -91), portrait ? new Vector2(760, 400) : new Vector2(600, 550));
                Place(p.artwork.rectTransform, portrait ? new Vector2(-220, 0) : new Vector2(0, 112), new Vector2(portrait ? 270 : 280, portrait ? 300 : 250));
                Place(p.title.rectTransform, portrait ? new Vector2(135, 130) : new Vector2(0, -53), portrait ? new Vector2(420, 74) : new Vector2(550, 64));
                Place(p.description.rectTransform, portrait ? new Vector2(135, 33) : new Vector2(0, -125), portrait ? new Vector2(420, 108) : new Vector2(550, 70));
                Place(p.price.rectTransform, portrait ? new Vector2(135, -65) : new Vector2(0, -185), new Vector2(400, 40));
                Place((RectTransform)p.buy.transform, portrait ? new Vector2(135, -137) : new Vector2(0, -238), new Vector2(portrait ? 370 : 420, 56));
            }
        }
        static void Place(RectTransform rect, Vector2 position, Vector2 size) { rect.anchoredPosition = position; rect.sizeDelta = size; }
    }
}
