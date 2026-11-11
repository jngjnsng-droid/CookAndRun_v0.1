using System;

namespace CookAndRun.Cooking
{
    /// <summary>트레이 수량의 단일 상태. 씬/UI에 의존하지 않으며 저장된 개수를 생성자로 복원한다.</summary>
    public sealed class PattyTrayState
    {
        /// <summary>조립/표시 담당이 읽는 완성 패티 개수. 단위 개, 직접 변경 불가.</summary>
        public int Count { get; private set; }
        public PattyTrayState(int savedCount = 0) { Count = Math.Max(0, savedCount); }
        /// <summary>인벤토리 담당이 내려놓기 요청 때 호출. 완성 패티만 전부 이동하며 반환값은 이동 개수. 빈 보관함/정수 범위 초과는 0, 양쪽 모두 유지.</summary>
        public int DepositAll(KitchenInventoryState inventory)
        {
            if (inventory == null) return 0;
            int amount = inventory.CountOf(FoodItem.CookedPatty);
            if (amount == 0 || amount > int.MaxValue - Count || !inventory.TryConsume(FoodItem.CookedPatty, amount)) return 0;
            Count += amount;
            return amount;
        }
        /// <summary>자동 조리 담당의 완성 패티 1개 입고. 정수 상한이면 false이며 개수를 유지한다.</summary>
        public bool TryAddCookedPatty()
        {
            if (Count == int.MaxValue) return false;
            Count++;
            return true;
        }
        /// <summary>조립 확정 시 amount개 사용. 0 이하/부족은 false이며 일부 차감하지 않는다.</summary>
        public bool TryConsume(int amount)
        {
            if (amount <= 0 || amount > Count) return false;
            Count -= amount;
            return true;
        }
    }
}
