using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    public sealed class DeliveryReceiptView : MonoBehaviour
    {
        public Text foodNames, quantities, unitPrices, linePrices, total, payment, tax, taxable, orderNumber, requestText, hint;
        public DeliveryRequestBlur blur;
        public ScrollRect requestScroll;
        public bool RequestsRevealed { get; private set; }
        public void Show(DeliveryOrder order, bool revealed)
        {
            foodNames.text = string.Join("\n", order.expected.foods.Select(a => a.label));
            quantities.text = string.Join("\n", order.expected.foods.Select(a => a.count.ToString()));
            unitPrices.text = linePrices.text = string.Join("\n", order.expected.foods.Select(a => "—"));
            total.text = payment.text = order.displayPrice.ToString("N0") + "원";
            tax.text = taxable.text = "—";
            orderNumber.text = order.orderId; requestText.text = order.requestText;
            requestText.rectTransform.sizeDelta = new Vector2(355, Mathf.Max(64, requestText.preferredHeight));
            requestScroll.verticalNormalizedPosition = 1;
            blur.SetText(order.requestText, requestText.font); SetRequestVisibility(revealed);
        }
        public void SetRequestVisibility(bool revealed)
        {
            RequestsRevealed = revealed;
            requestScroll.gameObject.SetActive(revealed); blur.output.gameObject.SetActive(!revealed); hint.gameObject.SetActive(!revealed);
            if (!revealed && gameObject.activeInHierarchy) blur.RenderBlur();
        }
    }
}
