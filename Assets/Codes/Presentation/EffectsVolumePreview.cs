using CookAndRun.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CookAndRun.Presentation
{
    [RequireComponent(typeof(Slider))]
    [DisallowMultipleComponent]
    public sealed class EffectsVolumePreview : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        const string Channel = "Effects";
        Slider slider;
        int? pressedPointer;
        int changeFrame = -1;
        float volumeBeforeChange;
        float volumeAtPress;

        void Awake() => slider = GetComponent<Slider>();
        void OnEnable() => slider.onValueChanged.AddListener(SetVolume);

        void OnDisable()
        {
            slider.onValueChanged.RemoveListener(SetVolume);
            pressedPointer = null;
            changeFrame = -1;
        }

        void SetVolume(float volume)
        {
            if (changeFrame != Time.frameCount)
            {
                changeFrame = Time.frameCount;
                volumeBeforeChange = GamePreferences.Volume(Channel);
            }
            GamePreferences.SetVolume(Channel, volume);
        }

        /// <summary>환경설정 효과음 슬라이더의 마우스 누름. 놓을 때 비교할 현재 음량(0~1)을 기록하며 재생하지 않는다.</summary>
        public void OnPointerDown(PointerEventData data)
        {
            if (!IsLeftMouse(data) || pressedPointer.HasValue || !slider.IsInteractable()) return;
            pressedPointer = data.pointerId;
            // 트랙 클릭은 Slider가 이 콜백보다 먼저 값을 변경할 수 있다.
            volumeAtPress = changeFrame == Time.frameCount ? volumeBeforeChange : GamePreferences.Volume(Channel);
        }

        /// <summary>같은 마우스를 놓을 때 저장된 값이 바뀌었으면 기존 Effects 믹서로 한 번 재생한다. 0/음소거는 무음이다.</summary>
        public void OnPointerUp(PointerEventData data)
        {
            if (!IsLeftMouse(data) || pressedPointer != data.pointerId) return;
            pressedPointer = null;
            changeFrame = -1;
            if (slider.IsInteractable() && !Mathf.Approximately(volumeAtPress, GamePreferences.Volume(Channel)))
                GameAudio.Play(SoundCue.EffectsVolumePreview);
        }

        static bool IsLeftMouse(PointerEventData data) => data.button == PointerEventData.InputButton.Left &&
            (data is ExtendedPointerEventData input ? input.device is Mouse : data.pointerId < 0);
    }
}
