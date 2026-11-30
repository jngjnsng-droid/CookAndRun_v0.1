using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CookAndRun.Cooking
{
    /// <summary>배달/B 담당이 읽는 봉투 안 음식 한 개. 종류와 버거 재료 기록을 보존하며 수정할 수 없다.</summary>
    public sealed class PackedFood
    {
        public FoodItem Item { get; }
        public BurgerRecipe Burger { get; }
        internal PackedFood(FoodItem item, BurgerRecipe burger) { Item = item; Burger = burger; }
    }
    /// <summary>배달/B 담당이 읽는 완성 종이봉투. Id는 봉투 고유값이며 Contents는 읽기 전용이다. 주문 정답 여부는 여기서 판정하지 않는다.</summary>
    public sealed class PackedBag
    {
        public string Id { get; } = Guid.NewGuid().ToString("N");
        public IReadOnlyList<PackedFood> Contents { get; }
        internal PackedBag(List<PackedFood> contents) { Contents = contents.AsReadOnly(); }
    }
    /// <summary>포장 대기 음식과 완성 봉투의 단일 상태. 씬/화면/키 입력에 의존하지 않는다.</summary>
    public sealed class PackingState
    {
        private bool transferring;
        private readonly KitchenInventoryState loose = new KitchenInventoryState(int.MaxValue);
        private readonly List<PackedBag> bags = new List<PackedBag>();
        private readonly Dictionary<string, PackedBag> transferred = new Dictionary<string, PackedBag>();
        private readonly ReadOnlyCollection<PackedBag> readOnlyBags;
        /// <summary>프론트가 화면을 열 때 읽는 대기 음식 수와 가방의 봉투 최대 개수(개). 공간은 생성 시 지정한다.</summary>
        public int Count => loose.Count;
        public int BagCapacity { get; }
        public IReadOnlyList<PackedBag> Bags => readOnlyBags;
        public PackingState(int bagCapacity = 5)
        {
            if (bagCapacity < 1) throw new ArgumentOutOfRangeException(nameof(bagCapacity));
            BagCapacity = bagCapacity; readOnlyBags = bags.AsReadOnly();
        }
        /// <summary>포장대가 원본 보관함을 넘겨 완성 음식만 일괄 이동. 실패는 0, 성공은 개수. 패티와 버거 기록은 보존한다.</summary>
        public int Deposit(KitchenInventoryState source) => source == null || transferring ? 0 : source.MoveFinishedFoodsTo(loose);
        /// <summary>자동 튀김 수신 담당이 완성품 한 개를 입고한다. 인계 중/공간 부족은 false, 성공 때만 true다.</summary>
        public bool TryAddAutomaticFries() => !transferring && loose.TryAdd(FoodItem.FrenchFries);
        /// <summary>표시 담당이 0 기반 대기 슬롯을 조회. 범위 밖이면 None/null이다.</summary>
        public FoodItem GetItem(int index) => loose.GetItem(index);
        public BurgerRecipe GetBurger(int index) => loose.GetBurger(index);
        /// <summary>배달 출발 담당이 수신 함수를 넘긴다. true로 수락된 봉투만 제거하며 거부된 봉투는 유지한다.
        /// 반환값은 인계한 봉투 수(개). 콜백은 원자적으로 처리하고 수락 후 예외를 던지지 않아야 한다. 재진입은 0이다.</summary>
        public int TransferAccepted(Func<PackedBag,bool> accept)
        {
            if(accept==null || transferring)return 0;
            int moved=0;transferring=true;
            try {
                for(int i=0;i<bags.Count;) {
                    var bag = bags[i];
                    if(!accept(bag))break;
                    transferred.Add(bag.Id, bag);
                    bags.RemoveAt(i);moved++;
                }
            } finally {transferring=false;}
            return moved;
        }
        /// <summary>포장대가 봉투 ID와, 이미 인계한 봉투를 회수하는 함수를 전달한다. 회수 거절·없는 ID는 false다.
        /// 성공 때만 레시피와 음료 종류를 원래대로 포장 대기에 복원한다.</summary>
        public bool TryUnpack(string id, Func<string, bool> recall)
        {
            if (transferring || string.IsNullOrEmpty(id)) return false;
            int index = bags.FindIndex(bag => bag.Id == id);
            PackedBag source = index >= 0 ? bags[index] :
                transferred.TryGetValue(id, out var carried) ? carried : null;
            if (source == null || source.Contents.Count > loose.Capacity - loose.Count) return false;
            transferring = true;
            try
            {
                if (index >= 0) bags.RemoveAt(index);
                else
                {
                    if (recall == null || !recall(id)) return false;
                    transferred.Remove(id);
                }
                loose.RestorePackedFoods(source.Contents);
                return true;
            }
            finally { transferring = false; }
        }
        /// <summary>포장 버튼 담당이 선택된 대기 슬롯 번호(0 기반)를 전달한다. 중복/잘못된 번호/빈 선택/가방 만원이면
        /// 상태를 바꾸지 않고 false와 bag=null. 성공하면 선택 음식만 한 봉투로 묶는다. 화면은 재차 차감하지 않는다.</summary>
        public bool TryPack(IEnumerable<int> selectedIndices, out PackedBag bag)
        {
            bag = null;
            if (transferring || selectedIndices == null || bags.Count >= BagCapacity) return false;
            var indices = new List<int>(); var unique = new HashSet<int>(); var contents = new List<PackedFood>();
            foreach (int index in selectedIndices)
            {
                if (index < 0 || index >= loose.Count || !unique.Add(index)) return false;
                indices.Add(index); contents.Add(new PackedFood(loose.GetItem(index), loose.GetBurger(index)));
            }
            if (indices.Count == 0) return false;
            bag = new PackedBag(contents);
            indices.Sort();
            for (int i = indices.Count - 1; i >= 0; i--) loose.TryDiscardAt(indices[i]);
            bags.Add(bag); return true;
        }
    }
}
