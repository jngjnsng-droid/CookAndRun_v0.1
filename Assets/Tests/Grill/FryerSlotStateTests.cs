using NUnit.Framework;
using CookAndRun.Cooking;

public sealed class FryerSlotStateTests
{
    [Test]
    public void FryingTakesTwelveSecondsWhenPattyTakesEight()
    {
        var fryer = new FryerSlotState(8, 5);
        Assert.That(fryer.CookSeconds, Is.EqualTo(12));
        Assert.That(fryer.FrameIndex, Is.Zero);
        fryer.TryInteract(null); fryer.Tick(8);
        Assert.That(fryer.State, Is.EqualTo(PattyState.Cooking));
        fryer.Tick(3.99);
        Assert.That(fryer.State, Is.EqualTo(PattyState.Cooking));
        fryer.Tick(.01);
        Assert.That(fryer.State, Is.EqualTo(PattyState.Cooked));
        Assert.That(fryer.FrameIndex, Is.EqualTo(7));
    }
    [Test]
    public void DifferentPattySettingsKeepOnePointFiveRatio()
    {
        var fryer = new FryerSlotState(4, 5);
        Assert.That(fryer.CookSeconds, Is.EqualTo(6));
        fryer.TryInteract(null); fryer.Tick(5.99);
        Assert.That(fryer.State, Is.EqualTo(PattyState.Cooking));
        fryer.Tick(.01);
        Assert.That(fryer.State, Is.EqualTo(PattyState.Cooked));
    }
    [Test]
    public void ProgressFramesChangeWithoutUsingCookedOrBurntFramesEarly()
    {
        var fryer = new FryerSlotState(8, 5);
        fryer.TryInteract(null);
        Assert.That(fryer.FrameIndex, Is.EqualTo(1));
        for (int i = 0; i < 5; i++)
        {
            fryer.Tick(2);
            Assert.That(fryer.FrameIndex, Is.EqualTo(i + 2));
        }
        fryer.Tick(2);
        Assert.That(fryer.FrameIndex, Is.EqualTo(7));
        fryer.Tick(5);
        Assert.That(fryer.FrameIndex, Is.EqualTo(8));
    }
    [Test]
    public void CollectionStoresOnePackableFriesItemAndRestoresEmptyBasket()
    {
        var inventory = new KitchenInventoryState(8);
        var fryer = new FryerSlotState(8, 5);
        fryer.TryInteract(null); fryer.Tick(12);
        Assert.That(fryer.TryInteract(() => inventory.TryAdd(FoodItem.FrenchFries)), Is.True);
        Assert.That(inventory.CountOf(FoodItem.FrenchFries), Is.EqualTo(1));
        Assert.That(fryer.FrameIndex, Is.Zero);
        Assert.That(fryer.State, Is.EqualTo(PattyState.Empty));
        Assert.That(inventory.TryConsume(FoodItem.FrenchFries, 1), Is.True);
    }
    [Test]
    public void CookingCannotBeCollectedOrStartedAgain()
    {
        var fryer = new FryerSlotState(8, 5);
        fryer.TryInteract(null); fryer.Tick(4);
        Assert.That(fryer.TryInteract(() => { Assert.Fail("조리 중 지급 금지"); return true; }), Is.False);
        Assert.That(fryer.ElapsedSeconds, Is.EqualTo(4));
    }
    [Test]
    public void FullMixedInventoryKeepsFriesUntilSpaceIsFreed()
    {
        var inventory = new KitchenInventoryState(8);
        for (int i = 0; i < 8; i++) inventory.TryAdd(i % 2 == 0 ? FoodItem.CookedPatty : FoodItem.ColaCan);
        var fryer = new FryerSlotState(8, 5);
        fryer.TryInteract(null); fryer.Tick(12);
        Assert.That(fryer.TryInteract(() => inventory.TryAdd(FoodItem.FrenchFries)), Is.False);
        Assert.That(fryer.FrameIndex, Is.EqualTo(7));
        inventory.TryDiscardAt(3);
        Assert.That(fryer.TryInteract(() => inventory.TryAdd(FoodItem.FrenchFries)), Is.True);
        Assert.That(inventory.Count, Is.EqualTo(8));
        Assert.That(inventory.CountOf(FoodItem.FrenchFries), Is.EqualTo(1));
    }
    [Test]
    public void BurntFriesDiscardWithoutInventoryAndReturnEmptyBasket()
    {
        var fryer = new FryerSlotState(8, 5);
        fryer.TryInteract(null); fryer.Tick(17);
        Assert.That(fryer.State, Is.EqualTo(PattyState.Burnt));
        Assert.That(fryer.TryInteract(() => { Assert.Fail("탄 감자 지급 금지"); return true; }), Is.True);
        Assert.That(fryer.FrameIndex, Is.Zero);
    }
    [Test]
    public void TwoBasketsCookIndependentlyAndPauseDoesNotAdvanceTime()
    {
        var left = new FryerSlotState(8, 5); var right = new FryerSlotState(8, 5);
        left.TryInteract(null); left.Tick(6); right.Tick(6);
        Assert.That(right.State, Is.EqualTo(PattyState.Empty));
        right.TryInteract(null);
        left.Tick(0); right.Tick(-1);
        Assert.That(left.ElapsedSeconds, Is.EqualTo(6));
        Assert.That(right.ElapsedSeconds, Is.Zero);
        left.Tick(6); right.Tick(6);
        Assert.That(left.State, Is.EqualTo(PattyState.Cooked));
        Assert.That(right.State, Is.EqualTo(PattyState.Cooking));
    }
}
