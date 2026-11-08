using UnityEngine;

namespace CookAndRun.Opening
{
    /// <summary>프론트 연출 담당: Resources/Stage1OpeningSettings에서 참조/초 단위 시간을 조절한다.
    /// 주문/재화/영업 제한 시간은 이 에셋에서 변경하지 않는다. 모든 스프라이트는 기존 PNG의 분할 참조다.</summary>
    [CreateAssetMenu(menuName = "CookAndRun/Stage 1 Opening")]
    public sealed class Stage1OpeningSettings : ScriptableObject
    {
        [Header("좌상단부터 읽기 4장 / 한숨 4장 / 결심 4장")]
        public Sprite[] characterFrames;
        [Tooltip("원본 픽셀 기준 서 있는 몸체의 키. 모든 프레임에 같은 배율을 적용한다.")]
        public float referenceHeightPixels = 281;
        [Tooltip("원래 플레이어 기준 연출 캐릭터의 균일 크기 배율. 카메라 확대와 별도로 적용한다.")]
        [Range(.8f,1.1f)] public float characterScale = .97f;
        [Header("튜토리얼과 같은 말풍선/게임 글꼴")]
        public Texture2D tutorialBubble;
        public Font dialogueFont;
        [TextArea] public string worryLine = "월세가 벌써 밀렸네…";
        [TextArea] public string resolveLine = "오늘 장사해서 꼭 내자!";
        [Header("소품 (글씨가 있는 배너에는 텍스트를 겹치지 않음)")]
        public Sprite sparkle, stageBanner;
        [Tooltip("내쉬는 순서: 작은 입김 → 중간 → 큰 입김") ]
        public Sprite[] sighFrames;
        [Header("시작 고지서 — 원본의 월세 제목/미납 도장을 그대로 사용")]
        public Sprite invoice, overdueInvoice, stampTool, stampImpact;
        [Min(.1f)] public float stampSeconds = 2.4f;
        [Tooltip("종이 표시 후 도장이 내려오기 시작하기까지의 대기 시간(초)")]
        [Min(0)] public float stampWaitSeconds = .88f;
        [Tooltip("도장이 내려와 종이에 닿기까지의 시간(초). 전체 연출 길이와 별도로 조절한다.")]
        [Min(.01f)] public float stampDescentSeconds = .12f;
        public Vector2 invoiceSize = new Vector2(480, 510);
        [Header("시간 (초) — 도장 뒤 캐릭터 10초 + 배너 3초 + 페이드 1초")]
        [Min(.01f)] public float openingHoldSeconds = 1.2f;
        public float[] frameSeconds = { .5f, .5f, .5f, .5f, .6f, .6f, .6f, .6f, .8f, .8f, .8f, .8f };
        [Min(.01f)] public float returnCameraSeconds = 1.2f;
        [Min(0)] public float bannerHoldSeconds = 3;
        [Min(.01f)] public float bannerFadeSeconds = 1;
        [Header("월드 구도 (기존 플레이어 키에 대한 배율)")]
        [Min(.1f)] public float characterCameraHeight = .9f;
        [Min(1)] public float overviewPadding = 1.03f;
        [Header("상단 중앙 배너 — 1920×1080 기준 Canvas 크기/위치")]
        public Vector2 bannerSize = new Vector2(760, 190);
        public Vector2 bannerPosition = new Vector2(0, -56);
        [Header("선택 사항: 미연결이어도 정상 재생")]
        public AudioClip stampSound, resolveSound;
    }
}
