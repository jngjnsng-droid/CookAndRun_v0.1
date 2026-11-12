using UnityEngine;

namespace CookAndRun.Cooking
{
    /// <summary>프론트/조리 담당: Resources/KitchenCookingConfig에서 이미지와 배치·시간을 Inspector로 조절한다.</summary>
    [CreateAssetMenu(menuName = "CookAndRun/Kitchen Cooking Config")]
    public sealed class KitchenCookingConfig : ScriptableObject
    {
        public Sprite inventoryFrame;
        public Sprite rawPatty, halfPatty, cookedPatty, burntPatty;
        public Sprite smokeA, smokeB, gaugeFrame, gaugeYellow, gaugeRed;
        public Sprite cookPrompt, collectPrompt;
        [Header("완성 패티 트레이: 원본 2048×682 맵 픽셀 좌표")]
        public Texture2D pattyTrayPromptTexture;
        public Rect pattyTrayPromptRect = new Rect(45, 165, 2040, 445);
        public Vector2 pattyTrayCenter = new Vector2(696, 310);
        public float pattyTrayPattyWidth = 52;
        public float pattyTrayColumnSpacing = 54;
        public float pattyTrayLayerHeight = 10;
        [Header("Kitchen 배경 이미지 내 철판 범위 (0~1, 아래쪽이 Y=0)")]
        public Vector2 grillHorizontalRange = new Vector2(0.024f, 0.189f);
        [Range(0, 1)] public float pattyHeight = 0.455f;
        [Min(0.01f)] public float interactionDistance = 0.9f;
        [Min(0.01f)] public float cookSeconds = 8f;
        [Min(0)] public float burnAfterSeconds = 5f;
        [Header("탐 방지 장치: 완성 후 추가 유예 시간(초), 1회 구매")]
        [Min(0)] public float pattyBurnGraceBonus = 5f;
        [Min(0)] public float fryerBurnGraceBonus = 5f;
        /// <summary>조리/상점 담당이 구매 유무로 패티의 완성 후 탐 유예 시간(초)을 읽는다. 기본값에 한 번만 더한다.</summary>
        public float PattyBurnAfterSeconds(bool purchased) => Mathf.Max(0, burnAfterSeconds) + (purchased ? Mathf.Max(0, pattyBurnGraceBonus) : 0);
        /// <summary>조리/상점 담당이 구매 유무로 감자튀김의 완성 후 탐 유예 시간(초)을 읽는다. 기본값에 한 번만 더한다.</summary>
        public float FryerBurnAfterSeconds(bool purchased) => Mathf.Max(0, burnAfterSeconds) + (purchased ? Mathf.Max(0, fryerBurnGraceBonus) : 0);
        [Header("뒤집개 강화: 레벨당 패티 조리 1초 단축, 최대 5레벨")]
        [Min(0.01f)] public float minimumPattyCookSeconds = 1f;
        /// <summary>조리/상점 담당이 현재 적용 단계(0~5)로 완성 시간(초)을 읽는다. 기본값을 변경하거나 차감 효과를 누적하지 않는다.</summary>
        public float PattyCookSeconds(int level) =>
            Mathf.Max(Mathf.Max(.01f, minimumPattyCookSeconds), cookSeconds - Mathf.Clamp(level, 0, 5));
        [Header("월드 표시 크기")]
        public float pattyWidth = 0.68f;
        public float promptWidth = 2.3f;
        public Vector3 promptOffset = new Vector3(0, 1.05f, 0);
        [Header("감자튀김: 두 바구니, 패티 시간의 1.5배")]
        [Tooltip("조리 가속기 구매 후 감자튀김의 완성 시간에만 곱합니다. 0.5는 12초 → 6초, 완성 후 탐 대기는 그대로입니다.")]
        [Range(0.1f, 1f)] public float purchasedFryerTimeMultiplier = 0.5f;
        [Header("감자튀김 2~5레벨: 기본 12초에 곱하는 배율")]
        [Tooltip("1레벨은 기존 purchasedFryerTimeMultiplier를 사용합니다. 배열 순서는 2,3,4,5레벨입니다.")]
        public float[] additionalFryerLevelMultipliers = { .45f, .40f, .35f, .30f };
        [Min(.01f)] public float minimumFryerCookSeconds = 1f;
        /// <summary>조리/상점 담당이 적용 단계(0~5)로 완성 시간(초)을 읽는다. 기본 시간에 배율을 한 번만 곱하고 최소 시간을 보장한다.</summary>
        public float FryerCookSeconds(int level)
        {
            level = Mathf.Clamp(level, 0, 5);
            float ratio = level == 0 ? 1 : purchasedFryerTimeMultiplier;
            if (level > 1 && additionalFryerLevelMultipliers != null && additionalFryerLevelMultipliers.Length > 0)
                ratio = additionalFryerLevelMultipliers[Mathf.Min(level - 2, additionalFryerLevelMultipliers.Length - 1)];
            return Mathf.Max(Mathf.Max(.01f, minimumFryerCookSeconds), cookSeconds * 1.5f * Mathf.Clamp(ratio, .01f, 1));
        }
        public Texture2D fryTexture, fryPromptTexture;
        [Tooltip("verification 맵에서 추출한 왼쪽/오른쪽 9프레임 시트. 각 칸은 96×112 픽셀입니다.")]
        public Texture2D[] fryerBasketTextures = new Texture2D[2];
        public Vector2 fryerMapSourceSize = new Vector2(2048, 682);
        public Rect[] fryerMapRects = { new Rect(408, 284, 96, 112), new Rect(512, 284, 96, 112) };
        public Texture2D fryInventoryTexture;
        public Rect fryInventoryRect = new Rect(284, 256, 686, 726);
        public Vector2 frySourceSize = new Vector2(2172, 724);
        public Rect fryFirstFrameRect = new Rect(12, 212, 239, 276);
        public Vector2 fryerBasketPivot = new Vector2(0.5f, 0.35f);
        public Vector2 fryPromptSourceSize = new Vector2(2058, 764);
        public Rect fryCookPromptRect = new Rect(137, 385, 1785, 341);
        public Rect fryCollectPromptRect = new Rect(137, 29, 1785, 341);
        public Vector2 fryerHorizontalRange = new Vector2(0.198f, 0.303f);
        [Range(0, 1)] public float fryerHeight = 0.465f;
        [Min(0.01f)] public float fryerBasketWidth = 1.12f;
        public float fryerPromptWidth = 2.3f;
        public Vector3 fryerPromptOffset = new Vector3(0, 1.1f, 0);
        [Header("냉장고: 1 캔 / 2 페트 / 3 제로 캔 / 4 제로 페트")]
        public Texture2D[] beverageTextures = new Texture2D[4];
        [Tooltip("1254×1254 기준 좌표로 환산한 음식 영역. 캔/병의 실제 원본 해상도에 맞춰 자동 환산합니다.")]
        public Rect[] beverageTextureRects = {
            new Rect(327.000000f, 192.000000f, 600.000000f, 817.000000f),
            new Rect(338.325967f, 122.975138f, 577.348066f, 969.078729f),
            new Rect(328.000000f, 192.000000f, 599.000000f, 817.000000f),
            new Rect(337.171271f, 122.109116f, 579.657459f, 969.944751f)
        };
        public Texture2D refrigeratorMenuTexture;
        public Vector2 refrigeratorMenuSourceSize = new Vector2(1199, 1312);
        public Rect refrigeratorMenuRect = new Rect(29, 107, 1141, 1114);
        [Tooltip("Kitchen 배경 이미지 내 냉장고 문 앞의 가로 범위 (0~1)")]
        public Vector2 refrigeratorHorizontalRange = new Vector2(0.855f, 0.985f);
        [Min(0.01f)] public float refrigeratorInteractionDistance = 0.9f;
        public float refrigeratorMenuWidth = 1.85f;
        public Vector3 refrigeratorMenuOffset = new Vector3(0.3f, 3.1f, 0);
        [Header("완성 햄버거 인벤토리와 상세 보기")]
        public Texture2D burgerInventoryTexture;
        public Sprite burgerDetailsCloseIcon;
        [Header("화면 하단 인벤토리 (8칸, 한 칸당 음식 하나)")]
        public Vector2 inventorySize = new Vector2(720, 110);
        public float inventoryBottomMargin = 22f;
        [Tooltip("CookInven 원본의 투명 여백을 제외할 픽셀 범위. 원본 에셋은 수정하지 않습니다.")]
        public Rect inventoryTextureRect = new Rect(32, 225, 2038, 300);
    }
}
