using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace CookAndRun.Audio
{
    /// <summary>기존 Button에 런타임으로 붙는 입력 효과음. onClick 교체/화면 재생성 없이 마우스와 Submit을 처리한다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class ButtonSound : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, ISubmitHandler,
        IPointerEnterHandler, IPointerExitHandler
    {
        Button button;
        UnityAction clicked;
        bool acceptedPress;
        bool mouseInside;
        void Awake() { button = GetComponent<Button>(); clicked = Clicked; }
        void OnDisable() { mouseInside = false; }
        // Audio 관리자가 입력 전에 복구한다. 화면의 RemoveAllListeners와 Submit 중 비활성화도 지원한다.
        internal void RefreshBinding()
        {
            button.onClick.RemoveListener(clicked);
            button.onClick.AddListener(clicked);
        }
        void Clicked() { GameAudio.QueueClick(); }
        /// <summary>메인 화면 버튼의 마우스 진입 이벤트. 입력 데이터의 장치와 버튼 상태를 확인하고 한 번 재생한다.</summary>
        public void OnPointerEnter(PointerEventData data)
        {
            if (!IsMouse(data) || mouseInside) return;
            mouseInside = true;
            string scene = gameObject.scene.name;
            if ((scene == "MainPlay" || scene == "MainMenuScene") && button.IsActive() && button.IsInteractable())
                GameAudio.Play(SoundCue.MainMenuHover);
        }
        /// <summary>마우스가 버튼을 벗어나면 다음 진입에서 재생할 수 있도록 한다.</summary>
        public void OnPointerExit(PointerEventData data)
        {
            if (IsMouse(data)) mouseInside = false;
        }
        static bool IsMouse(PointerEventData data) =>
            data is ExtendedPointerEventData input ? input.device is Mouse : data.pointerId < 0;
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
