using UnityEngine;
using UnityEngine.EventSystems;

namespace CookAndRun.Presentation
{
    // 카드 위에 포인터가 들어오거나 키보드로 버튼을 선택하면 점원이 그 상품을 소개한다.
    internal sealed class StoreProductHint : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        internal StoreScreen store;
        internal StoreScreen.Product product;

        public void OnPointerEnter(PointerEventData eventData) => store.DescribeProduct(product);
        public void OnSelect(BaseEventData eventData) => store.DescribeProduct(product);
    }
}
