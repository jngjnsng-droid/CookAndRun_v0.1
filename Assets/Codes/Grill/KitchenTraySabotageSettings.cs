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
        [Min(.1f)] public float approachSeconds = 2.2f;
        [Min(.1f)] public float overturnSeconds = .85f;
        [Min(.1f)] public float escapeSeconds = 1.8f;
        [Min(.1f)] public float scatteredPattySeconds = .8f;
        [Range(.5f, 1.5f)] public float characterHeightScale = 1f;
    }
}
