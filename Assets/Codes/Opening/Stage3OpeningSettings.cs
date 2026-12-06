using UnityEngine;
namespace CookAndRun.Opening
{
    /// <summary>프론트 연출 설정. 초 단위 시간/대사/참조만 조절하며 주문·재화·영업 시계는 A가 관리한다.</summary>
    [CreateAssetMenu(menuName="CookAndRun/Stage 3 Opening")]
    public sealed class Stage3OpeningSettings : ScriptableObject
    {
        public Sprite[] characterFrames, meetingFrames;
        /// <summary>프론트 연결: 시작 팻말 원본. null이면 팻말을 생략한다.</summary>
        public Sprite stageBanner;
        /// <summary>프론트 연결: 글자가 없는 팻말 위에 표시할 스테이지 제목. 비어 있으면 팻말 그림만 표시한다.</summary>
        public string stageTitle;
        /// <summary>프론트 연결: 4번 첫 대사 뒤 보여줄 재료 클로즈업 원본. null이면 컷만 생략하며 실제 재료/주문 상태는 바꾸지 않는다.</summary>
        public Sprite disturbedIngredients;
        /// <summary>프론트 연결: 각 프레임의 불투명 몸체 높이(px). 에셋 연결 도구가 기록하며 게임 상태는 변경하지 않는다.</summary>
        public float[] frameHeights;
        /// <summary>프론트 연결: 연출 전용 주문 소리. 주문 생성 없이 한 번 재생하고 스킵 시 중단한다.</summary>
        public AudioClip orderSound;
        public Texture2D tutorialBubble;
        public Font dialogueFont;
        public string[] bossLines={"요즘 이 가게가 뜨고 있는 것 같네?","장난 좀 한 번 쳐봐야겠어 흐흐흐..."};
        public string[] chefLines={"오늘은 뭔가 불길한 예감이 드는걸...","에이, 뭔일 있겠어?","오늘 하루도 열심히 해보자!"};
        /// <summary>프론트 연출 담당: 회의실 페이드인 완료 후 첫 대사까지 애니메이션만 재생하는 시간(초).</summary>
        [Min(0)] public float meetingLeadInSeconds=2f;
        [Min(.01f)] public float bossDialogueSeconds=3f,chefDialogueSeconds=2.5f,meetingFrameSeconds=.75f,fadeSeconds=.7f;
        /// <summary>프론트 연출 담당: 회의실에서 주방으로 전환할 때 어두워지는 시간과 밝아지는 시간(초).</summary>
        [Min(.01f)] public float meetingFadeOutSeconds=2f,kitchenFadeInSeconds=2f;
        /// <summary>프론트 연출 담당: 회의실 암전 완료 후 주방 페이드인 전 검은 화면 유지 시간(초).</summary>
        [Min(0)] public float kitchenBlackHoldSeconds=1f;
        [Min(.01f)] public float returnCameraSeconds=1.2f,actorBlendSeconds=.35f;
        [Min(1)] public float referenceHeightPixels=310f,cameraPadding=1.2f;
        [Min(.1f)] public float characterScale=.97f;
        public bool allowSpaceSkip=true;
    }
}
