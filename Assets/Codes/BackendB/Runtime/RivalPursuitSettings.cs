using UnityEngine;

namespace CookAndRun.Delivery
{
    /// <summary>배달 프론트 Inspector 설정. 스테이지 번호 및 월드 거리·초 단위로 추격 조건을 조절한다.</summary>
    [CreateAssetMenu(menuName = "CookAndRun/Rival Delivery Pursuit")]
    public sealed class RivalPursuitSettings : ScriptableObject
    {
        public int[] stages = { 4 };
        public Texture2D escapeAtlas;
        public Texture2D boundTexture;
        [Min(.2f)] public float catchDistance = 1.15f;
        [Min(.2f)] public float boundSeconds = 4;
        [Min(0)] public float recaptureDelay = .9f;
        [Min(.1f)] public float fleeSpeed = 4;
        [Min(.5f)] public float spawnDistance = 4.5f;
    }
}
