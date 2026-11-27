using UnityEngine;
namespace CookAndRun.Opening
{
    /// <summary>튜토리얼 연출 담당: Resources/TutorialOpeningSettings에서 이미지/대사/초 단위 시간을 편집한다.
    /// 잔액 이미지는 이야기 속 소품이며 실제 Session 재화는 읽거나 변경하지 않는다. PNG 이동 시 meta GUID를 보존한다.</summary>
    [CreateAssetMenu(menuName="CookAndRun/Tutorial Opening")]
    public sealed class TutorialOpeningSettings:ScriptableObject
    {
        public Texture2D sighSheet,resolveSheet,speechBubble;
        public Sprite[] phoneFrames;
        public Sprite walletPhone,newsPhone,orderExclamation;
        [Tooltip("프론트: 발 중심에서 머리 옆까지, 캐릭터 실제 키 대비 X/Y 비율. 월드 방향은 오른쪽/위쪽.")]
        public Vector2 orderExclamationOffset=new Vector2(.50f,.90f);
        [Tooltip("프론트: 느낌표 높이/캐릭터 실제 키 비율. 원본 종횡비를 유지한다.")]
        [Range(.1f,.6f)] public float orderExclamationHeight=.32f;
        [TextArea] public string checkLine="남은 돈이… 얼마나 있더라?";
        [TextArea] public string balanceLine="이천 원이라니… 가게 준비에 다 써버렸네.";
        [TextArea] public string sighLine="배달 기사를 구할 돈도 없는데…";
        [TextArea] public string newsLine="어? 저 햄버거 가게가 국내 맛집 1위라고?";
        [TextArea] public string dreamLine="나도 언젠가… 사람들이 알아주는 가게를 만들고 싶어.";
        [TextArea] public string resolveLine="지금은 작아도, 맛으로는 지지 않을 거야.";
        [TextArea] public string orderLine="앗, 첫 주문이다!";
        [TextArea] public string startLine="좋아! 요리도 배달도 내가 직접!\n오늘부터 열심히 해보자!";
        [Min(0)] public float checkSeconds=2.2f,balanceSeconds=3.2f,sighSeconds=2.5f,newsSeconds=3.2f;
        [Min(0)] public float dreamSeconds=4f,resolveSeconds=2.8f,startSeconds=3.5f;
        [Min(0)] public float walletReadSeconds=1.2f,newsReadSeconds=2.2f,phoneFadeSeconds=.3f;
        [Min(1)] public float phoneReferenceHeightPixels=388;
        public float[] phoneFrameSeconds={.25f,.3f,.4f,.35f,.45f,.5f,.35f,.35f};
    }
}
