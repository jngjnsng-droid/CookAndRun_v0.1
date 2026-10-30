using System.Collections.Generic;
using UnityEngine;

namespace CookAndRun.Cooking
{
    /// <summary>F 조리 담당이 제공하는 현재 접근 가능한 가장 가까운 칸까지의 거리 제곱. 차단/범위 밖은 양의 무한대.</summary>
    public interface ICookingInteraction
    {
        float InteractionDistanceSquared { get; }
    }

    /// <summary>그릴/튀김기가 같은 F를 공유한다. 현재 위치에서 가장 가까운 조리 기구 하나만 입력과 안내를 갖는다.</summary>
    public static class GrillInteractionInput
    {
        private static int consumedFrame = -1;
        private static readonly List<ICookingInteraction> stations = new List<ICookingInteraction>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { consumedFrame = -1; stations.Clear(); }
        /// <summary>조리 기구 OnEnable에서 등록하고 OnDisable에서 해제한다. 중복 등록은 무시한다.</summary>
        public static void Register(ICookingInteraction station) { if (!stations.Contains(station)) stations.Add(station); }
        public static void Unregister(ICookingInteraction station) { stations.Remove(station); }
        /// <summary>표시/입력 담당이 현재 가장 가까운 기구인지 확인한다. 동거리이면 먼저 등록된 기구 하나를 사용한다.</summary>
        public static bool IsNearest(ICookingInteraction station)
        {
            ICookingInteraction nearest = null;
            float distance = float.PositiveInfinity;
            foreach (var candidate in stations)
            {
                float next = candidate.InteractionDistanceSquared;
                if (next < distance) { distance = next; nearest = candidate; }
            }
            return ReferenceEquals(nearest, station);
        }
        /// <summary>거리/차단 판정 후 호출. 가장 가까운 기구에만 프레임당 F 한 번을 지급한다.</summary>
        public static bool TryConsumePress(ICookingInteraction station) => IsNearest(station) && TryConsumePress();
        /// <summary>기존 F 호출 호환. 다른 조리 기구는 station 인자를 받는 함수를 사용한다.</summary>
        public static bool TryConsumePress()
        {
            if (consumedFrame == Time.frameCount || !Input.GetKeyDown(KeyCode.F)) return false;
            consumedFrame = Time.frameCount;
            return true;
        }
    }
}
