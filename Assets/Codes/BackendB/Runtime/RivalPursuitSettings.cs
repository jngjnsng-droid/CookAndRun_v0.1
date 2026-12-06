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
        [Tooltip("추격을 포기하는 플레이어와의 가로 거리(월드 단위)")]
        [Min(.2f)] public float loseChaseDistance = 8f;
        [Tooltip("거리 조건이 연속으로 유지되어야 하는 시간(초)")]
        [Min(.1f)] public float loseChaseSeconds = 1f;
        [Min(.1f)] public float boundSeconds = 12f;
    }
}
