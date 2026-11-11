using UnityEngine;

namespace CookAndRun.Opening
{
    /// <summary>연출 담당: Resources/Stage1EndingSettings의 참조/초 단위 시간을 Inspector에서 조절한다.
    /// 게임 금액/제한 시간은 여기서 변경하지 않는다. 모든 캐릭터 프레임은 같은 PPU/균일 배율이다.</summary>
    [CreateAssetMenu(menuName = "CookAndRun/Stage 1 Ending")]
    public sealed class Stage1EndingSettings : ScriptableObject
    {
        public Sprite[] characterFrames;
        public Sprite phoneBefore, phoneAfter;
        public AudioClip notificationSound;
        [Min(.01f)] public float fadeSeconds = .45f, zoomSeconds = 1f, finalFadeSeconds = 1.2f;
        [Min(0)] public float joyHoldSeconds = .7f, sleepSeconds = 1.8f, phoneQuietSeconds = .7f, reviewSeconds = 3.5f;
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
