using System;
using System.Collections.Generic;

namespace CookAndRun.Cooking
{
    /// <summary>보관 종류. 캔/페트와 일반/제로를 구분하며 포장 크기 S/L은 여기서 결정하지 않는다.</summary>
    public enum FoodItem { None, CookedPatty, ColaCan, ColaBottle, ZeroColaCan, ZeroColaBottle, FrenchFries, Burger }

    /// <summary>한 칸에 음식 하나를 저장하는 공용 보관 상태. 화면/씬/키 입력에 의존하지 않는다.</summary>
    public sealed class KitchenInventoryState
    {
        private sealed class Entry
        {
            public readonly FoodItem Item;
            public readonly BurgerRecipe Burger;
            public Entry(FoodItem item, BurgerRecipe burger = null) { Item = item; Burger = burger; }
        }
        private readonly List<Entry> items = new List<Entry>();
        private readonly HashSet<string> storedBurgerIds = new HashSet<string>();
        private bool committingBurger;
        /// <summary>완성 버튼 담당이 읽는 버거 저장 가능 여부. 기존 8칸의 남은 공간을 사용하며 저장 중 재호출은 차단한다.</summary>
        public bool CanAddBurger => !committingBurger && Count < Capacity;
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
        public FoodItem GetItem(int slotIndex) => slotIndex >= 0 && slotIndex < Count ? items[slotIndex].Item : FoodItem.None;
        /// <summary>상세 표시 담당이 0부터 시작하는 슬롯의 버거 기록을 읽는다. 빈 슬롯/다른 음식이면 null이며 기록은 수정할 수 없다.</summary>
        public BurgerRecipe GetBurger(int slotIndex) => slotIndex >= 0 && slotIndex < Count ? items[slotIndex].Burger : null;

        /// <summary>
        /// 완성 담당이 기존 트레이 차감 함수를 전달해 버거 하나를 저장한다. 함수 인자는 실제 사용 패티 수(개)다.
        /// 가득 참/같은 ID/차감 실패/저장 중 재호출이면 등록하지 않고 false다. 패티 0개는 차감 함수를 호출하지 않는다.
        /// 저장 중에는 재진입한 다른 슬롯 변경도 차단하여 공간 확인 후 차감만 되는 상황을 막는다.
        /// </summary>
        public bool TryAddBurger(BurgerRecipe burger, Func<int, bool> consumePatties)
        {
            if (burger == null || consumePatties == null || !CanAddBurger || storedBurgerIds.Contains(burger.Id)) return false;
            committingBurger = true;
            try
            {
                if (burger.PattyCount > 0 && !consumePatties(burger.PattyCount)) return false;
                items.Add(new Entry(FoodItem.Burger, burger));
                storedBurgerIds.Add(burger.Id);
                return true;
            }
            finally { committingBurger = false; }
        }
        /// <summary>제조/포장 담당이 특정 재료의 현재 개수(개)를 읽는다.</summary>
        public int CountOf(FoodItem item)
        {
            int count = 0;
            foreach (var stored in items) if (stored.Item == item) count++;
            return count;
        }
        /// <summary>획득 담당이 한 개 추가. 가득 참/미지원 종류면 변경 없이 false.</summary>
        public bool TryAdd(FoodItem item)
        {
            if (committingBurger || !Valid(item) || Count >= Capacity) return false;
            items.Add(new Entry(item));
            return true;
        }
        // 봉투로 옮긴 실제 항목을 복원한다. 버거 ID의 중복 입고 기록은 포장 중에도 남아 있다.
        internal void RestorePackedFoods(IReadOnlyList<PackedFood> foods)
        {
            foreach (var food in foods)
                items.Add(new Entry(food.Item, food.Burger));
        }
        /// <summary>클릭한 슬롯 하나를 폐기. 빈 칸이면 false. 남은 항목의 순서를 유지하며 왼쪽으로 모은다.</summary>
        public bool TryDiscardAt(int slotIndex)
        {
            if (committingBurger || slotIndex < 0 || slotIndex >= Count) return false;
            items.RemoveAt(slotIndex);
            return true;
        }
        /// <summary>포장 담당이 완성 음식만 target으로 옮긴다. 패티는 남기고 순서/버거 재료 기록을 보존한다.
        /// 공간 부족/null/동일 보관함/저장 처리 중이면 0이며 양쪽 상태를 유지한다. 반환 단위는 음식 개수다.</summary>
        public int MoveFinishedFoodsTo(KitchenInventoryState target)
        {
            if (target == null || ReferenceEquals(this, target) || committingBurger || target.committingBurger) return 0;
            var moving = items.FindAll(e => e.Item != FoodItem.CookedPatty);
            if (moving.Count == 0 || moving.Count > target.Capacity - target.Count) return 0;
            foreach (var entry in moving)
                if (entry.Burger != null && target.storedBurgerIds.Contains(entry.Burger.Id)) return 0;
            foreach (var entry in moving)
            {
                target.items.Add(entry);
                if (entry.Burger != null) target.storedBurgerIds.Add(entry.Burger.Id);
            }
            items.RemoveAll(e => e.Item != FoodItem.CookedPatty);
            return moving.Count;
        }
        /// <summary>제조/포장 담당이 재료를 amount개 사용. 부족/0 이하/미지원이면 일부도 소모하지 않고 false.</summary>
        public bool TryConsume(FoodItem item, int amount)
        {
            if (committingBurger || !Valid(item) || amount <= 0 || CountOf(item) < amount) return false;
            for (int i = items.Count - 1; i >= 0 && amount > 0; i--)
                if (items[i].Item == item) { items.RemoveAt(i); amount--; }
            return true;
        }
    }
}
