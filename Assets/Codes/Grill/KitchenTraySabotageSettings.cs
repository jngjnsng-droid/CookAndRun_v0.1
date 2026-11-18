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
        public Texture2D drawerTexture;
        public Texture2D oddIngredients;
        [Header("버거 재료 방해")]
        public int[] burgerStages = { 4 };
        [Range(1, 12)] public int latestIngredientInsertion = 4;
        [Header("트레이 방해")]
        public int[] trayStages = { 4 };
        [Min(1)] public int requiredPatties = 3;
        [Min(0)] public int limitPerAttempt = 1; // 0이면 횟수 제한 없이 재발 대기 시간을 사용한다.
        [Min(0)] public float cooldownSeconds = 30f;
        [Min(.1f)] public float drawerSeconds = .7f;

        /// <summary>조립 담당: 현재 챕터 번호가 방해 재료 적용 목록에 있는지 읽는다.</summary>
        public bool AffectsBurger(int stage) => stage > 0 && System.Array.IndexOf(burgerStages, stage) >= 0;
        /// <summary>Kitchen 표시 담당: 현재 챕터 번호가 트레이 방해 적용 목록에 있는지 읽는다.</summary>
        public bool AffectsTray(int stage) => stage > 0 && System.Array.IndexOf(trayStages, stage) >= 0;
        [Min(.1f)] public float approachSeconds = 2.2f;
        [Min(.1f)] public float overturnSeconds = .85f;
        [Min(.1f)] public float escapeSeconds = 1.8f;
        [Min(.1f)] public float scatteredPattySeconds = .8f;
        [Range(.5f, 1.5f)] public float characterHeightScale = 1f;
    }
}
