using UnityEngine;

namespace CookAndRun.Cooking
{
    /// <summary>Stage 4 트레이 방해의 표시 담당 설정. 조리 시간·구매 데이터는 변경하지 않는다.</summary>
    [CreateAssetMenu(menuName = "CookAndRun/Stage 4 Tray Sabotage")]
    public sealed class KitchenTraySabotageSettings : ScriptableObject
    {
        public Texture2D overturnAtlas;
        public Texture2D escapeAtlas;
        public Sprite emptyTray;
        public Texture2D drawerTexture; // 다른 표시에서 참조할 수 있는 기존 에셋을 보존한다.
        public Texture2D cabinetMotionAtlas;
        public Texture2D crawlRiseAtlas;
        public Texture2D trayLiftAtlas;
        public Texture2D restoredCountertop;
        [Header("Stage 4 전용 조리대 복원 / 원본 트레이 분리 영역")]
        public Rect countertopMapRect = new Rect(614, 278, 156, 65);
        public Rect trayMapRect = new Rect(617, 282, 148, 54);
        [Header("들기 동작: 각 프레임의 손 접점(왼쪽 위 원점, 픽셀)")]
        public Vector2[] trayHandPixels = {
            new Vector2(210, 258),
            new Vector2(181, 254),
            new Vector2(294, 216),
            new Vector2(242, 186),
            new Vector2(220, 193),
            new Vector2(226, 158),
            new Vector2(226, 126),
            new Vector2(240, 121),
            new Vector2(238, 103),
            new Vector2(245, 140),
            new Vector2(140, 229),
            new Vector2(119, 232)
        };
        [Range(30, 120)] public float spillAngle = 70f;
        [Tooltip("손을 놓은 뒤 독립 포물선으로 조리대에 착지하기까지의 시간(초)")]
        [Min(.1f)] public float trayReturnSeconds = .9f;
        public Texture2D oddIngredients;
        [Header("버거 재료 방해")]
        public int[] burgerStages = { 4 };
        [Tooltip("대체 위치를 첫 재료부터 이 위치까지 무작위로 한 번 정한다.")]
        [Range(1, 12)] public int latestIngredientInsertion = 4;
        public Sprite toyCar, kimchi, doenjang, tofu, seaweed;
        [Header("트레이 방해")]
        public int[] trayStages = { 4 };
        [Min(1)] public int requiredPatties = 3;
        [Min(0)] public int limitPerAttempt = 1; // 0이면 횟수 제한 없이 재발 대기 시간을 사용한다.
        [Min(0)] public float cooldownSeconds = 30f;
        [Header("등장 문: Kitchen 원본 2048×682, 아래쪽이 Y=0")]
        public Rect doorMapRect = new Rect(211, 166, 174, 77);
        [Min(.1f)] public float doorOpenSeconds = .15f;
        [Tooltip("기어 나오기의 최소 시간. 실제 거리에 따른 재생 시간이 더 길면 그 시간을 사용한다.")]
        [Min(.1f)] public float emergeSeconds = .42f;
        [Range(.1f, 1f)] public float crawlSpeedRatio = .90f;
        [Min(.1f)] public float riseSeconds = .35f;
        [Min(.1f)] public float doorCloseSeconds = .12f;
        [Header("바닥 이동: 기준 속도(월드 단위/초), 달리기 시간(초), 보폭(월드 단위)")]
        [Tooltip("문에서 기어 나오는 속도를 계산하는 기준값")]
        [Min(.1f)] public float approachSpeed = 6.5f;
        internal const float MinimumActionSeconds = .05f;
        [Min(MinimumActionSeconds)] public float approachSeconds = .10f;
        [Min(.1f)] public float escapeSeconds = .25f;
        [Min(.1f)] public float approachStride = 1.6f;
        [Min(.1f)] public float runningStride = 2.1f;

        /// <summary>조립 담당: 현재 챕터 번호가 방해 재료 적용 목록에 있는지 읽는다.</summary>
        public bool AffectsBurger(int stage) => stage > 0 && System.Array.IndexOf(burgerStages, stage) >= 0;
        /// <summary>Kitchen 표시 담당: 현재 챕터 번호가 트레이 방해 적용 목록에 있는지 읽는다.</summary>
        public bool AffectsTray(int stage) => stage > 0 && System.Array.IndexOf(trayStages, stage) >= 0;
        [Tooltip("트레이를 잡고 들어 올려 손에서 놓기까지의 시간(초)")]
        [Min(MinimumActionSeconds)] public float overturnSeconds = .10f;
        [Min(.1f)] public float scatteredPattySeconds = .8f;
        [Tooltip("패티가 화면 유리에 붙은 뒤 미끄러지기 시작할 때까지의 대기 시간(초)")]
        [Min(0f)] public float glassHoldSeconds = .61f;
        [Range(.5f, 1.5f)] public float characterHeightScale = 1f;
    }
}
