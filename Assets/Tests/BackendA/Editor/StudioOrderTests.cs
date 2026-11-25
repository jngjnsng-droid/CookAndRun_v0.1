using System.Linq;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor;

public sealed class StudioOrderTests
{
    static Meal Recipe() => AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>(
        "Assets/Codes/BackendB/TutorialPractice.asset").order.expected;

    [Test]
    public void DeliveredAndNewBagsKeepTheirPackingOrderAcrossKitchenTrips()
    {
        var session = new DeliverySession();
        var meal = Recipe();
        foreach (string id in new[] {"z", "a", "m"})
            Assert.IsTrue(session.AddBag(new Bag { id = id, contents = meal }));
        CollectionAssert.AreEqual(new[] {"z", "a", "m"}, session.PackedBagIds);
        Assert.IsTrue(session.RemoveBag("a"));
        Assert.IsTrue(session.AddBag(new Bag { id = "b", contents = meal }));
        CollectionAssert.AreEqual(new[] {"z", "m", "b"}, session.PackedBagIds);
        CollectionAssert.AreEqual(new[] {"b", "m", "z"}, session.BagIds);
    }

    [TestCase(DeliveryPayment.Cash,DeliveryPayment.Prepaid)]
    [TestCase(DeliveryPayment.Prepaid,DeliveryPayment.Cash)]
    public void ConfirmingWrongPaymentSettlesAsAnInaccurateHandoff(DeliveryPayment requested,DeliveryPayment chosen)
    {
        var session = new DeliverySession();
        var order = new DeliveryOrder
        {
            destinationId="101", customerId="guest", orderId="one", displayPrice=8000, expected=Recipe(),
            required=DeliveryAction.Hand, payment=requested, cashReceived=requested==DeliveryPayment.Cash?20000:0
        };
        Assert.IsTrue(session.AddOrder(order));
        Assert.IsTrue(session.AddBag(new Bag {id="bag", contents=order.expected}));
        Assert.IsTrue(session.TryDeliverAccepted(order.orderId,"bag",DeliveryAction.Hand,session.Revision,true,null,null,
            out var result,out _,null,chosen));
        Assert.IsTrue(result.FoodMatches);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(1,result.PaymentReasons.Count);
        Assert.Greater(result.PaymentPenaltyPercent,0);
        Assert.IsTrue(session.IsCompleted(order.orderId));
        Assert.AreEqual(0, session.BagCount);
    }

    [Test]
    public void FinalsUseThreeKnownRoomsAndVaryFoodWithoutLayerConstraints()
    {
        var recipe = Recipe();
        var defaultIngredients = TutorialBurgerConvention.BasicIngredients();
        int defaultTotal = defaultIngredients.Sum(item => item.count);
        bool sawPrepaid = false, sawCash = false;
        for (int seed = 0; seed < 40; seed++)
        {
            var batch = new Stage1Batch(seed, "attempt");
            Assert.IsTrue(batch.InitializeStudio(recipe, 8000));
            var orders = batch.OrderIds.Select(batch.Delivery.ReadOrder).ToArray();
            CollectionAssert.AreEqual(new[] {101,102,103}, batch.Rooms);
            CollectionAssert.AreEqual(new[] {"101","102","103"}, orders.Select(o => o.destinationId));
            CollectionAssert.AreEqual(new[] {true,false,false},orders.Select(o => o.awkwardKorean));
            Assert.IsTrue(orders.All(o => o.required == DeliveryAction.Hand && o.displayPrice == 8000));
            CollectionAssert.AreEquivalent(new[] {-1, 0, 1}, orders.Select(o => System.Math.Sign(
                o.expected.burgers.Single().ingredients.Sum(item => item.count) - defaultTotal)));
            CollectionAssert.AreEquivalent(new[] {"1", "2", "1,1"}, orders.Select(o => string.Join(",",
                o.expected.foods.Where(item => item.id.Contains("cola")).Select(item => item.count))));
            foreach (var order in orders)
            {
                Assert.IsEmpty(order.expected.burgers.Single().layers);
                Assert.AreEqual(1,order.expected.foods.Single(item=>item.id=="fries").count);
                if (order.payment == DeliveryPayment.Cash)
                {
                    sawCash = true;
                    Assert.That(order.cashReceived,Is.InRange(10000,50000));
                    Assert.AreEqual(0,order.cashReceived % 1000);
                    StringAssert.Contains("현금",order.requestText);
                }
                else { sawPrepaid = true; Assert.AreEqual(0,order.cashReceived); }
                Assert.IsTrue(batch.Delivery.AddBag(new Bag {id=order.orderId,contents=order.expected}));
                int? change = order.payment == DeliveryPayment.Cash ? (int?)(order.cashReceived - order.displayPrice) : null;
                Assert.IsTrue(batch.Delivery.TryDeliverAccepted(order.orderId,order.orderId,DeliveryAction.Hand,batch.Delivery.Revision,
                    true,null,null,out var result,out _,change));
                Assert.IsTrue(result.Success);
            }
            Assert.IsTrue(batch.AllCompleted);
            Assert.IsFalse(batch.InitializeStudio(recipe,8000));
        }
        Assert.IsTrue(sawPrepaid && sawCash);
    }
}
