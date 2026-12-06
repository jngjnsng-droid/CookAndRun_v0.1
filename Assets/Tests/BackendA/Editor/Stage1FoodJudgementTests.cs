using System.Linq;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;

public sealed class Stage1FoodJudgementTests
{
    [Test] public void StandardOrderAcceptsEveryKitchenIngredientOnceAndRejectsTheOldPartialBurger()
    {
        var source=AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>("Assets/Codes/BackendB/TutorialPractice.asset");
        var sourceBefore=DeliveryJudge.Describe(source.order.expected);
        var art=UnityEngine.Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
        foreach(var ingredient in TutorialBurgerConvention.BasicIngredients())Assert.IsNotNull(art.Food(ingredient.id),ingredient.id+" 주문 아이콘");
        var batch=new Stage1Batch(19,"standard-full");Assert.IsTrue(batch.Next(source.order.expected,8000));
        var order=batch.Delivery.ReadOrder(batch.OrderIds[0]);
        var recipe=new BurgerRecipe(new[]{BurgerIngredient.BottomBun,BurgerIngredient.Patty,BurgerIngredient.Cheese,
            BurgerIngredient.Lettuce,BurgerIngredient.Tomato,BurgerIngredient.Onion,BurgerIngredient.Olives,
            BurgerIngredient.Ketchup,BurgerIngredient.Mustard,BurgerIngredient.Mayonnaise,BurgerIngredient.TopBun});
        var inventory=new KitchenInventoryState(8);Assert.IsTrue(inventory.TryAddBurger(recipe,_=>true));
        inventory.TryAdd(FoodItem.ColaCan);inventory.TryAdd(FoodItem.FrenchFries);
        var packing=new PackingState();packing.Deposit(inventory);Assert.IsTrue(packing.TryPack(new[]{0,1,2},out var packed));
        var bag=PackedBagAdapter.Convert(packed);
        Assert.IsEmpty(DeliveryJudge.Compare(order,bag.contents,order.required));
        Assert.AreEqual(0,Stage1Batch.Penalty(order,bag,order.required,int.Parse(order.destinationId)));
        Assert.IsNotEmpty(DeliveryJudge.Compare(order,source.order.expected,order.required),"기존 일부 재료 버거는 새 기본 주문과 다르다.");
        Assert.AreEqual(sourceBefore,DeliveryJudge.Describe(source.order.expected),"튜토리얼 원본 레시피는 보존한다.");
    }
    [Test] public void ActualPackedRecipesSatisfyAllGeneratedOrdersWithoutDiscount()
    {
        var source=AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>("Assets/Codes/BackendB/TutorialPractice.asset");
        for(int seed=0;seed<40;seed++) {
            var batch=new Stage1Batch(seed,"food-audit");Assert.IsTrue(batch.Next(source.order.expected,8000));
            var session=new GameSession(0,true,new[]{new ChapterRules(1,180,20000)});session.StartChapter();
            foreach(string id in batch.OrderIds) {
                var order=batch.Delivery.ReadOrder(id);
                // 테스트에서만 주문을 따라 실제 조리 재료를 준비하고 생산 포장/변환 경로를 통과시킨다.
                var kitchen=new KitchenInventoryState(8);
                var plan=TutorialBurgerPlan.FromOrder(order.expected.burgers.Single());Assert.IsNotNull(plan);
                Assert.IsTrue(kitchen.TryAddBurger(new BurgerRecipe(plan.Layers),_=>true));
                Assert.IsTrue(kitchen.TryAdd(FoodItem.ColaCan));Assert.IsTrue(kitchen.TryAdd(FoodItem.FrenchFries));
                var packing=new PackingState();Assert.AreEqual(3,packing.Deposit(kitchen));
                Assert.IsTrue(packing.TryPack(new[]{0,1,2},out var packed));var bag=PackedBagAdapter.Convert(packed);
                int room=int.Parse(order.destinationId);
                Assert.IsEmpty(DeliveryJudge.Compare(order,bag.contents,order.required),"seed="+seed+", order="+id);
                Assert.AreEqual(0,Stage1Batch.Penalty(order,bag,order.required,room));
                Assert.IsTrue(batch.Delivery.AddBag(bag));
                Assert.IsTrue(batch.Delivery.TryDeliverAccepted(id,bag.id,order.required,batch.Delivery.Revision,true,
                    r=>session.TrySettleOrder(new OrderOutcome(session.RunId,1,id,8000)),null,out var result,out _));
                Assert.IsTrue(result.Success);Assert.AreEqual(0,session.SettledOrders.Last().AppliedPenaltyPercent);
                Assert.AreEqual(8000,session.SettledOrders.Last().NetReward);
            }
            Assert.AreEqual(24000,session.ChapterRevenue);Assert.AreEqual(3,session.CompletedOrders);
        }
    }
    [Test] public void WrongRecipeDrinkOrAddressIsDistinguishedFromDeliveryActionMistakes()
    {
        var source=AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>("Assets/Codes/BackendB/TutorialPractice.asset");
        var batch=new Stage1Batch(5,"errors");batch.Next(source.order.expected,8000);
        var order=batch.Delivery.ReadOrder(batch.OrderIds[0]);
        order.required=DeliveryAction.Bell|DeliveryAction.Hand;order.forbidden=DeliveryAction.None;
        var bag=new Bag {id="check",contents=batch.Delivery.ReadOrder(order.orderId).expected};int room=int.Parse(order.destinationId);
        Assert.AreEqual(30,Stage1Batch.Penalty(order,bag,DeliveryAction.Hand,room));
        Assert.AreEqual(50,Stage1Batch.Penalty(order,bag,DeliveryAction.Bell|DeliveryAction.Door,room));
        Assert.AreEqual(100,Stage1Batch.Penalty(order,bag,order.required,room==101?102:101));
        bag.contents.burgers[0].ingredients.Add(new Amount("onion","양파"));
        Assert.AreEqual(100,Stage1Batch.Penalty(order,bag,order.required,room));
        Assert.IsTrue(DeliveryJudge.Compare(order,bag.contents,order.required).Any(s=>s.Contains("양파")));
        bag.contents=batch.Delivery.ReadOrder(order.orderId).expected;
        bag.contents.foods.Single(a=>a.id=="cola").id="zero-cola";
        Assert.AreEqual(100,Stage1Batch.Penalty(order,bag,order.required,room));
    }
}
