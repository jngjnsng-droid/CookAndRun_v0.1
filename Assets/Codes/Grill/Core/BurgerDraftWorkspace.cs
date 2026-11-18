using System.Collections.Generic;
using System.Linq;

namespace CookAndRun.Cooking
{
    /// <summary>한 스테이지의 미완성 조립 3칸. 화면/씬이 사라져도 유지하며 새 시도에서만 Reset한다.</summary>
    public static class BurgerDraftWorkspace
    {
        public const int SlotCount = 3;
        static readonly List<BurgerIngredient>[] slots = { new List<BurgerIngredient>(), new List<BurgerIngredient>(), new List<BurgerIngredient>() };
        static readonly int[] sabotageAfter = new int[SlotCount];
        static readonly BurgerIngredient[] sabotageIngredient = new BurgerIngredient[SlotCount];

        /// <summary>조립 담당: 0~2 슬롯이 이번 버거의 발동 조건을 아직 정하지 않았는지 읽는다.</summary>
        public static bool NeedsSabotagePlan(int slot) => sabotageAfter[slot] == 0;

        /// <summary>조립 담당: 처음 시작한 0~2 슬롯에 재료 수 기준과 방해 재료를 한 번 기록한다.</summary>
        public static void PlanSabotage(int slot, int after, BurgerIngredient ingredient)
        {
            if (sabotageAfter[slot] != 0) return;
            sabotageAfter[slot] = after;
            sabotageIngredient[slot] = ingredient;
        }

        /// <summary>조립 담당: 슬롯의 아직 끼어들지 않은 재료를 반환한다. 완료 직전 force=true로 한 번을 보장한다.</summary>
        public static bool TryGetSabotage(int slot, int normalCount, bool force, out BurgerIngredient ingredient)
        {
            ingredient = sabotageIngredient[slot];
            return normalCount > 0 && sabotageAfter[slot] > 0 &&
                (force || normalCount >= sabotageAfter[slot]) && !slots[slot].Any(BurgerRecipe.IsSabotage);
        }

        public static int Selected { get; private set; }
        /// <summary>화면 표시/복원용 0~2 슬롯의 재료 순서를 읽는다. 반환 목록을 직접 변경하지 않는다.</summary>
        public static IReadOnlyList<BurgerIngredient> Read(int index) => slots[index].AsReadOnly();
        /// <summary>0~2 슬롯을 제외한 다른 미완성 버거의 예약 패티 수. 소비 가능한 재고 계산에만 사용한다.</summary>
        public static int OtherPatties(int index) => slots.Where((s,i)=>i!=index).Sum(s=>s.Count(x=>x==BurgerIngredient.Patty));
        /// <summary>조립 화면이 선택할 0~2 슬롯. 잘못된 번호는 false로 무변경.</summary>
        public static bool Select(int index) { if(index<0 || index>=SlotCount)return false;Selected=index;return true; }
        /// <summary>조립 변경 후 현재 순서의 복사본을 저장한다. 실제 재고를 소비하지 않는다.</summary>
        public static void Save(int index,IEnumerable<BurgerIngredient> ingredients) { var copy=ingredients.ToArray();slots[index].Clear();slots[index].AddRange(copy); }
        /// <summary>완성품 저장 성공 후 해당 0~2 슬롯의 초안만 지운다. 실제 재고/완성품은 변경하지 않는다.</summary>
        public static void Clear(int index)
        {
            slots[index].Clear();
            sabotageAfter[index] = 0;
            sabotageIngredient[index] = default;
        }
        /// <summary>새 게임/스테이지/재도전에서 호출. 일반 화면 닫기나 배달 왕복에서는 호출하지 않는다.</summary>
        public static void Reset() { for (int i = 0; i < SlotCount; i++) Clear(i); Selected = 0; }
    }
}
