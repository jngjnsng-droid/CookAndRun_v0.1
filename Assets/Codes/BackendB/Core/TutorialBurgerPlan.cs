using System.Collections.Generic;
using CookAndRun.Cooking;
namespace CookAndRun.Delivery
{
    /// <summary>튜토리얼 실제 주문의 재료 수량을 조립 안내 순서로 읽는다. 주문/음식/보상은 변경하지 않는다.</summary>
    public sealed class TutorialBurgerPlan
    {
        readonly List<BurgerIngredient> layers;
        readonly IReadOnlyList<BurgerIngredient> readOnlyLayers;
        static readonly BurgerIngredient[] Order={BurgerIngredient.Patty,BurgerIngredient.Lettuce,BurgerIngredient.Tomato,BurgerIngredient.Cheese,BurgerIngredient.Onion,BurgerIngredient.Olives,BurgerIngredient.Ketchup,BurgerIngredient.Mustard,BurgerIngredient.Mayonnaise};
        TutorialBurgerPlan(List<BurgerIngredient> values)
        {
            layers = values;
            readOnlyLayers = layers.AsReadOnly();
            OnionPracticeLayer = layers.Contains(BurgerIngredient.Onion) ? -1 :
                layers.FindIndex(item => item == BurgerIngredient.TopBun ||
                    (item >= BurgerIngredient.Olives && item <= BurgerIngredient.Mayonnaise));
        }
        /// <summary>조립 담당이 양파 빼기 연습을 시작할 때 읽는 완성 레시피의 층 번호(0부터). 양파가 필요한 주문은 -1이다.</summary>
        public int OnionPracticeLayer { get; }
        /// <summary>프론트 표시용 아래→위 재료 순서. 실제 주문 수량을 반영하며 목록을 직접 수정하지 않는다.</summary>
        public IReadOnlyList<BurgerIngredient> Layers=>readOnlyLayers;
        /// <summary>표시 담당용 한국어 목적어 이름. 재료 이름에 맞는 을/를을 붙여 반환한다.</summary>
        public static string IngredientObjectName(BurgerIngredient ingredient)
        {
            string name=BurgerRecipe.GetIngredientName(ingredient);char last=name[name.Length-1];
            return name+(last>=0xAC00&&last<=0xD7A3&&(last-0xAC00)%28!=0?"을":"를");
        }
        /// <summary>프론트 조립 시작 때 실제 주문 버거로 생성. 미지원 ID/잘못된 수량/번 부족이면 null로 일반 조립을 유지한다.</summary>
        public static TutorialBurgerPlan FromOrder(Burger burger)
        {
            if(burger?.ingredients==null)return null;
            var counts=new Dictionary<string,int>();
            foreach(var amount in burger.ingredients)
            {
                if(amount==null || amount.count<1 || string.IsNullOrEmpty(amount.id) || counts.ContainsKey(amount.id))return null;
                bool known=amount.id=="bun";
                foreach(var kind in Order)known|=amount.id==kind.ToString().ToLowerInvariant();
                if(!known)return null;counts.Add(amount.id,amount.count);
            }
            if(!counts.TryGetValue("bun",out int buns)||buns<2)return null;
            var result=new List<BurgerIngredient>{BurgerIngredient.BottomBun};
            foreach(var kind in Order)if(counts.TryGetValue(kind.ToString().ToLowerInvariant(),out int quantity))for(int i=0;i<quantity;i++)result.Add(kind);
            for(int i=1;i<buns;i++)result.Add(BurgerIngredient.TopBun);
            return new TutorialBurgerPlan(result);
        }
        /// <summary>프론트/B 읽기: 올린 순서가 주문 안내의 올바른 앞부분인지 확인한다. null/초과/틀린 재료는 false.</summary>
        public bool MatchesPrefix(IReadOnlyList<BurgerIngredient> actual)
        {
            if(actual==null||actual.Count>layers.Count)return false;
            for(int i=0;i<actual.Count;i++)if(actual[i]!=layers[i])return false;
            return true;
        }
        /// <summary>완성 버튼 표시용. 올바른 앞부분과 전체 수량을 모두 충족했을 때만 true다.</summary>
        public bool IsComplete(IReadOnlyList<BurgerIngredient> actual)=>MatchesPrefix(actual)&&actual.Count==layers.Count;
    }
}
