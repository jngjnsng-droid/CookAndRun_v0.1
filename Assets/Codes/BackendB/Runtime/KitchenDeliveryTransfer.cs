using CookAndRun.Cooking;
using UnityEngine;

namespace CookAndRun.Delivery
{
    /// <summary>씬 오브젝트를 보관하지 않는 포장 공유 연결. 같은 Play의 주방/배달 왕복에서 원본 봉투를 유지한다.</summary>
    public static class KitchenDeliveryTransfer
    {
        /// <summary>포장 담당이 주방 준비 시 연결하는 원본 상태. 배달은 읽기/확정 소비에 사용한다. null이면 배달 씬 단독 연습이다.</summary>
        public static PackingState Packing { get; set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Packing = null; }
    }
}
