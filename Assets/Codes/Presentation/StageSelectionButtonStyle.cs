using CookAndRun.Progression;
using CookAndRun.Delivery;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CookAndRun.Presentation
{
    /// <summary>선택 화면 표시 전용. 편집 도구가 기존 번호 버튼과 이름표를 연결한다.
    /// 클리어/해금 상태는 A에서 읽고 색상과 선택 가능 여부만 바꾼다. OnClick/재화/진행은 변경하지 않는다.</summary>
    public sealed class StageSelectionButtonStyle : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField, Range(0,5)] int stageNumber;
        [SerializeField] Button button;
        [SerializeField] Image artwork, caption;
        [SerializeField, Range(0,1)] float clearedBrightness = .56f, hoverBrightness = .76f;
        bool hovering, selected;
        Text lockedHint;

        /// <summary>프론트 편집 도구 전용: 단계(0~5), 기존 Button, 번호 Image, 이름 Image를 연결한다.
        /// 수치 단위 없음/반환값 없음. 누락 참조는 색상 갱신만 생략하며 버튼 클릭 연결은 보존한다.</summary>
        public void Configure(int number, Button target, Image numberArt, Image label)
        {
            stageNumber = number; button = target; artwork = numberArt; caption = label;
            Refresh();
        }
        void OnEnable() { if(Application.isPlaying) GameplayLoadingBridge.StageClearsChanged += Refresh; Refresh(); }
        void OnDisable()
        {
            GameplayLoadingBridge.StageClearsChanged -= Refresh;
            hovering = selected = false;
        }
        void Refresh()
        {
            if (button == null || artwork == null) return;
            bool unlocked=!Application.isPlaying || GameplayLoadingBridge.IsStageUnlocked(stageNumber);
            button.interactable=unlocked;
            float normal = Application.isPlaying && GameplayLoadingBridge.IsStageCleared(stageNumber) ? clearedBrightness : 1;
            var colors = button.colors;
            colors.disabledColor=Shade(unlocked?normal:.32f);
            colors.normalColor = Shade(normal);
            colors.highlightedColor = colors.selectedColor = Shade(normal * hoverBrightness);
            colors.pressedColor = Shade(normal * .6f);
            colors.colorMultiplier = 1; colors.fadeDuration = .12f;
            button.transition = Selectable.Transition.ColorTint;
            button.targetGraphic = artwork;
            button.colors = colors;
            if(Application.isPlaying) {
                if(!unlocked && lockedHint==null) {
                    var go=new GameObject("StageUnlockHint",typeof(RectTransform),typeof(Text));go.transform.SetParent(transform,false);
                    var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=Vector2.one*.5f;rect.anchoredPosition=new Vector2(0,-245);rect.sizeDelta=new Vector2(260,34);
                    lockedHint=go.GetComponent<Text>();DeliveryReadableStyle.TextStyle(lockedHint,20,true);lockedHint.alignment=TextAnchor.MiddleCenter;lockedHint.raycastTarget=false;
                }
                if(lockedHint!=null){lockedHint.text=(stageNumber-1)+"번 클리어 후";lockedHint.gameObject.SetActive(!unlocked);}
            }
            if (caption != null) caption.CrossFadeColor(Shade(unlocked?normal * (hovering || selected ? hoverBrightness : 1):.32f), .12f, true, true);
        }
        static Color Shade(float value) => new Color(value, value, value, 1);
        /// <summary>EventSystem이 포인터 진입 때 호출. 인자는 UI 포인터 정보이며 색상만 어둡게 강조한다.</summary>
        public void OnPointerEnter(PointerEventData eventData) { hovering = true; Refresh(); }
        /// <summary>EventSystem이 포인터 이탈 때 호출. 키보드 선택 중이 아니면 현재 클리어 색상으로 복구한다.</summary>
        public void OnPointerExit(PointerEventData eventData) { hovering = false; Refresh(); }
        /// <summary>EventSystem의 키보드/패드 선택 알림. UI 이벤트 정보만 받고 강조 색상만 갱신한다.</summary>
        public void OnSelect(BaseEventData eventData) { selected = true; Refresh(); }
        /// <summary>EventSystem의 선택 해제 알림. UI 이벤트 정보만 받고 현재 클리어 색상으로 복구한다.</summary>
        public void OnDeselect(BaseEventData eventData) { selected = false; Refresh(); }
    }
}
