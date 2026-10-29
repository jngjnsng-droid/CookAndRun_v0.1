using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    public sealed class DeliveryBagSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IScrollHandler
    {
        public Button button;
        public Text label;
        public Image selection;
        [Tooltip("배달 봉투 Sprite를 연결할 선택적 이미지. 미연결이면 텍스트 항목을 사용합니다.")]
        public Image icon;
        TutorialDeliveryView view;
        Bag bag;
        public string BagId => bag?.id;
        public void Bind(TutorialDeliveryView owner, Bag value)
        {
            view = owner; bag = value; button.onClick.RemoveAllListeners();
            gameObject.SetActive(value != null);
            if (value == null) return;
            label.text = value.id; selection.enabled = false;
            if (icon != null) icon.enabled = true;
            button.onClick.AddListener(() => view.SelectBag(bag.id));
        }
        public void OnPointerEnter(PointerEventData e) { if (bag != null) view.ShowTooltip(bag); }
        public void OnPointerExit(PointerEventData e) { view.ScheduleTooltipHide(); }
        public void OnScroll(PointerEventData e) { view.ScrollTooltip(e); }
    }
}
