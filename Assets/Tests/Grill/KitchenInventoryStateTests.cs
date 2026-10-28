using System;
using NUnit.Framework;
using CookAndRun.Cooking;

public sealed class KitchenInventoryStateTests
{
    [Test]
    public void PattiesAndAllFourDrinksShareEightCells()
    {
        var state = new KitchenInventoryState(8);
        Assert.That(state.TryAdd(FoodItem.CookedPatty), Is.True);
        foreach (var item in new[] { FoodItem.ColaCan, FoodItem.ColaBottle, FoodItem.ZeroColaCan, FoodItem.ZeroColaBottle })
            Assert.That(state.TryAdd(item), Is.True);
        for (int i = 0; i < 3; i++) state.TryAdd(FoodItem.CookedPatty);
        Assert.That(state.Count, Is.EqualTo(8));
        Assert.That(state.CountOf(FoodItem.CookedPatty), Is.EqualTo(4));
        Assert.That(state.TryAdd(FoodItem.ZeroColaCan), Is.False);
        Assert.That(state.CountOf(FoodItem.ZeroColaCan), Is.EqualTo(1));
    }
    [Test]
    public void DiscardMiddleDrinkKeepsOtherItemsAndTheirOrder()
    {
        var state = new KitchenInventoryState(8);
        state.TryAdd(FoodItem.ColaCan); state.TryAdd(FoodItem.CookedPatty); state.TryAdd(FoodItem.ZeroColaBottle);
        Assert.That(state.TryDiscardAt(1), Is.True);
        Assert.That(state.GetItem(0), Is.EqualTo(FoodItem.ColaCan));
        Assert.That(state.GetItem(1), Is.EqualTo(FoodItem.ZeroColaBottle));
        Assert.That(state.CountOf(FoodItem.CookedPatty), Is.Zero);
        Assert.That(state.GetItem(2), Is.EqualTo(FoodItem.None));
        Assert.That(state.TryDiscardAt(2), Is.False);
    }
    [Test]
    public void ManufacturingConsumesOnlyRequestedPattyQuantity()
    {
        var state = new KitchenInventoryState(8);
        state.TryAdd(FoodItem.CookedPatty); state.TryAdd(FoodItem.ColaBottle); state.TryAdd(FoodItem.CookedPatty);
        Assert.That(state.TryConsume(FoodItem.CookedPatty, 2), Is.True);
        Assert.That(state.Count, Is.EqualTo(1));
        Assert.That(state.GetItem(0), Is.EqualTo(FoodItem.ColaBottle));
    }
    [Test]
    public void PackingDoesNotSubstituteNormalZeroOrCanBottle()
    {
        var state = new KitchenInventoryState(8);
        state.TryAdd(FoodItem.ColaCan); state.TryAdd(FoodItem.ColaBottle); state.TryAdd(FoodItem.ZeroColaCan); state.TryAdd(FoodItem.ZeroColaBottle);
        Assert.That(state.TryConsume(FoodItem.ZeroColaCan, 1), Is.True);
        Assert.That(state.CountOf(FoodItem.ColaCan), Is.EqualTo(1));
        Assert.That(state.CountOf(FoodItem.ColaBottle), Is.EqualTo(1));
        Assert.That(state.CountOf(FoodItem.ZeroColaBottle), Is.EqualTo(1));
        Assert.That(state.TryConsume(FoodItem.ZeroColaCan, 1), Is.False);
    }
    [Test]
    public void InsufficientOrInvalidConsumptionNeverPartiallyRemovesFood()
    {
        var state = new KitchenInventoryState(8);
        state.TryAdd(FoodItem.CookedPatty); state.TryAdd(FoodItem.ColaCan);
        Assert.That(state.TryConsume(FoodItem.CookedPatty, 2), Is.False);
        Assert.That(state.TryConsume(FoodItem.CookedPatty, 0), Is.False);
        Assert.That(state.TryConsume(FoodItem.ColaCan, -1), Is.False);
        Assert.That(state.TryConsume(FoodItem.None, 1), Is.False);
        Assert.That(state.Count, Is.EqualTo(2));
        Assert.That(state.GetItem(0), Is.EqualTo(FoodItem.CookedPatty));
    }
    [Test]
    public void InvalidItemAndSlotRequestsDoNotChangeStorage()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new KitchenInventoryState(0));
        var state = new KitchenInventoryState(8);
        Assert.That(state.TryAdd(FoodItem.None), Is.False);
        Assert.That(state.TryAdd((FoodItem)99), Is.False);
        Assert.That(state.TryDiscardAt(-1), Is.False);
        Assert.That(state.GetItem(8), Is.EqualTo(FoodItem.None));
        Assert.That(state.Count, Is.Zero);
    }
    [Test]
    public void DrinkFilledInventoryKeepsGrilledPattyUntilSpaceIsFreed()
    {
        var state = new KitchenInventoryState(8);
        for (int i = 0; i < 8; i++) state.TryAdd(FoodItem.ColaCan);
        var grill = new GrillSlotState(); grill.TryInteract(null); grill.Tick(8,8,5);
        Assert.That(grill.TryInteract(() => state.TryAdd(FoodItem.CookedPatty)), Is.False);
        Assert.That(grill.State, Is.EqualTo(PattyState.Cooked));
        state.TryDiscardAt(3);
        Assert.That(grill.TryInteract(() => state.TryAdd(FoodItem.CookedPatty)), Is.True);
        Assert.That(state.CountOf(FoodItem.ColaCan), Is.EqualTo(7));
        Assert.That(state.CountOf(FoodItem.CookedPatty), Is.EqualTo(1));
        Assert.That(grill.State, Is.EqualTo(PattyState.Empty));
    }
}
