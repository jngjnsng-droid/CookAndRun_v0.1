using UnityEngine;
namespace CookAndRun.Opening
{
    /// <summary>프론트 연출 담당: Resources/Stage2OpeningSettings에서 참조/초 단위 시간을 조절한다.
    /// 주문/재화/제한 시간 변경은 하지 않는다. 미연결 알림음은 무음으로 진행한다.</summary>
    [CreateAssetMenu(menuName="CookAndRun/Stage 2 Opening")]
    public sealed class Stage2OpeningSettings : ScriptableObject
    {
        public Sprite[] characterFrames;
        public Sprite stageBanner;
        public Texture2D tutorialBubble;
        public Font dialogueFont;
        public AudioClip notificationSound;
        [TextArea] public string wakeLine="아이쿠…";
        [TextArea] public string embarrassedLine="가게에서 깜빡 잠들어버렸네…";
        [TextArea] public string expectationLine="오늘은 뭔가 특별한 주문이 들어올 것만 같은 느낌이 드는 걸?";
        [Min(0)] public float wakeDialogueSeconds=1.6f,embarrassedDialogueSeconds=2.8f,expectationDialogueSeconds=4.5f;
        [Min(.01f)] public float fadeSeconds=.6f,sleepSeconds=1.5f,sleepFrameSeconds=.6f;
        public float[] frameSeconds={.6f,.6f,.16f,.22f,.45f,.55f,.4f,.5f,.45f,.6f,.45f,.55f};
        [Min(0)] public float finalHoldSeconds=.5f;
        [Min(.01f)] public float returnCameraSeconds=1.2f,actorBlendSeconds=.35f,bannerHoldSeconds=3f,bannerFadeSeconds=1f;
        [Min(1)] public float referenceHeightPixels=292f,cameraPadding=1.2f;
        [Min(.1f)] public float characterScale=.97f;
        public Vector2 bannerSize=new Vector2(760,190),bannerPosition=new Vector2(0,-56);
        public bool allowSpaceSkip=true;
    }
}
