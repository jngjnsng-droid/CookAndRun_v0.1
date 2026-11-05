using System;
using UnityEngine;

namespace CookAndRun.Cooking
{
    /// <summary>패티/감자튀김/음료가 공유하는 8칸 보관함. 기존 그릴 참조 보존을 위해 컴포넌트 이름은 유지한다.</summary>
    public sealed class KitchenPattyInventory : CookedPattyReceiver
    {
        [SerializeField] private int cookedPattyCount;
        private static KitchenInventoryState storage = new KitchenInventoryState(8);
        private static event Action StorageChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSharedStorage()
        {
            storage = new KitchenInventoryState(8);
            BurgerDraftWorkspace.Reset();
            StorageChanged = null;
        }

        /// <summary>새 게임/본편 재도전 연결에서만 호출. 이전 시도의 음식과 버거 기록을 비우며 일반 씬 이동에서는 호출하지 않는다.</summary>
        public static void ResetForNewAttempt() { BurgerDraftWorkspace.Reset();storage=new KitchenInventoryState(8);NotifySharedChanged(); }
        private void OnEnable() { StorageChanged += NotifyChanged; NotifyChanged(); }
        private void OnDisable() { StorageChanged -= NotifyChanged; }

        /// <summary>조립 담당이 읽는 공용 인벤토리 공간 여부. 같은 실행의 씬 이동에는 저장 상태를 유지하고 새 Play에서만 초기화한다.</summary>
        public static bool CanStoreBurger => storage.CanAddBurger;
        /// <summary>완성 담당이 재료 기록과 기존 트레이 차감 함수를 전달해 한 번 저장한다. 실패 시 false, 성공 시 열린 인벤토리에 Changed를 알린다. 화면에서 재차 차감하지 않는다.</summary>
        public static bool TryStoreBurger(BurgerRecipe burger, Func<int, bool> consumePatties)
        {
            if (!storage.TryAddBurger(burger, consumePatties)) return false;
            NotifySharedChanged();
            return true;
        }
        /// <summary>상세 표시 담당이 0부터 시작하는 슬롯의 버거 기록을 읽는다. 해당 슬롯이 버거가 아니면 null이다. 씬 재진입 시 현재 Count/GetItem/GetBurger를 즉시 읽어 표시한다.</summary>
        public BurgerRecipe GetBurger(int slotIndex) => storage.GetBurger(slotIndex);
        /// <summary>프론트 표시용 전체 사용 칸 수(개). 패티 수는 CookedPattyCount 또는 CountOf로 읽는다.</summary>
        public int Count => storage.Count;
        public int Capacity => storage.Capacity;
        /// <summary>햄버거 제조 담당이 읽는 구운 패티 수(개). 실제 투입 시 TryConsume 성공을 확인한다.</summary>
        public int CookedPattyCount => storage.CountOf(FoodItem.CookedPatty);
        /// <summary>제조/포장 표시 담당이 0부터 시작하는 슬롯을 읽는다. 빈 칸/범위 밖이면 None.</summary>
        public FoodItem GetItem(int slotIndex) => storage.GetItem(slotIndex);
        /// <summary>제조/포장 담당이 재료별 현재 수량(개)을 읽는다. 표시 값으로 실제 개수를 직접 수정하지 않는다.</summary>
        public int CountOf(FoodItem item) => storage.CountOf(item);
        /// <summary>프론트 OnEnable에서 구독 후 슬롯/CountOf를 즉시 읽고 OnDisable에서 해제한다. 종류만 달라져도 발생하며 인자는 전체 사용 칸 수다.</summary>
        public event Action<int> Changed;
        /// <summary>그릴 회수 시 호출. 모든 음식의 합계가 8개이면 false이며 철판의 패티를 유지한다.</summary>
        public override bool TryAddCookedPatty() => TryAddItem(FoodItem.CookedPatty);
        /// <summary>냉장고 등 획득 담당이 한 개 추가. 만원/잘못된 종류면 false, 성공 시 Changed 한 번.</summary>
        public bool TryAddItem(FoodItem item)
        {
            if (!storage.TryAdd(item)) return false;
            NotifySharedChanged();
            return true;
        }
        /// <summary>프론트가 0부터 시작하는 슬롯을 클릭해 한 개 폐기. 빈 칸은 false. 남은 항목은 순서를 유지한다.</summary>
        public bool TryDiscardItem(int slotIndex)
        {
            if (!storage.TryDiscardAt(slotIndex)) return false;
            NotifySharedChanged();
            return true;
        }
        /// <summary>기존 패티 전용 호출 호환. 해당 칸이 패티일 때만 폐기하며 음료는 변경하지 않는다.</summary>
        public bool TryDiscardPatty(int slotIndex) => GetItem(slotIndex) == FoodItem.CookedPatty && TryDiscardItem(slotIndex);
        /// <summary>제조/포장 담당이 재료 amount개를 투입할 때 호출. 부족하면 일부도 차감하지 않고 false, 성공 시 Changed 한 번. 화면 투입 확정 시 한 번만 호출한다.</summary>
        public bool TryConsume(FoodItem item, int amount = 1)
        {
            if (!storage.TryConsume(item, amount)) return false;
            NotifySharedChanged();
            return true;
        }
        /// <summary>트레이 담당이 F 내려놓기 때 호출. 완성 패티 전부를 target에 옮겨 저장하며 이동 개수를 반환. null/빈 인벤토리는 0. 양쪽 상태 반영 후 이벤트가 발생하므로 화면은 추가 차감하지 않는다.</summary>
        public int MoveAllCookedPattiesTo(PattyTrayStock target)
        {
            if (target == null) return 0;
            int moved = target.Deposit(storage);
            if (moved == 0) return 0;
            target.NotifyChanged();
            NotifySharedChanged();
            return moved;
        }
        /// <summary>포장대 담당이 F 확정 시 한 번 호출. 완성 음식만 이동하며 패티는 남긴다.
        /// 반환값은 이동한 개수(0이면 변경 없음). 양쪽 저장 후 Changed를 알리므로 화면에서 추가 차감하지 않는다.</summary>
        public int MoveFinishedFoodsTo(PackingState target)
        {
            if (target == null) return 0;
            int moved = target.Deposit(storage);
            if (moved > 0) NotifySharedChanged();
            return moved;
        }
        private static void NotifySharedChanged()
        {
            if (StorageChanged == null) return;
            foreach (Action listener in StorageChanged.GetInvocationList())
                try { listener(); } catch (Exception error) { Debug.LogException(error); }
        }
        private void NotifyChanged()
        {
            cookedPattyCount = CookedPattyCount;
            if (Changed == null) return;
            foreach (Action<int> listener in Changed.GetInvocationList())
                try { listener(storage.Count); } catch (Exception error) { Debug.LogException(error, this); }
        }
    }
}
