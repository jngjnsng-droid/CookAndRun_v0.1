using UnityEngine;
namespace CookAndRun.Opening
{
    /// <summary>프론트 연출 담당: Resources/Stage2EndingSettings의 참조/초 단위 시간을 Inspector에서 조절한다.
    /// 재화/클리어 규칙은 수정하지 않는다. 카드와 휴대폰의 글씨는 원본 이미지를 그대로 표시한다.</summary>
    [CreateAssetMenu(menuName="CookAndRun/Stage 2 Ending")]
    public sealed class Stage2EndingSettings:ScriptableObject
    {
        public Sprite[] characterFrames,reviewCards;
        public Sprite phoneScreen;
        [TextArea] public string checkLine="정신없이 일만 하다 보니까 리뷰를 챙겨보지 못했네…";
        [TextArea] public string surpriseLine="어…? 리뷰가 이렇게 많이?!";
        [TextArea] public string resolveLine="좋아! 앞으로 이렇게만 하자!";
        [TextArea] public string cheerLine="아자아자!";
        public float[] frameSeconds={.4f,.5f,.3f,.3f,.25f,.3f,.4f,.4f,.4f,.3f,.4f,.4f};
        [Min(0)] public float checkDialogueSeconds=2.6f,surpriseDialogueSeconds=1.6f,resolveDialogueSeconds=1.8f;
        [Min(.01f)] public float fadeSeconds=.4f,zoomSeconds=.6f,phoneFadeSeconds=.2f,finalFadeSeconds=1.2f;
        [Min(0)] public float phoneHeaderSeconds=.8f,cardReadSeconds=2.6f,cardEnterSeconds=.3f,listFinalMoveSeconds=.3f,listFinalHoldSeconds=.35f;
        [Min(0)] public float finalHoldSeconds=1f;
        [Tooltip("기합 한 박자의 월드 좌표 상하 이동량. X/Y 크기는 변경하지 않는다.")]
        [Min(0)] public float cheerLift=.045f;
        [Min(1)] public float referenceHeightPixels=295,cameraPadding=1.2f;
        [Min(.1f)] public float characterScale=.97f;
        public Vector2 actorOffset;
        [Range(.3f,.98f)] public float phoneScreenFraction=.96f;
        public Color phoneBackdrop=new Color(.025f,.008f,.003f,1);
        [Tooltip("선택한 휴대폰 원본의 빈 목록 영역. 좌하단 기준 정규화 좌표")]
        public Vector2 reviewViewportMin=new Vector2(.185f,.108f),reviewViewportMax=new Vector2(.79f,.59f);
        [Range(0,1)] public float cardCenterY=.55f,cardStep=.4f,cardRise=.06f,listFinalScroll=.12f;
        [Header("선택 사항 — None이면 무음으로 진행")]
        public AudioClip surpriseSound,cardSound;
        [Range(0,1)] public float surpriseVolume=.4f,cardVolume=.18f;
        public bool allowSpaceSkip=true;
    }
}
