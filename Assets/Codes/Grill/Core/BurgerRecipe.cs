using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CookAndRun.Cooking
{
    /// <summary>조립 재료 종류. 0~9는 조립 화면의 왼쪽부터 재료 번호이며 밑번은 별도로 보관한다.</summary>
    public enum BurgerIngredient
    {
        Patty, Lettuce, Tomato, Cheese, Onion, Olives, Ketchup, Mustard, Mayonnaise, TopBun, BottomBun,
        SpiralJelly, StarCrisp, ToyCar, Kimchi, GummyBear, MiniDonut, Doenjang, Tofu, Seaweed
    }

    /// <summary>완성 버거 하나의 변경 불가능한 재료 기록. Unity 오브젝트나 씬을 참조하지 않는다.</summary>
    public sealed class BurgerRecipe
    {
        private readonly ReadOnlyCollection<BurgerIngredient> layers;
        /// <summary>인벤토리 담당이 중복 등록 방지에 사용하는 버거 고유 ID. 한 번 만든 기록에서는 바뀌지 않는다.</summary>
        public string Id { get; }
        /// <summary>상세 표시 담당이 읽는 아래에서 위 순서의 재료 목록. 중복 재료도 각 위치에 별도로 남으며 수정할 수 없다.</summary>
        public IReadOnlyList<BurgerIngredient> Layers => layers;
        /// <summary>완성 처리 담당이 읽는 실제 사용 패티 수(개). 이 수량만 기존 트레이에서 차감한다.</summary>
        public int PattyCount { get; }

        /// <summary>조립 담당이 확정할 재료 순서로 생성한다. 입력 목록은 복사하며 null/빈 목록/미지원 종류면 예외를 발생시켜 잘못된 저장을 막는다.</summary>
        public BurgerRecipe(IEnumerable<BurgerIngredient> ingredientOrder)
        {
            if (ingredientOrder == null) throw new ArgumentNullException(nameof(ingredientOrder));
            var copy = new List<BurgerIngredient>();
            foreach (var ingredient in ingredientOrder)
            {
                if (ingredient < BurgerIngredient.Patty || ingredient > BurgerIngredient.Seaweed)
                    throw new ArgumentOutOfRangeException(nameof(ingredientOrder));
                copy.Add(ingredient);
            }
            if (copy.Count == 0) throw new ArgumentException("버거 재료가 없습니다.", nameof(ingredientOrder));
            layers = copy.AsReadOnly();
            Id = Guid.NewGuid().ToString("N");
            PattyCount = CountOf(BurgerIngredient.Patty);
        }

        /// <summary>상세 표시 담당이 특정 재료의 합계(개)를 읽는다. 해당 재료가 없으면 0이다.</summary>
        public int CountOf(BurgerIngredient ingredient)
        {
            int count = 0;
            foreach (var layer in layers) if (layer == ingredient) count++;
            return count;
        }

        /// <summary>조립·배달 담당: 실제 레시피에 들어간 방해 재료를 구분한다.</summary>
        public static bool IsSabotage(BurgerIngredient ingredient) =>
            ingredient >= BurgerIngredient.SpiralJelly && ingredient <= BurgerIngredient.Seaweed;

        /// <summary>상세 표시 담당이 재료의 한국어 이름을 읽는다. 미지원 종류는 알 수 없는 재료로 표시한다.</summary>
        public static string GetIngredientName(BurgerIngredient ingredient)
        {
            switch (ingredient)
            {
                case BurgerIngredient.Patty: return "패티";
                case BurgerIngredient.Lettuce: return "양상추";
                case BurgerIngredient.Tomato: return "토마토";
                case BurgerIngredient.Cheese: return "치즈";
                case BurgerIngredient.Onion: return "양파";
                case BurgerIngredient.Olives: return "올리브";
                case BurgerIngredient.Ketchup: return "케첩";
                case BurgerIngredient.Mustard: return "머스터드";
                case BurgerIngredient.Mayonnaise: return "마요네즈";
                case BurgerIngredient.TopBun: return "윗번";
                case BurgerIngredient.BottomBun: return "밑번";
                case BurgerIngredient.SpiralJelly: return "소용돌이 젤리";
                case BurgerIngredient.StarCrisp: return "별 모양 크리스프";
                case BurgerIngredient.ToyCar: return "장난감 자동차";
                case BurgerIngredient.Kimchi: return "김치";
                case BurgerIngredient.GummyBear: return "곰 모양 젤리";
                case BurgerIngredient.MiniDonut: return "미니 도넛";
                case BurgerIngredient.Doenjang: return "된장";
                case BurgerIngredient.Tofu: return "두부";
                case BurgerIngredient.Seaweed: return "김";
                default: return "알 수 없는 재료";
            }
        }
    }
}
