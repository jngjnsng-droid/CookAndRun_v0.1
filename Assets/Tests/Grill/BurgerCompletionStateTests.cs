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
        Assert.That(completion.TryComplete(0, tray.Count, tray.TryConsume), Is.False);
        Assert.That(tray.Count, Is.EqualTo(3));
        Assert.That(completion.IsCompleted, Is.False);
    }

    [Test]
    public void EmptyTrayAllowsPattyFreeCompletionWithoutInvokingConsumer()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState();
        int calls = 0;
        Assert.That(completion.CanComplete(1, tray.Count), Is.True);
        Assert.That(completion.TryComplete(1, tray.Count, amount => { calls++; return tray.TryConsume(amount); }), Is.True);
        Assert.That(calls, Is.Zero);
        Assert.That(tray.Count, Is.Zero);
        Assert.That(completion.IsCompleted && completion.IsLocked, Is.True);
    }

    [Test]
    public void EmptyTrayStillRequiresAtLeastOneIngredient()
    {
        var completion = new BurgerCompletionState();
        int calls = 0;
        Assert.That(completion.CanComplete(0, 0), Is.False);
        Assert.That(completion.TryCompleteWithCommit(0, 0, amount => { calls++; return true; }), Is.False);
        Assert.That(calls, Is.Zero);
        Assert.That(completion.IsCompleted, Is.False);
    }

    [Test]
    public void ReservedPattyCannotCompleteAfterTrayRunsOut()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(1);
        Assert.That(completion.TryAddPatty(tray.Count), Is.True);
        Assert.That(tray.TryConsume(1), Is.True);
        int calls = 0;
        Assert.That(completion.TryAddPatty(tray.Count), Is.False);
        Assert.That(completion.CanComplete(2, tray.Count), Is.False);
        Assert.That(completion.TryCompleteWithCommit(2, tray.Count, amount => { calls++; return tray.TryConsume(amount); }), Is.False);
        Assert.That(calls, Is.Zero);
        Assert.That(tray.Count, Is.Zero);
        Assert.That(completion.PattyCount, Is.EqualTo(1));
        Assert.That(completion.IsCompleted, Is.False);
    }

    [Test]
    public void RapidRepeatedCompletionConsumesUsedPattiesExactlyOnce()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(5);
        Assert.That(completion.TryAddPatty(tray.Count), Is.True);
        Assert.That(completion.TryAddPatty(tray.Count), Is.True);
        int calls = 0;
        for (int i = 0; i < 100; i++)
            Assert.That(completion.TryComplete(4, tray.Count, amount =>
            {
                calls++;
                Assert.That(amount, Is.EqualTo(2));
                return tray.TryConsume(amount);
            }), Is.EqualTo(i == 0));
        Assert.That(calls, Is.EqualTo(1));
        Assert.That(tray.Count, Is.EqualTo(3));
        Assert.That(completion.IsCompleted && completion.IsLocked, Is.True);
        Assert.That(completion.TryAddPatty(tray.Count), Is.False);
    }

    [Test]
    public void ReentrantStockNotificationCannotCompleteTwice()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(5);
        completion.TryAddPatty(tray.Count);
        completion.TryAddPatty(tray.Count);
        int nestedCalls = 0;
        Assert.That(completion.TryComplete(4, tray.Count, amount =>
        {
            Assert.That(tray.TryConsume(amount), Is.True);
            Assert.That(completion.IsLocked, Is.True);
            Assert.That(completion.CanComplete(4, tray.Count), Is.False);
            Assert.That(completion.TryAddPatty(tray.Count), Is.False);
            Assert.That(completion.TryComplete(4, tray.Count, nestedAmount => { nestedCalls++; return tray.TryConsume(nestedAmount); }), Is.False);
            return true;
        }), Is.True);
        Assert.That(nestedCalls, Is.Zero);
        Assert.That(tray.Count, Is.EqualTo(3));
        Assert.That(completion.PattyCount, Is.EqualTo(2));
    }

    [Test]
    public void FailedStockConsumptionPreservesUsageForRetry()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(2);
        completion.TryAddPatty(tray.Count);
        Assert.That(completion.TryComplete(2, tray.Count, amount => false), Is.False);
        Assert.That(completion.IsLocked, Is.False);
        Assert.That(completion.IsCompleted, Is.False);
        Assert.That(completion.PattyCount, Is.EqualTo(1));
        Assert.That(tray.Count, Is.EqualTo(2));
        Assert.That(completion.TryComplete(2, tray.Count, tray.TryConsume), Is.True);
        Assert.That(tray.Count, Is.EqualTo(1));
    }

    [Test]
    public void CompletedBurgerStaysLockedWhenStockChanges()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(2);
        completion.TryAddPatty(tray.Count);
        Assert.That(completion.TryComplete(2, tray.Count, tray.TryConsume), Is.True);
        var inventory = new KitchenInventoryState(8);
        inventory.TryAdd(FoodItem.CookedPatty);
        Assert.That(tray.DepositAll(inventory), Is.EqualTo(1));
        Assert.That(completion.CanComplete(3, tray.Count), Is.False);
        Assert.That(completion.TryComplete(3, tray.Count, tray.TryConsume), Is.False);
        Assert.That(tray.Count, Is.EqualTo(2));
    }

    [Test]
    public void NewBurgerUsesRemainingSharedTrayStock()
    {
        var tray = new PattyTrayState(3);
        var first = new BurgerCompletionState();
        first.TryAddPatty(tray.Count);
        first.TryAddPatty(tray.Count);
        Assert.That(first.TryComplete(3, tray.Count, tray.TryConsume), Is.True);
        var next = new BurgerCompletionState();
        Assert.That(tray.Count, Is.EqualTo(1));
        Assert.That(next.PattyCount, Is.Zero);
        Assert.That(next.CanComplete(0, tray.Count), Is.False);
        Assert.That(next.TryAddPatty(tray.Count), Is.True);
        Assert.That(next.TryComplete(2, tray.Count, tray.TryConsume), Is.True);
        Assert.That(tray.Count, Is.Zero);
        Assert.That(first.TryComplete(3, 3, amount => true), Is.False);
    }

    [Test]
    public void TwoTrayPattiesAllowOnlyTwoPlacementsWithoutSpendingStock()
    {
        var tray = new PattyTrayState(2);
        var completion = new BurgerCompletionState();
        Assert.That(completion.TryAddPatty(tray.Count), Is.True);
        Assert.That(completion.TryAddPatty(tray.Count), Is.True);
        for (int i = 0; i < 100; i++)
            Assert.That(completion.TryAddPatty(tray.Count), Is.False);
        Assert.That(completion.CanAddPatty(tray.Count), Is.False);
        Assert.That(completion.PattyCount, Is.EqualTo(2));
        Assert.That(tray.Count, Is.EqualTo(2));
    }

    [Test]
    public void EmptyTrayAllowsNoPattyPlacements()
    {
        var completion = new BurgerCompletionState();
        Assert.That(completion.TryAddPatty(0), Is.False);
        Assert.That(completion.TryAddPatty(-1), Is.False);
        Assert.That(completion.PattyCount, Is.Zero);
    }

    [Test]
    public void LeavingUnfinishedAssemblyReleasesPlannedUsageWithoutSpendingStock()
    {
        var tray = new PattyTrayState(2);
        var unfinished = new BurgerCompletionState();
        unfinished.TryAddPatty(tray.Count);
        unfinished.TryAddPatty(tray.Count);
        Assert.That(tray.Count, Is.EqualTo(2));
        var reopened = new BurgerCompletionState();
        Assert.That(reopened.PattyCount, Is.Zero);
        Assert.That(reopened.TryAddPatty(tray.Count), Is.True);
        Assert.That(reopened.TryAddPatty(tray.Count), Is.True);
        Assert.That(tray.Count, Is.EqualTo(2));
    }

    [Test]
    public void StockDecreaseBlocksPlacementAndCompletionUntilEnoughStockReturns()
    {
        var tray = new PattyTrayState(3);
        var completion = new BurgerCompletionState();
        completion.TryAddPatty(tray.Count);
        completion.TryAddPatty(tray.Count);
        Assert.That(tray.TryConsume(2), Is.True);
        Assert.That(completion.TryAddPatty(tray.Count), Is.False);
        Assert.That(completion.CanComplete(3, tray.Count), Is.False);
        int calls = 0;
        Assert.That(completion.TryComplete(3, tray.Count, amount => { calls++; return tray.TryConsume(amount); }), Is.False);
        Assert.That(calls, Is.Zero);
        Assert.That(tray.Count, Is.EqualTo(1));
        var inventory = new KitchenInventoryState(8);
        inventory.TryAdd(FoodItem.CookedPatty);
        tray.DepositAll(inventory);
        Assert.That(completion.CanComplete(3, tray.Count), Is.True);
        Assert.That(completion.TryComplete(3, tray.Count, tray.TryConsume), Is.True);
        Assert.That(tray.Count, Is.Zero);
    }

    [Test]
    public void AssemblyWithoutPattyDoesNotSpendStockOnCompletion()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(2);
        int calls = 0;
        Assert.That(completion.TryComplete(3, tray.Count, amount => { calls++; return tray.TryConsume(amount); }), Is.True);
        Assert.That(calls, Is.Zero);
        Assert.That(tray.Count, Is.EqualTo(2));
        Assert.That(completion.IsCompleted, Is.True);
    }

    [Test]
    public void OtherIngredientLayersDoNotIncreasePattyConsumption()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(2);
        completion.TryAddPatty(tray.Count);
        Assert.That(completion.TryComplete(15, tray.Count, tray.TryConsume), Is.True);
        Assert.That(tray.Count, Is.EqualTo(1));
        Assert.That(completion.PattyCount, Is.EqualTo(1));
    }

    [Test]
    public void StockIncreaseAllowsOnlyNewlyAvailablePattyPlacements()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(2);
        completion.TryAddPatty(tray.Count);
        completion.TryAddPatty(tray.Count);
        var inventory = new KitchenInventoryState(8);
        inventory.TryAdd(FoodItem.CookedPatty);
        tray.DepositAll(inventory);
        Assert.That(completion.TryAddPatty(tray.Count), Is.True);
        Assert.That(completion.TryAddPatty(tray.Count), Is.False);
        Assert.That(completion.PattyCount, Is.EqualTo(3));
        Assert.That(tray.Count, Is.EqualTo(3));
    }

    [Test]
    public void RepeatedCancellationDiscardsReservationsWithoutStoringOrSpendingStock()
    {
        var tray = new PattyTrayState(3);
        var inventory = new KitchenInventoryState(8);
        var completion = new BurgerCompletionState();
        completion.TryAddPatty(tray.Count);
        completion.TryAddPatty(tray.Count);
        var burger = new BurgerRecipe(new[] { BurgerIngredient.Patty, BurgerIngredient.Patty });
        int transitions = 0, commits = 0;
        for (int i = 0; i < 100; i++) if (completion.TryCancel()) transitions++;
        Assert.That(completion.TryCompleteWithCommit(2, tray.Count, amount =>
        {
            commits++;
            return inventory.TryAddBurger(burger, tray.TryConsume);
        }), Is.False);
        Assert.That(transitions, Is.EqualTo(1));
        Assert.That(commits, Is.Zero);
        Assert.That(completion.IsCancelled && completion.IsLocked, Is.True);
        Assert.That(completion.IsCompleted, Is.False);
        Assert.That(completion.PattyCount, Is.Zero);
        Assert.That(completion.TryAddPatty(tray.Count), Is.False);
        Assert.That(tray.Count, Is.EqualTo(3));
        Assert.That(inventory.Count, Is.Zero);
        var reopened = new BurgerCompletionState();
        Assert.That(reopened.PattyCount, Is.Zero);
        Assert.That(reopened.IsCancelled || reopened.IsCompleted || reopened.IsLocked, Is.False);
        Assert.That(reopened.CanComplete(0, tray.Count), Is.False);
        Assert.That(reopened.TryAddPatty(tray.Count), Is.True);
    }

    [Test]
    public void EmptyAssemblyAndEmptyTrayCanStillBeCancelled()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState();
        Assert.That(completion.TryCancel(), Is.True);
        Assert.That(completion.TryCancel(), Is.False);
        Assert.That(completion.IsCancelled, Is.True);
        Assert.That(completion.IsCompleted, Is.False);
        Assert.That(tray.Count, Is.Zero);
    }

    [Test]
    public void CancellationCannotInterruptOrUndoSuccessfulCompletion()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(3);
        completion.TryAddPatty(tray.Count);
        completion.TryAddPatty(tray.Count);
        Assert.That(completion.TryComplete(3, tray.Count, amount =>
        {
            Assert.That(completion.TryCancel(), Is.False);
            return tray.TryConsume(amount);
        }), Is.True);
        Assert.That(completion.TryCancel(), Is.False);
        Assert.That(completion.IsCancelled, Is.False);
        Assert.That(completion.IsCompleted, Is.True);
        Assert.That(tray.Count, Is.EqualTo(1));
    }

    [Test]
    public void FailedCompletionCanBeCancelledWithoutInventingRefundedPatties()
    {
        var completion = new BurgerCompletionState();
        var tray = new PattyTrayState(2);
        completion.TryAddPatty(tray.Count);
        Assert.That(completion.TryComplete(2, tray.Count, amount => false), Is.False);
        Assert.That(completion.TryCancel(), Is.True);
        Assert.That(completion.IsCancelled, Is.True);
        Assert.That(completion.PattyCount, Is.Zero);
        Assert.That(tray.Count, Is.EqualTo(2));
    }
}
