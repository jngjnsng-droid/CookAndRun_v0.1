using System;
using System.Collections.Generic;

namespace CookAndRun.Cooking
{
    /// <summary>보관 종류. 캔/페트와 일반/제로를 구분하며 포장 크기 S/L은 여기서 결정하지 않는다.</summary>
    public enum FoodItem { None, CookedPatty, ColaCan, ColaBottle, ZeroColaCan, ZeroColaBottle, FrenchFries }

    /// <summary>한 칸에 음식 하나를 저장하는 공용 보관 상태. 화면/씬/키 입력에 의존하지 않는다.</summary>
    public sealed class KitchenInventoryState
    {
        private readonly List<FoodItem> items = new List<FoodItem>();
        /// <summary>표시 담당이 읽는 전체 사용 칸 수와 최대 칸 수(개). 직접 변경하지 않는다.</summary>
        public int Count => items.Count;
        public int Capacity { get; }
        public KitchenInventoryState(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            Capacity = capacity;
        }
        private static bool Valid(FoodItem item) => item >= FoodItem.CookedPatty && item <= FoodItem.FrenchFries;
        /// <summary>표시 담당이 0부터 시작하는 슬롯을 읽는다. 빈 칸/범위 밖이면 None.</summary>
        public FoodItem GetItem(int slotIndex) => slotIndex >= 0 && slotIndex < Count ? items[slotIndex] : FoodItem.None;
        /// <summary>제조/포장 담당이 특정 재료의 현재 개수(개)를 읽는다.</summary>
        public int CountOf(FoodItem item)
        {
            int count = 0;
            foreach (var stored in items) if (stored == item) count++;
            return count;
        }
        /// <summary>획득 담당이 한 개 추가. 가득 참/미지원 종류면 변경 없이 false.</summary>
        public bool TryAdd(FoodItem item)
        {
            if (!Valid(item) || Count >= Capacity) return false;
            items.Add(item);
            return true;
        }
        /// <summary>클릭한 슬롯 하나를 폐기. 빈 칸이면 false. 남은 항목의 순서를 유지하며 왼쪽으로 모은다.</summary>
        public bool TryDiscardAt(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= Count) return false;
            items.RemoveAt(slotIndex);
            return true;
        }
        /// <summary>제조/포장 담당이 재료를 amount개 사용. 부족/0 이하/미지원이면 일부도 소모하지 않고 false.</summary>
        public bool TryConsume(FoodItem item, int amount)
        {
            if (!Valid(item) || amount <= 0 || CountOf(item) < amount) return false;
            for (int i = items.Count - 1; i >= 0 && amount > 0; i--)
                if (items[i] == item) { items.RemoveAt(i); amount--; }
            return true;
        }
    }
}
