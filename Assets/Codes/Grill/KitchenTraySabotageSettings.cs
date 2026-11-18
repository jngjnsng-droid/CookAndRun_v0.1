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
        public Texture2D walkingAtlas;
        public Texture2D cabinetMotionAtlas;
        public Texture2D crawlRiseAtlas;
        public Texture2D trayLiftAtlas;
        public Texture2D restoredCountertop;
        [Header("Stage 4 전용 조리대 복원 / 원본 트레이 분리 영역")]
        public Rect countertopMapRect = new Rect(614, 278, 156, 65);
        public Rect trayMapRect = new Rect(617, 282, 148, 54);
        [Header("들기 동작: 각 프레임의 손 접점(왼쪽 위 원점, 픽셀)")]
        public Vector2[] trayHandPixels = {
            new Vector2(263, 333), new Vector2(232, 198), new Vector2(212, 151), new Vector2(216, 162),
            new Vector2(202, 114), new Vector2(204, 122), new Vector2(220, 128), new Vector2(163, 355)
        };
        [Range(30, 120)] public float spillAngle = 70f;
        [Tooltip("손을 놓은 뒤 독립 포물선으로 조리대에 착지하기까지의 시간(초)")]
        [Min(.1f)] public float trayReturnSeconds = .9f;
        public Texture2D oddIngredients;
        [Header("버거 재료 방해")]
        public int[] burgerStages = { 4 };
        [Range(1, 12)] public int latestIngredientInsertion = 4;
        [Header("트레이 방해")]
        public int[] trayStages = { 4 };
        [Min(1)] public int requiredPatties = 3;
        [Min(0)] public int limitPerAttempt = 1; // 0이면 횟수 제한 없이 재발 대기 시간을 사용한다.
        [Min(0)] public float cooldownSeconds = 30f;
        [Header("등장 문: Kitchen 원본 2048×682, 아래쪽이 Y=0")]
        public Rect doorMapRect = new Rect(211, 166, 174, 77);
        [Min(.1f)] public float doorOpenSeconds = .25f;
        [Tooltip("기어 나오기의 최소 시간. 실제 거리에 따른 재생 시간이 더 길면 그 시간을 사용한다.")]
        [Min(.1f)] public float emergeSeconds = .9f;
        [Range(.1f, 1f)] public float crawlSpeedRatio = .65f;
        [Min(.1f)] public float riseSeconds = 1f;
        [Min(.1f)] public float doorCloseSeconds = .3f;
        [Header("바닥 이동: 초당 월드 거리 / 한 걸음 주기의 월드 거리")]
        [Min(.1f)] public float walkSpeed = 3f;
        [Min(.1f)] public float escapeSpeed = 7f;
        [Min(.1f)] public float walkingStride = 1.25f;
        [Min(.1f)] public float runningStride = 2.1f;

        /// <summary>조립 담당: 현재 챕터 번호가 방해 재료 적용 목록에 있는지 읽는다.</summary>
        public bool AffectsBurger(int stage) => stage > 0 && System.Array.IndexOf(burgerStages, stage) >= 0;
        /// <summary>Kitchen 표시 담당: 현재 챕터 번호가 트레이 방해 적용 목록에 있는지 읽는다.</summary>
        public bool AffectsTray(int stage) => stage > 0 && System.Array.IndexOf(trayStages, stage) >= 0;
        [Min(.1f)] public float overturnSeconds = 1.6f;
        [Min(.1f)] public float scatteredPattySeconds = .8f;
        [Range(.5f, 1.5f)] public float characterHeightScale = 1f;
    }
}
