using NUnit.Framework;
using CookAndRun.Cooking;

public sealed class BurgerCompletionStateTests
{
    [Test]
    public void EmptyAssemblyDoesNotConsumePatty()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(3);
        Assert.That(completion.CanComplete(0, tray.Count), Is.False);
        Assert.That(completion.TryComplete(0, tray.Count, () => tray.TryConsume(1)), Is.False);
        Assert.That(tray.Count, Is.EqualTo(3));
        Assert.That(completion.IsCompleted, Is.False);
    }

    [Test]
    public void EmptyTrayDoesNotInvokeConsumer()
    {
        var completion = new BurgerCompletionState();
        int calls = 0;
        Assert.That(completion.CanComplete(1, 0), Is.False);
        Assert.That(completion.TryComplete(1, 0, () => { calls++; return true; }), Is.False);
        Assert.That(calls, Is.Zero);
        Assert.That(completion.IsLocked, Is.False);
    }

    [Test]
    public void RapidRepeatedCompletionConsumesExactlyOnePatty()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(5);
        int calls = 0;
        for (int i = 0; i < 100; i++)
            Assert.That(completion.TryComplete(4, tray.Count, () => { calls++; return tray.TryConsume(1); }), Is.EqualTo(i == 0));
        Assert.That(calls, Is.EqualTo(1));
        Assert.That(tray.Count, Is.EqualTo(4));
        Assert.That(completion.IsCompleted && completion.IsLocked, Is.True);
    }

    [Test]
    public void ReentrantStockNotificationCannotCompleteTwice()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(3);
        int nestedCalls = 0;
        Assert.That(completion.TryComplete(2, tray.Count, () =>
        {
            Assert.That(tray.TryConsume(1), Is.True);
            Assert.That(completion.IsLocked, Is.True);
            Assert.That(completion.CanComplete(2, tray.Count), Is.False);
            Assert.That(completion.TryComplete(2, tray.Count, () => { nestedCalls++; return tray.TryConsume(1); }), Is.False);
            return true;
        }), Is.True);
        Assert.That(nestedCalls, Is.Zero);
        Assert.That(tray.Count, Is.EqualTo(2));
    }

    [Test]
    public void FailedStockConsumptionAllowsRetryWithoutMarkingComplete()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(2);
        Assert.That(completion.TryComplete(1, tray.Count, () => false), Is.False);
        Assert.That(completion.IsLocked, Is.False);
        Assert.That(completion.IsCompleted, Is.False);
        Assert.That(tray.Count, Is.EqualTo(2));
        Assert.That(completion.TryComplete(1, tray.Count, () => tray.TryConsume(1)), Is.True);
        Assert.That(tray.Count, Is.EqualTo(1));
    }

    [Test]
    public void CompletedBurgerStaysLockedWhenStockChanges()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(2);
        Assert.That(completion.TryComplete(1, tray.Count, () => tray.TryConsume(1)), Is.True);
        var inventory = new KitchenInventoryState(8);
        inventory.TryAdd(FoodItem.CookedPatty);
        Assert.That(tray.DepositAll(inventory), Is.EqualTo(1));
        Assert.That(completion.CanComplete(3, tray.Count), Is.False);
        Assert.That(completion.TryComplete(3, tray.Count, () => tray.TryConsume(1)), Is.False);
        Assert.That(tray.Count, Is.EqualTo(2));
    }

    [Test]
    public void NewBurgerUsesRemainingSharedTrayStock()
    {
        var tray = new PattyTrayState(2);
        var first = new BurgerCompletionState();
        Assert.That(first.TryComplete(1, tray.Count, () => tray.TryConsume(1)), Is.True);
        var next = new BurgerCompletionState();
        Assert.That(tray.Count, Is.EqualTo(1));
        Assert.That(next.CanComplete(0, tray.Count), Is.False);
        Assert.That(next.TryComplete(1, tray.Count, () => tray.TryConsume(1)), Is.True);
        Assert.That(tray.Count, Is.Zero);
        Assert.That(first.TryComplete(1, 2, () => true), Is.False);
    }
}
