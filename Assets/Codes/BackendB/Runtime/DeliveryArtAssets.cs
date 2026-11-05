using UnityEngine;
namespace CookAndRun.Delivery
{
    public sealed class DeliveryArtAssets : ScriptableObject
    {
        public Sprite receipt, bag, tooltip, confirmation, result, button, highlightedButton, pressedButton, prompt, close, selection;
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
