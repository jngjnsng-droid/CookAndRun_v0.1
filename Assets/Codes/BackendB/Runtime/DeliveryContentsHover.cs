using UnityEngine;
using UnityEngine.EventSystems;
namespace CookAndRun.Delivery
{
    /// <summary>봉투에서 고정 패널로 포인터가 이동할 때 탭/스크롤 조작을 유지한다.</summary>
    public sealed class DeliveryContentsHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public TutorialDeliveryView view;
        public void OnPointerEnter(PointerEventData e) { view.KeepTooltip(); }
        public void OnPointerExit(PointerEventData e) { view.ScheduleTooltipHide(); }
    }
}
