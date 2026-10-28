namespace CookAndRun.Cooking
{
    /// <summary>기존 패티 전용 연결의 호환 어댑터. 실제 보관 규칙은 공용 KitchenInventoryState를 사용한다.</summary>
    public sealed class PattyInventoryState
    {
        private readonly KitchenInventoryState storage;
        public int Count => storage.Count;
        public int Capacity => storage.Capacity;
        public PattyInventoryState(int capacity) { storage = new KitchenInventoryState(capacity); }
        public bool TryAdd() => storage.TryAdd(FoodItem.CookedPatty);
        public bool TryDiscardAt(int slotIndex) => storage.TryDiscardAt(slotIndex);
    }
}
