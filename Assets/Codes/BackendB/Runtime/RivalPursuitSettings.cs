using System;
using UnityEngine;

namespace CookAndRun.Delivery
{
    /// <summary>배달 프론트 Inspector 설정. 스테이지 번호 및 월드 거리·초 단위로 추격 조건을 조절한다.</summary>
    [CreateAssetMenu(menuName = "CookAndRun/Rival Delivery Pursuit")]
    public sealed class RivalPursuitSettings : ScriptableObject
    {
        [Serializable]
        public struct ResidentHandoff
        {
            public string residentId;
            public Sprite reach;
            public Sprite hold;
            public Vector2 grip;
        }

        public int[] stages = { 4 };
        public Sprite[] deliveryFrames;
        public Sprite[] handoffFrames;
        public ResidentHandoff[] residentHandoffs = Array.Empty<ResidentHandoff>();
        public Sprite[] runningFrames;
        public Sprite[] boundFrames;
        [Min(.2f)] public float catchDistance = 1.15f;
        [Min(.2f)] public float approachDistance = 3f;
        [Min(.1f)] public float boundSeconds = 12f;
    }
}
