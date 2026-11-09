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
        RectTransform menuViewport,menuContent;
        bool resetMenuScroll;
        /// <summary>영수증 상세를 열 때 호출한다. 모든 요청은 주문 접수 시점부터 공개하며
        /// 고객과의 거리/호출 여부로 가리지 않는다. 주문과 판정 데이터는 변경하지 않는다.</summary>
        public void Show(DeliveryOrder order)
        {
            resetMenuScroll=true;
            foodNames.text = string.Join("\n", order.expected.foods.Select(a => a.label));
            quantities.text = string.Join("\n", order.expected.foods.Select(a => a.count.ToString()));
            unitPrices.text = linePrices.text = "";
            total.text = payment.text = order.displayPrice.ToString("N0") + "원";
            tax.text = taxable.text = "";
            bool tutorial=Stage1Run.Instance!=null && Stage1Run.Instance.IsTutorial;
            orderNumber.text = order.orderId; requestText.text = tutorial?TutorialBurgerConvention.Requests(order):order.requestText;
            if(destination!=null) destination.text=order.destinationId;
            if(options!=null) options.text=tutorial?"기본 버거 · "+string.Join(" / ",order.expected.burgers.Select(TutorialBurgerConvention.Changes)):string.Join("\n",order.expected.burgers.Select((burger,index)=>"햄버거 "+(index+1)+": "+string.Join(", ",burger.ingredients.Where(a=>a.count>0).Select(a=>a.label+" ×"+a.count))));
            requestText.rectTransform.sizeDelta = new Vector2(355, Mathf.Max(64, requestText.preferredHeight));
            requestScroll.verticalNormalizedPosition = 1;
            RequestsRevealed = true;
            requestScroll.gameObject.SetActive(true);
            // 기존 씬의 블러 참조는 보존하지만 생성/렌더하지 않는다. 안내 문구도 표시하지 않는다.
            if (blur != null && blur.output != null) blur.output.gameObject.SetActive(false);
            if (hint != null) hint.gameObject.SetActive(false);
        }
        /// <summary>공용 View 배치 담당: 기존 상세 에셋의 빈 칸에 값만 표시한다. 주문 내역/요청 본문은 각 칸 안에서 스크롤하며 판정은 변경하지 않는다.</summary>
        public void LayoutArtwork(Image background)
        {
            if(background==null || background.sprite==null)return;
            DeliveryAssetLayout.Place(orderNumber.rectTransform,background,new Rect(355,268,550,48));
            DeliveryAssetLayout.Place(destination.rectTransform,background,new Rect(355,350,550,48));
            DeliveryReadableStyle.TextStyle(orderNumber,18);DeliveryReadableStyle.TextStyle(destination,18);
            orderNumber.alignment=destination.alignment=TextAnchor.MiddleLeft;
            if(menuViewport==null) {
                menuViewport=DeliveryAssetLayout.Container(background.transform,"ReceiptMenuViewport");
                menuContent=DeliveryAssetLayout.Container(menuViewport,"ReceiptMenuContent");
                foodNames.transform.SetParent(menuContent,false);quantities.transform.SetParent(menuContent,false);
                if(options!=null)options.transform.SetParent(menuContent,false);
                DeliveryAssetLayout.Scroll(menuViewport,menuContent);
            }
            DeliveryAssetLayout.Place(menuViewport,background,new Rect(95,690,835,330));
            menuContent.anchorMin=menuContent.anchorMax=menuContent.pivot=new Vector2(.5f,1);
            float width=menuViewport.rect.width;
            ConfigureMenuText(foodNames,new Vector2(0,1),new Vector2(0,0),width-68);
            ConfigureMenuText(quantities,new Vector2(1,1),new Vector2(-56,0),56);
            float foodHeight=Mathf.Max(foodNames.preferredHeight,quantities.preferredHeight)+8;
            foodNames.rectTransform.sizeDelta=new Vector2(width-68,foodHeight);quantities.rectTransform.sizeDelta=new Vector2(56,foodHeight);
            float optionsHeight=0;
            if(options!=null){ConfigureMenuText(options,new Vector2(0,1),new Vector2(0,-foodHeight-8),width);optionsHeight=options.preferredHeight+16;options.rectTransform.sizeDelta=new Vector2(width,optionsHeight);}
            menuContent.sizeDelta=new Vector2(width,Mathf.Max(menuViewport.rect.height,foodHeight+8+optionsHeight));
            if(resetMenuScroll){menuViewport.GetComponent<ScrollRect>().verticalNormalizedPosition=1;resetMenuScroll=false;}
            DeliveryAssetLayout.Place(total.rectTransform,background,new Rect(355,1080,555,52));DeliveryReadableStyle.TextStyle(total,20);total.alignment=TextAnchor.MiddleRight;
            DeliveryAssetLayout.Place(requestScroll.transform as RectTransform,background,new Rect(105,1320,810,124));
            if(requestScroll.viewport!=requestScroll.transform){requestScroll.viewport.anchorMin=Vector2.zero;requestScroll.viewport.anchorMax=Vector2.one;requestScroll.viewport.offsetMin=requestScroll.viewport.offsetMax=Vector2.zero;}
            requestText.rectTransform.anchorMin=requestText.rectTransform.anchorMax=requestText.rectTransform.pivot=new Vector2(0,1);
            DeliveryReadableStyle.TextStyle(requestText,18);requestText.rectTransform.sizeDelta=new Vector2(((RectTransform)requestScroll.transform).rect.width-8,Mathf.Max(((RectTransform)requestScroll.transform).rect.height,requestText.preferredHeight+8));
        }
        static void ConfigureMenuText(Text text,Vector2 anchor,Vector2 position,float width)
        {
            var rect=text.rectTransform;rect.anchorMin=rect.anchorMax=anchor;rect.pivot=new Vector2(0,1);rect.anchoredPosition=position;rect.sizeDelta=new Vector2(width,rect.sizeDelta.y);
            DeliveryReadableStyle.TextStyle(text,18);text.alignment=TextAnchor.UpperLeft;
        }
    }
}
