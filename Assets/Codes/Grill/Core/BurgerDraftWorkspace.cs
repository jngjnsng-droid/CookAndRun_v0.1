using System.Collections.Generic;
using System.Linq;

namespace CookAndRun.Cooking
{
    /// <summary>한 스테이지의 미완성 조립 3칸. 화면/씬이 사라져도 유지하며 새 시도에서만 Reset한다.</summary>
    public static class BurgerDraftWorkspace
    {
        public const int SlotCount = 3;
        /// <summary>튜토리얼 조립 담당이 실습용 양파를 실제로 되돌린 뒤 true로 설정한다. 새 시도를 Reset하면 false다.</summary>
        public static bool PracticedOnionUndo { get; set; }
        static readonly List<BurgerIngredient>[] slots = { new List<BurgerIngredient>(), new List<BurgerIngredient>(), new List<BurgerIngredient>() };
        struct SabotageProgress
        {
            public int firstPlacement, secondPlacement, placedCount, triggeredCount;
            public int NextPlacement => triggeredCount == 0 ? firstPlacement : triggeredCount == 1 ? secondPlacement : 0;
        }

        static readonly SabotageProgress[] sabotage = new SabotageProgress[SlotCount];

        /// <summary>조립 담당: 이번 회차의 다음 방해 재료. 실제로 추가될 때만 자동차, 김치, 두부, 김 순서로 순환한다.</summary>
        public static BurgerIngredient NextOddIngredient { get; private set; } = BurgerIngredient.ToyCar;

        /// <summary>조립 담당: 0~2 슬롯이 이번 버거의 발동 조건을 아직 정하지 않았는지 읽는다.</summary>
        public static bool NeedsSabotagePlan(int slot) => sabotage[slot].firstPlacement == 0;

        /// <summary>조립 완료 담당: 0~2 슬롯에 예정된 방해가 남아 있으면 true다.</summary>
        public static bool HasPendingSabotage(int slot) => sabotage[slot].NextPlacement > 0;

        /// <summary>조립 검증 담당: 0~2 슬롯에서 이번 버거에 실제 나타난 방해 수를 읽는다. 되돌리기로 감소하지 않는다.</summary>
        public static int SabotageCount(int slot) => sabotage[slot].triggeredCount;

        /// <summary>조립 담당: 첫 입력에서 0~2 슬롯의 방해가 나올 입력 순번(1부터)을 확정한다. secondPlacement가 0이면 한 번만 발동하며 기존 계획은 유지한다.</summary>
        public static void PlanSabotage(int slot, int firstPlacement, int secondPlacement = 0)
        {
            if (!NeedsSabotagePlan(slot) || firstPlacement < 1 || (secondPlacement != 0 && secondPlacement <= firstPlacement)) return;
            sabotage[slot].firstPlacement = firstPlacement;
            sabotage[slot].secondPlacement = secondPlacement;
        }

        /// <summary>조립 담당: 0~2 슬롯의 다음 재료 추가 입력을 대체할지 읽는다. 선택과 되돌리기는 입력 횟수에 포함하지 않는다.</summary>
        public static bool ShouldReplaceIngredient(int slot)
        {
            var progress = sabotage[slot];
            return progress.NextPlacement > 0 && progress.placedCount + 1 >= progress.NextPlacement;
        }

        /// <summary>조립 담당: 0~2 슬롯에 재료를 올린 직후 한 번 호출한다. 방해 재료는 종류와 관계없이 같은 한도를 사용한다.</summary>
        public static void RecordPlacement(int slot, BurgerIngredient ingredient)
        {
            ref var progress = ref sabotage[slot];
            if (progress.firstPlacement == 0) return;

            progress.placedCount++;
            if (!HasPendingSabotage(slot) || !BurgerRecipe.IsSabotage(ingredient)) return;

            progress.triggeredCount++;
            if (ingredient == NextOddIngredient)
                NextOddIngredient = ingredient switch
                {
                    BurgerIngredient.ToyCar => BurgerIngredient.Kimchi,
                    BurgerIngredient.Kimchi => BurgerIngredient.Tofu,
                    BurgerIngredient.Tofu => BurgerIngredient.Seaweed,
                    _ => BurgerIngredient.ToyCar
                };
        }

        public static int Selected { get; private set; }
        /// <summary>화면 표시/복원용 0~2 슬롯의 재료 순서를 읽는다. 반환 목록을 직접 변경하지 않는다.</summary>
        public static IReadOnlyList<BurgerIngredient> Read(int index) => slots[index].AsReadOnly();
        /// <summary>0~2 슬롯을 제외한 다른 미완성 버거의 예약 패티 수. 소비 가능한 재고 계산에만 사용한다.</summary>
        public static int OtherPatties(int index) => slots.Where((s,i)=>i!=index).Sum(s=>s.Count(x=>x==BurgerIngredient.Patty));
        /// <summary>조립 화면이 선택할 0~2 슬롯. 잘못된 번호는 false로 무변경.</summary>
        public static bool Select(int index) { if(index<0 || index>=SlotCount)return false;Selected=index;return true; }
        /// <summary>조립 변경 후 현재 순서의 복사본을 저장한다. 실제 재고를 소비하지 않는다.</summary>
        public static void Save(int index, IEnumerable<BurgerIngredient> ingredients)
        {
            var copy = ingredients.ToArray();
            slots[index].Clear();
            slots[index].AddRange(copy);
        }
        /// <summary>완성품 저장 성공 후 해당 0~2 슬롯의 초안만 지운다. 실제 재고/완성품은 변경하지 않는다.</summary>
        public static void Clear(int index)
        {
            slots[index].Clear();
            sabotage[index] = default;
        }
        /// <summary>새 게임/스테이지/재도전에서 호출. 일반 화면 닫기나 배달 왕복에서는 호출하지 않는다.</summary>
        public static void Reset()
        {
            PracticedOnionUndo = false;
            for (int i = 0; i < SlotCount; i++) Clear(i);
            Selected = 0;
            NextOddIngredient = BurgerIngredient.ToyCar;
        }
    }
}
