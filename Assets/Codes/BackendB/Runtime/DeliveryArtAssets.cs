using UnityEngine;
namespace CookAndRun.Delivery
{
    public sealed class DeliveryArtAssets : ScriptableObject
    {
        public Sprite receipt, bag, tooltip, confirmation, result, button, highlightedButton, pressedButton, prompt, close, selection;
        /// <summary>오프닝 주문서·안내 창에서 재사용하는 StageInfo_UI 배경.</summary>
        public Sprite stageInfoPanel;
        public Sprite[] foods, actions;
        static System.Func<int,Sprite> beverageProvider;
        /// <summary>주방 표시 담당이 BeforeSceneLoad에서 등록하는 공용 음료 Sprite 조회. 인덱스는 일반 캔/병, 제로 캔/병 순서(0~3).
        /// 반환 Sprite는 주방 공용 캐시 소유이므로 View가 Destroy하지 않는다. 원본/종류 연결이 없으면 null을 반환한다.</summary>
        public static void SetBeverageProvider(System.Func<int,Sprite> provider) { beverageProvider=provider; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetProvider() { beverageProvider=null; }
        public Sprite Food(string id)
        {
            int beverage=id=="cola"?0:id=="cola-bottle"?1:id=="zero-cola"?2:id=="zero-cola-bottle"?3:-1;
            if(beverage>=0)return beverageProvider?.Invoke(beverage);
            string[] ids = { "bag", "burger", "cola", "fries", "bun", "patty", "cheese", "lettuce", "tomato", "onion", "success", "failure" };
            int index = System.Array.IndexOf(ids, id);
            return index >= 0 && foods != null && index < foods.Length ? foods[index] : null;
        }
    }
}
