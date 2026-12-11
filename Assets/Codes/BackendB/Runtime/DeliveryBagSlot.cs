using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    public sealed class DeliveryBagSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IScrollHandler, ISelectHandler, IDeselectHandler
    {
        public Button button;
        public Text label;
        public Image selection;
        [Tooltip("선택 배지. 편집 시점에 연결하며 판정 정답이 아닌 현재 선택만 표시합니다.")]
        public Image selectedCheck;
        [Tooltip("배달 봉투 Sprite를 연결할 선택적 이미지. 미연결이면 텍스트 항목을 사용합니다.")]
        public Image icon;
        TutorialDeliveryView view;
        Bag bag;
        public string BagId => bag?.id;
        public void Bind(TutorialDeliveryView owner, Bag value)
        {
            view = owner; bag = value; button.onClick.RemoveAllListeners();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            gameObject.SetActive(value != null);
            if (value == null) return;
            label.text = owner.FriendlyBagName(value.id); selection.enabled = false;
            if(selectedCheck!=null) selectedCheck.enabled=false;
            if (icon != null) icon.enabled = true;
            button.onClick.AddListener(() => view.SelectBag(bag.id));
        }
        public void OnPointerEnter(PointerEventData e) { if (bag != null) view.ShowTooltip(bag); }
        public void OnPointerExit(PointerEventData e) { view.ScheduleTooltipHide(); }
        /// <summary>UI 키보드 탐색으로 포커스된 봉투도 실제 구성품을 표시한다. 선택 확정/봉투 소비는 하지 않는다.</summary>
        public void OnSelect(BaseEventData e) { if(bag!=null && view!=null) view.ShowTooltip(bag); }
        public void OnDeselect(BaseEventData e) { if(view!=null) view.ScheduleTooltipHide(); }
        public void OnScroll(PointerEventData e) { view.ScrollTooltip(e); }
    }
}
