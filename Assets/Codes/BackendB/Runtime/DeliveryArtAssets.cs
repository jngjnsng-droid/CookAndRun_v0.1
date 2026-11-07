using UnityEngine;
namespace CookAndRun.Delivery
{
    public sealed class DeliveryArtAssets : ScriptableObject
    {
        public Sprite receipt, bag, tooltip, confirmation, result, button, highlightedButton, pressedButton, prompt, close, selection;
        /// <summary>오프닝 주문서·안내 창에서 재사용하는 StageInfo_UI 배경.</summary>
        public Sprite stageInfoPanel;
        public Sprite[] foods, actions;
        public Sprite Food(string id)
        {
            if(id=="zero-cola" || id=="zero-cola-bottle" || id=="cola-bottle")id="cola";
            string[] ids = { "bag", "burger", "cola", "fries", "bun", "patty", "cheese", "lettuce", "tomato", "onion", "success", "failure" };
            int index = System.Array.IndexOf(ids, id);
            return index >= 0 && foods != null && index < foods.Length ? foods[index] : null;
        }
    }
}
