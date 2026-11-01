using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    public sealed class DeliveryReceiptView : MonoBehaviour
    {
        public Text foodNames, quantities, unitPrices, linePrices, total, payment, tax, taxable, orderNumber, requestText, hint;
        public DeliveryRequestBlur blur;
        public Text destination, options;
        public ScrollRect requestScroll;
        public bool RequestsRevealed { get; private set; }
        /// <summary>영수증 상세를 열 때 호출한다. 모든 요청은 주문 접수 시점부터 공개하며
        /// 고객과의 거리/호출 여부로 가리지 않는다. 주문과 판정 데이터는 변경하지 않는다.</summary>
        public void Show(DeliveryOrder order)
        {
            foodNames.text = string.Join("\n", order.expected.foods.Select(a => a.label));
            quantities.text = string.Join("\n", order.expected.foods.Select(a => a.count.ToString()));
            unitPrices.text = linePrices.text = "";
            total.text = payment.text = order.displayPrice.ToString("N0") + "원";
            tax.text = taxable.text = "";
            orderNumber.text = order.orderId; requestText.text = order.requestText;
            if(destination!=null) destination.text=order.destinationId;
            if(options!=null) options.text=string.Join("\n",order.expected.burgers.Select((burger,index)=>"햄버거 "+(index+1)+": "+string.Join(", ",burger.ingredients.Where(a=>a.count>0).Select(a=>a.label+" ×"+a.count))));
            requestText.rectTransform.sizeDelta = new Vector2(355, Mathf.Max(64, requestText.preferredHeight));
            requestScroll.verticalNormalizedPosition = 1;
            RequestsRevealed = true;
            requestScroll.gameObject.SetActive(true);
            // 기존 씬의 블러 참조는 보존하지만 생성/렌더하지 않는다. 안내 문구도 표시하지 않는다.
            if (blur != null && blur.output != null) blur.output.gameObject.SetActive(false);
            if (hint != null) hint.gameObject.SetActive(false);
        }
    }
}
