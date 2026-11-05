using UnityEngine;
using UnityEngine.EventSystems;

namespace CookAndRun.Cooking
{
    /// <summary>포장대 오른쪽 음식 슬롯의 hover/focus만 상세 표시에 연결한다. 클릭 선택/음식 차감은 기존 버튼 담당.</summary>
    public sealed class PackingFoodHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        private PackingView view;
        private int slot;
        /// <summary>포장 화면 생성 시 0~29 표시 슬롯을 연결한다. 원본 음식 인덱스는 표시 때 다시 조회한다.</summary>
        public void Bind(PackingView target, int visibleSlot) { view = target; slot = visibleSlot; }
        public void OnPointerEnter(PointerEventData data) { view.ShowFoodDetails(slot); }
        public void OnPointerExit(PointerEventData data) { view.HideFoodDetails(slot); }
        public void OnSelect(BaseEventData data) { view.ShowFoodDetails(slot); }
        public void OnDeselect(BaseEventData data) { view.HideFoodDetails(slot); }
    }
}
