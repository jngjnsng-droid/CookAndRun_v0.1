using NUnit.Framework;
using CookAndRun.Cooking;

public sealed class PattyTrayStateTests
{
    [Test]
    public void DepositAllMovesOnlyPattiesAndPreservesOtherFoodOrder()
    {
        var inventory = new KitchenInventoryState(8);
        inventory.TryAdd(FoodItem.ColaCan); inventory.TryAdd(FoodItem.CookedPatty);
        inventory.TryAdd(FoodItem.FrenchFries); inventory.TryAdd(FoodItem.CookedPatty);
        var tray = new PattyTrayState(3);
        Assert.That(tray.DepositAll(inventory), Is.EqualTo(2));
        Assert.That(tray.Count, Is.EqualTo(5));
        Assert.That(inventory.Count, Is.EqualTo(2));
        Assert.That(inventory.GetItem(0), Is.EqualTo(FoodItem.ColaCan));
        Assert.That(inventory.GetItem(1), Is.EqualTo(FoodItem.FrenchFries));
        Assert.That(tray.DepositAll(inventory), Is.Zero);
        Assert.That(tray.Count, Is.EqualTo(5));
    }
    [Test]
    public void AssemblyConsumptionAndRestorePreserveCount()
    {
        var tray = new PattyTrayState(5);
        Assert.That(tray.TryConsume(2), Is.True);
        var restored = new PattyTrayState(tray.Count);
        Assert.That(restored.Count, Is.EqualTo(3));
        Assert.That(restored.TryConsume(4), Is.False);
        Assert.That(restored.TryConsume(0), Is.False);
        Assert.That(restored.TryConsume(-1), Is.False);
        Assert.That(restored.Count, Is.EqualTo(3));
        Assert.That(restored.TryConsume(3), Is.True);
        Assert.That(restored.Count, Is.Zero);
    }
    [Test]
    public void InvalidRestoreAndOverflowCannotLoseInventory()
    {
        Assert.That(new PattyTrayState(-1).Count, Is.Zero);
        var tray = new PattyTrayState(int.MaxValue);
        var inventory = new KitchenInventoryState(8); inventory.TryAdd(FoodItem.CookedPatty);
        Assert.That(tray.DepositAll(inventory), Is.Zero);
        Assert.That(inventory.Count, Is.EqualTo(1));
        Assert.That(tray.Count, Is.EqualTo(int.MaxValue));
    }
}
