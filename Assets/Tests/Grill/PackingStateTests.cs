using System;
using NUnit.Framework;
using CookAndRun.Cooking;

public sealed class PackingStateTests
{
    [TestCase(false)]
    [TestCase(true)]
    public void UnpackReturnsOriginalRecipeAndDrinkExactlyOnce(bool transferred)
    {
        var source = new KitchenInventoryState(8);
        var burger = Burger();
        Assert.IsTrue(source.TryAddBurger(burger, _ => true));
        Assert.IsTrue(source.TryAdd(FoodItem.ZeroColaBottle));
        var state = new PackingState();
        Assert.AreEqual(2, state.Deposit(source));
        Assert.IsTrue(state.TryPack(new[] { 0, 1 }, out var bag));
        if (transferred)
        {
            Assert.AreEqual(1, state.TransferAccepted(_ => true));
            Assert.IsFalse(state.TryUnpack(bag.Id, _ => false));
            Assert.AreEqual(0, state.Count);
        }
        Assert.IsTrue(state.TryUnpack(bag.Id, id => id == bag.Id));
        Assert.IsFalse(state.TryUnpack(bag.Id, _ => true));
        Assert.AreSame(burger, state.GetBurger(0));
        Assert.AreEqual(FoodItem.ZeroColaBottle, state.GetItem(1));
        Assert.AreEqual(2, state.Count);
        Assert.AreEqual(0, state.Bags.Count);
    }
    private static BurgerRecipe Burger() => new BurgerRecipe(new[] { BurgerIngredient.BottomBun, BurgerIngredient.Patty, BurgerIngredient.Cheese, BurgerIngredient.TopBun });
    [Test] public void DepositMovesFinishedFoodAndLeavesPatty()
    {
        var source = new KitchenInventoryState(8); var state = new PackingState();
        var burger = Burger(); source.TryAdd(FoodItem.CookedPatty); source.TryAdd(FoodItem.ZeroColaBottle);
        source.TryAddBurger(burger, amount => true); source.TryAdd(FoodItem.FrenchFries);
        Assert.AreEqual(3, state.Deposit(source)); Assert.AreEqual(1, source.Count); Assert.AreEqual(FoodItem.CookedPatty, source.GetItem(0));
        Assert.AreEqual(FoodItem.ZeroColaBottle, state.GetItem(0)); Assert.AreSame(burger, state.GetBurger(1)); Assert.AreEqual(0, state.Deposit(source));
    }
    [Test] public void SelectionMakesOneBagAndPreservesUnselectedOrderAndRecipe()
    {
        var source = new KitchenInventoryState(8); var state = new PackingState(); var burger = Burger();
        source.TryAdd(FoodItem.ColaCan); source.TryAddBurger(burger, amount => true); source.TryAdd(FoodItem.FrenchFries); source.TryAdd(FoodItem.ZeroColaCan);
        state.Deposit(source);
        Assert.IsTrue(state.TryPack(new[] { 1, 3 }, out var bag));
        Assert.AreEqual(2, state.Count); Assert.AreEqual(FoodItem.ColaCan, state.GetItem(0)); Assert.AreEqual(FoodItem.FrenchFries, state.GetItem(1));
        Assert.AreEqual(1, state.Bags.Count); Assert.AreEqual(2, bag.Contents.Count); Assert.AreSame(burger, bag.Contents[0].Burger);
        Assert.AreEqual(1, bag.Contents[0].Burger.PattyCount); Assert.AreEqual(FoodItem.ZeroColaCan, bag.Contents[1].Item);
    }
    [TestCase(-1)] [TestCase(1)] public void InvalidIndexDoesNotConsumeAnything(int index)
    {
        var source = new KitchenInventoryState(8); source.TryAdd(FoodItem.ColaCan); var state = new PackingState(); state.Deposit(source);
        Assert.IsFalse(state.TryPack(new[] { 0, index }, out var bag)); Assert.IsNull(bag); Assert.AreEqual(1, state.Count); Assert.AreEqual(0, state.Bags.Count);
    }
    [Test] public void EmptyDuplicateAndNullSelectionAreAtomicFailures()
    {
        var source = new KitchenInventoryState(8); source.TryAdd(FoodItem.ColaCan); var state = new PackingState(); state.Deposit(source);
        Assert.IsFalse(state.TryPack(Array.Empty<int>(), out _)); Assert.IsFalse(state.TryPack(null, out _)); Assert.IsFalse(state.TryPack(new[] { 0, 0 }, out _));
        Assert.AreEqual(1,state.Count); Assert.AreEqual(0,state.Bags.Count);
    }
    [Test] public void FullBagKeepsNewFoodAndExistingBag()
    {
        var source = new KitchenInventoryState(8); source.TryAdd(FoodItem.ColaCan); source.TryAdd(FoodItem.FrenchFries);
        var state = new PackingState(1); state.Deposit(source); Assert.IsTrue(state.TryPack(new[] {0},out var first));
        Assert.IsFalse(state.TryPack(new[] {0},out var rejected)); Assert.IsNull(rejected); Assert.AreEqual(1,state.Count); Assert.AreSame(first,state.Bags[0]);
    }
    [Test] public void TransferCapacityFailurePreservesBothInventories()
    {
        var source = new KitchenInventoryState(8); source.TryAdd(FoodItem.ColaCan); source.TryAdd(FoodItem.FrenchFries);
        var target = new KitchenInventoryState(1); Assert.AreEqual(0,source.MoveFinishedFoodsTo(target)); Assert.AreEqual(2,source.Count); Assert.AreEqual(0,target.Count);
    }
    [Test] public void RepeatedDepositAndPackNeverDuplicateFoodOrBagIds()
    {
        var source = new KitchenInventoryState(8); source.TryAdd(FoodItem.ColaCan); var state = new PackingState();
        Assert.AreEqual(1,state.Deposit(source)); Assert.AreEqual(0,state.Deposit(source)); Assert.IsTrue(state.TryPack(new[] {0},out var first));
        Assert.IsFalse(state.TryPack(new[] {0},out _)); source.TryAdd(FoodItem.FrenchFries); state.Deposit(source); Assert.IsTrue(state.TryPack(new[] {0},out var second));
        Assert.AreNotEqual(first.Id,second.Id); Assert.AreEqual(0,state.Count); Assert.AreEqual(2,state.Bags.Count);
    }
}
