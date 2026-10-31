using System.Collections.Generic;
using System.Linq;
using CookAndRun.Delivery;
using NUnit.Framework;

public sealed class DeliveryTests
{
    static Meal Meal(bool onion = false)
    {
        var ingredients = new List<Amount> { new Amount("bun", "빵", 2), new Amount("patty", "패티") };
        if (onion) ingredients.Add(new Amount("onion", "양파"));
        return new Meal { foods = new List<Amount> { new Amount("burger", "햄버거"), new Amount("cola", "콜라") },
            burgers = new List<Burger> { new Burger { ingredients = ingredients } } };
    }
    static DeliveryOrder Order() => new DeliveryOrder { orderId = "o", customerId = "c", destinationId = "d", expected = Meal(), required = DeliveryAction.Door, forbidden = DeliveryAction.Bell };
    static DeliverySession Session(bool wrong = false)
    {
        var s = new DeliverySession(); Assert.IsTrue(s.AddOrder(Order()));
        Assert.IsTrue(s.AddBag(new Bag { id = "a", contents = Meal(wrong) }));
        Assert.IsTrue(s.AddBag(new Bag { id = "b", contents = Meal() })); return s;
    }
    [Test] public void CorrectDeliveryConsumesOnlySelectedBagAndStoresResult()
    {
        var s = Session(); Assert.IsTrue(s.TryDeliver("o", "a", DeliveryAction.Door, s.Revision, true, out var result, out _));
        Assert.IsTrue(result.Success); Assert.AreEqual(1, s.BagCount); Assert.IsNull(s.ReadBag("a")); Assert.NotNull(s.ReadBag("b")); Assert.AreSame(result, s.GetResult("o"));
    }
    [Test] public void WrongFoodAndActionsCompleteOnceWithAllReasons()
    {
        var s = Session(true); int revision = s.Revision;
        Assert.IsTrue(s.TryDeliver("o", "a", DeliveryAction.Hand | DeliveryAction.Bell, revision, true, out var r, out _));
        Assert.IsFalse(r.Success); Assert.AreEqual(3, r.Reasons.Count); Assert.IsTrue(s.IsCompleted("o")); Assert.AreEqual(1, s.BagCount);
        Assert.IsFalse(s.TryDeliver("o", "b", DeliveryAction.Door, s.Revision, true, out _, out _)); Assert.AreEqual(1, s.BagCount);
    }
    [Test] public void RejectedDistanceAndStaleRevisionPreserveBag()
    {
        var s = Session(); int revision = s.Revision;
        Assert.IsFalse(s.TryDeliver("o", "a", DeliveryAction.Door, revision, false, out _, out _));
        Assert.IsTrue(s.AddBag(new Bag { id = "c", contents = Meal() }));
        Assert.IsFalse(s.TryDeliver("o", "a", DeliveryAction.Door, revision, true, out _, out _));
        Assert.NotNull(s.ReadBag("a")); Assert.IsFalse(s.IsCompleted("o"));
    }
    [Test] public void RemovedBagAndInvalidOrderRejectWithoutConsumingOtherBag()
    {
        var s = Session(); s.RemoveBag("a");
        Assert.IsFalse(s.TryDeliver("o", "a", DeliveryAction.Door, s.Revision, true, out _, out _));
        Assert.IsFalse(s.TryDeliver("missing", "b", DeliveryAction.Door, s.Revision, true, out _, out _)); Assert.AreEqual(1, s.BagCount);
    }
    [TestCase(DeliveryAction.None)]
    [TestCase(DeliveryAction.Door | DeliveryAction.Hand)]
    [TestCase((DeliveryAction)32)]
    public void InvalidPlanRejected(DeliveryAction plan)
    {
        var s = Session(); Assert.IsFalse(s.TryDeliver("o", "a", plan, s.Revision, true, out _, out _)); Assert.AreEqual(2, s.BagCount);
    }
    [Test] public void MissingExtraAndUnknownFoodReasonsAreAccurate()
    {
        var meal = Meal(); meal.foods.RemoveAll(a => a.id == "cola"); meal.foods.Add(new Amount("fries", "감자튀김", 2));
        var reasons = DeliveryJudge.Compare(Order(), meal, DeliveryAction.Door);
        Assert.AreEqual(2, reasons.Count); Assert.IsTrue(reasons.Any(r => r.Contains("콜라: 1개 부족"))); Assert.IsTrue(reasons.Any(r => r.Contains("감자튀김: 2개 추가")));
    }
    [Test] public void MissingAndExtraIngredientsAreSeparated()
    {
        var meal = Meal(true); meal.burgers[0].ingredients.RemoveAll(a => a.id == "patty");
        var reasons = DeliveryJudge.Compare(Order(), meal, DeliveryAction.Door);
        Assert.AreEqual(2, reasons.Count); Assert.IsTrue(reasons.Any(r => r.Contains("패티: 1개 부족"))); Assert.IsTrue(reasons.Any(r => r.Contains("양파: 1개 추가")));
    }
    [Test] public void MultipleBurgersAndDuplicateQuantitiesIgnoreArrayOrder()
    {
        var o = Order(); o.expected.foods[0].count = 2; o.expected.burgers.Add(Meal(true).burgers[0]);
        var meal = Meal(true); meal.foods[0].count = 2; meal.burgers.Add(Meal().burgers[0]);
        meal.foods.Reverse(); foreach (var b in meal.burgers) b.ingredients.Reverse();
        Assert.IsEmpty(DeliveryJudge.Compare(o, meal, DeliveryAction.Door));
        meal.burgers[1].ingredients.Add(new Amount("bun", "빵"));
        Assert.IsTrue(DeliveryJudge.Compare(o, meal, DeliveryAction.Door).Any(r => r.Contains("빵: 1개 추가")));
    }
    [Test] public void CopiesPreventMutationAndDuplicateIdsReject()
    {
        var s = Session(); var copy = s.ReadBag("a"); copy.contents.foods.Clear();
        Assert.AreEqual(2, s.ReadBag("a").contents.foods.Count);
        Assert.IsFalse(s.AddBag(new Bag { id = "a", contents = Meal() })); Assert.IsFalse(s.AddOrder(Order()));
    }
    [Test] public void InvalidDataAndContradictoryRequirementsReject()
    {
        var s = new DeliverySession(); var order = Order(); order.required |= DeliveryAction.Bell; Assert.IsFalse(s.AddOrder(order));
        var meal = Meal(); meal.foods[0].count = 2; Assert.IsFalse(s.AddBag(new Bag { id = "a", contents = meal }));
        meal = Meal(); meal.foods[1].count = -1; Assert.IsFalse(s.AddBag(new Bag { id = "b", contents = meal }));
    }
    [Test] public void SelectionAndCancellationDoNotMutateSession()
    {
        var s = Session(); int revision = s.Revision; s.ReadOrder("o"); s.ReadBag("a");
        Assert.AreEqual(revision, s.Revision); Assert.AreEqual(2, s.BagCount); Assert.IsFalse(s.IsCompleted("o"));
    }
}
