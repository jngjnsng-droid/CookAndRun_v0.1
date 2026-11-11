using UnityEngine;

namespace CookAndRun.Opening
{
    /// <summary>연출 담당: Resources/Stage1EndingSettings의 참조/초 단위 시간을 Inspector에서 조절한다.
    /// 게임 금액/제한 시간은 여기서 변경하지 않는다. 모든 캐릭터 프레임은 같은 PPU/균일 배율이다.</summary>
    [CreateAssetMenu(menuName = "CookAndRun/Stage 1 Ending")]
    public sealed class Stage1EndingSettings : ScriptableObject
    {
        /// <summary>연출 담당: Inspector에서 기본 연출 시간에 곱하는 배율. 대사 표시 시간(초)은 배율 제외.</summary>
        [Min(.01f)] public float durationMultiplier = 1.25f;
        /// <summary>연출 담당: 팔을 펼친 자세에서 표시할 대사와 실제 표시 시간(초). 게임 상태 변경 없음.</summary>
        [TextArea] public string joyDialogue = "아싸, 다행히 이번 달은 버틸 수 있겠다!! 점점 어떻게 해야 할지 감이 잡히는걸!?";
        [Min(0)] public float dialogueSeconds = 3f;
        /// <summary>연출 담당: 하품 동작 후 표시할 대사와 실제 표시 시간(초). 시간 배율 제외, 게임 상태 변경 없음.</summary>
        [TextArea] public string sleepyDialogue = "오늘 너무 무리했나... 잠이 오네...";
        [Min(0)] public float sleepyDialogueSeconds = 2f;
        /// <summary>연출 담당: 수면 후 암전 기본 시간(초). durationMultiplier가 적용된다.</summary>
        [Min(.01f)] public float sleepFadeSeconds = 1.2f;
        public Sprite[] characterFrames;
        public Sprite phoneBefore, phoneAfter;
        public AudioClip notificationSound;
        [Min(.01f)] public float fadeSeconds = .45f, zoomSeconds = 1f, finalFadeSeconds = 1.2f;
        [Min(0)] public float sleepSeconds = 1.8f, phoneQuietSeconds = .7f, reviewSeconds = 3.5f;
        [Min(.01f)] public float sleepFrameSeconds = .4f;
        public float[] frameSeconds = { .25f, .3f, .3f, .4f, .3f, .35f, .5f, .35f, .3f, .35f };
        [Tooltip("서 있는 원본 몸체 키(픽셀). 프레임마다 배율을 바꾸지 않는다.")]
        public float referenceHeightPixels = 273;
        [Min(.1f)] public float characterScale = .97f;
        [Tooltip("전체 12프레임 경계를 포함하는 카메라 여유 배율. 1 이상.")]
        [Min(1)] public float cameraPadding = 1.2f;
        [Tooltip("기존 주방 플레이어 위치에서 연출 인물을 옮길 월드 좌표 오프셋")]
        public Vector2 actorOffset;
        [Range(.3f,.95f)] public float phoneScreenFraction = .88f;
        public bool allowSpaceSkip = true;
    }
}
