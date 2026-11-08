using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Events;

namespace CookAndRun.Audio
{
    /// <summary>기존 Button에 런타임으로 붙는 입력 효과음. onClick 교체/화면 재생성 없이 마우스와 Submit을 처리한다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class ButtonSound : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, ISubmitHandler
    {
        Button button;
        UnityAction clicked;
        bool acceptedPress;
        void Awake() { button = GetComponent<Button>(); clicked = Clicked; }
        // Audio 관리자가 입력 전에 복구한다. 화면의 RemoveAllListeners와 Submit 중 비활성화도 지원한다.
        internal void RefreshBinding()
        {
            button.onClick.RemoveListener(clicked);
            button.onClick.AddListener(clicked);
        }
        void Clicked() { GameAudio.QueueClick(); }
        /// <summary>EventSystem 전용. 누를 당시 활성/상호작용 가능 여부만 저장하며 오른쪽 버튼은 무시한다.</summary>
        public void OnPointerDown(PointerEventData data)
        {
            acceptedPress = data.button == PointerEventData.InputButton.Left && button.IsActive() && button.IsInteractable();
        }
        /// <summary>EventSystem 전용. 유효한 클릭만 예약한다. 클릭 동작이 버튼을 닫거나 비활성화해도 눌렀던 소리는 유지한다.</summary>
        public void OnPointerClick(PointerEventData data)
        {
            if (acceptedPress && data.button == PointerEventData.InputButton.Left) GameAudio.QueueClick();
            acceptedPress = false;
        }
        /// <summary>키보드/패드 Submit 전용. 사용 가능한 기존 버튼에만 클릭음을 예약한다.</summary>
        public void OnSubmit(BaseEventData data)
        {
            if (button.IsActive() && button.IsInteractable()) GameAudio.QueueClick();
        }
    }
}
