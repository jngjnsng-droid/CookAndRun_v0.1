using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    [CreateAssetMenu(menuName = "CookAndRun/Delivery Text Style")]
    public sealed class DeliveryTextStyle : ScriptableObject
    {
        public Font font;
        public Color ink = new Color(.22f,.14f,.08f), cream = new Color(1,.96f,.83f);
        public int titleSize = 28, buttonSize = 22, bodySize = 20, numberSize = 20;
        public void Apply(Text text, bool heading, bool button, bool number = false)
        {
            text.font = DeliveryReadableStyle.GameFont != null ? DeliveryReadableStyle.GameFont : font; text.fontStyle = FontStyle.Normal; text.resizeTextForBestFit = false;
            text.fontSize = heading ? titleSize : button ? buttonSize : number ? numberSize : bodySize;
            text.color = heading || button ? cream : ink;
            text.lineSpacing = 1.12f;
        }
    }
}
