using System;
using System.Collections.Generic;
using CookAndRun.Cooking;

namespace CookAndRun.Delivery
{
    /// <summary>포장의 원본 기록을 바꾸지 않고 기존 배달 판정 ID로 복사한다.</summary>
    public static class PackedBagAdapter
    {
        /// <summary>B가 배달 씬 준비 시 호출. 봉투 ID, 음식 개수, 버거별 재료 개수를 복사한다.
        /// null은 예외이며 원본은 변경하지 않는다. 번 두 종류는 기존 판정의 bun으로 합산한다.
        /// 아래→위 실제 층은 layers에 번 종류를 구분해 보존한다. 기존 수량 판정은 유지한다.
        /// 일반 캔 콜라는 기존 cola, 페트/제로는 별도 ID로 구분한다. 음료 크기 기획은 새로 결정하지 않는다.</summary>
        public static Bag Convert(PackedBag source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var result = new Bag { id = source.Id };
            foreach (var food in source.Contents)
            {
                string id, label;
                switch (food.Item)
                {
                    case FoodItem.Burger: id = "burger"; label = "햄버거"; break;
                    case FoodItem.FrenchFries: id = "fries"; label = "감자튀김"; break;
                    case FoodItem.ColaCan: id = "cola"; label = "콜라(캔)"; break;
                    case FoodItem.ColaBottle: id = "cola-bottle"; label = "콜라(페트)"; break;
                    case FoodItem.ZeroColaCan: id = "zero-cola"; label = "제로 콜라(캔)"; break;
                    case FoodItem.ZeroColaBottle: id = "zero-cola-bottle"; label = "제로 콜라(페트)"; break;
                    default: throw new ArgumentException("배달할 수 없는 음식입니다.", nameof(source));
                }
                Add(result.contents.foods, id, label);
                if (food.Item != FoodItem.Burger) continue;
                if (food.Burger == null) throw new ArgumentException("버거 기록이 없습니다.", nameof(source));
                var burger = new Burger();
                foreach (var ingredient in food.Burger.Layers)
                {
                    burger.layers.Add(ingredient==BurgerIngredient.TopBun?"top-bun":ingredient==BurgerIngredient.BottomBun?"bottom-bun":ingredient.ToString().ToLowerInvariant());
                    string key = ingredient == BurgerIngredient.TopBun || ingredient == BurgerIngredient.BottomBun
                        ? "bun" : ingredient.ToString().ToLowerInvariant();
                    Add(burger.ingredients, key, key == "bun" ? "빵" : BurgerRecipe.GetIngredientName(ingredient));
                }
                result.contents.burgers.Add(burger);
            }
            return result;
        }
        static void Add(List<Amount> amounts, string id, string label)
        {
            var existing = amounts.Find(a => a.id == id);
            if (existing == null) amounts.Add(new Amount(id, label));
            else existing.count++;
        }
    }
}
