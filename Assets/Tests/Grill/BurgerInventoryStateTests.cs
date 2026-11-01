using System;
using System.Collections.Generic;
using NUnit.Framework;
using CookAndRun.Cooking;

public sealed class BurgerInventoryStateTests
{
    private static BurgerRecipe Recipe(params BurgerIngredient[] order) => new BurgerRecipe(order);

    [Test]
    public void RecipeCopiesExactOrderCountsAndNames()
    {
        var order = new List<BurgerIngredient> { BurgerIngredient.Lettuce, BurgerIngredient.Patty, BurgerIngredient.Tomato, BurgerIngredient.Patty, BurgerIngredient.TopBun };
        var burger = new BurgerRecipe(order);
        order[0] = BurgerIngredient.Cheese;
        order.Clear();
        Assert.That(burger.Layers, Is.EqualTo(new[] { BurgerIngredient.Lettuce, BurgerIngredient.Patty, BurgerIngredient.Tomato, BurgerIngredient.Patty, BurgerIngredient.TopBun }));
        Assert.That(burger.PattyCount, Is.EqualTo(2));
        Assert.That(burger.CountOf(BurgerIngredient.Patty), Is.EqualTo(2));
        Assert.That(burger.CountOf(BurgerIngredient.BottomBun), Is.Zero);
        Assert.That(BurgerRecipe.GetIngredientName(BurgerIngredient.Patty), Is.EqualTo("패티"));
        Assert.That(BurgerRecipe.GetIngredientName(BurgerIngredient.Lettuce), Is.EqualTo("양상추"));
        Assert.Throws<NotSupportedException>(() => ((IList<BurgerIngredient>)burger.Layers).Add(BurgerIngredient.Cheese));
    }

    [Test]
    public void InvalidRecipesCannotBeStored()
    {
        Assert.Throws<ArgumentNullException>(() => new BurgerRecipe(null));
        Assert.Throws<ArgumentException>(() => Recipe());
        Assert.Throws<ArgumentOutOfRangeException>(() => Recipe((BurgerIngredient)99));
        var inventory = new KitchenInventoryState(8);
        Assert.That(inventory.TryAddBurger(null, amount => true), Is.False);
        Assert.That(inventory.TryAdd(FoodItem.Burger), Is.False);
        Assert.That(inventory.Count, Is.Zero);
    }

    [Test]
    public void IdenticalRecipesStillHaveDistinctBurgerIds()
    {
        var first = Recipe(BurgerIngredient.BottomBun, BurgerIngredient.Patty);
        var second = Recipe(BurgerIngredient.BottomBun, BurgerIngredient.Patty);
        Assert.That(first.Id, Is.Not.EqualTo(second.Id));
        Assert.That(first.Layers, Is.EqualTo(second.Layers));
    }

    [Test]
    public void BurgerUsesOneExistingSlotAndChargesActualPattyCount()
    {
        var inventory = new KitchenInventoryState(8);
        inventory.TryAdd(FoodItem.ColaCan);
        var tray = new PattyTrayState(3);
        var burger = Recipe(BurgerIngredient.BottomBun, BurgerIngredient.Patty, BurgerIngredient.Patty, BurgerIngredient.TopBun);
        Assert.That(inventory.TryAddBurger(burger, tray.TryConsume), Is.True);
        Assert.That(tray.Count, Is.EqualTo(1));
        Assert.That(inventory.Count, Is.EqualTo(2));
        Assert.That(inventory.GetItem(0), Is.EqualTo(FoodItem.ColaCan));
        Assert.That(inventory.GetItem(1), Is.EqualTo(FoodItem.Burger));
        Assert.That(inventory.GetBurger(1), Is.SameAs(burger));
        Assert.That(inventory.GetBurger(0), Is.Null);
        Assert.That(inventory.GetBurger(8), Is.Null);
    }

    [Test]
    public void MultipleBurgersKeepSeparateIngredientOrders()
    {
        var inventory = new KitchenInventoryState(8);
        var tray = new PattyTrayState(3);
        var first = Recipe(BurgerIngredient.Lettuce, BurgerIngredient.Patty, BurgerIngredient.Cheese);
        var second = Recipe(BurgerIngredient.BottomBun, BurgerIngredient.Patty, BurgerIngredient.Onion, BurgerIngredient.Patty, BurgerIngredient.TopBun);
        inventory.TryAddBurger(first, tray.TryConsume);
        inventory.TryAddBurger(second, tray.TryConsume);
        Assert.That(inventory.GetBurger(0).Layers[0], Is.EqualTo(BurgerIngredient.Lettuce));
        Assert.That(inventory.GetBurger(1).Layers[0], Is.EqualTo(BurgerIngredient.BottomBun));
        Assert.That(inventory.GetBurger(0).PattyCount, Is.EqualTo(1));
        Assert.That(inventory.GetBurger(1).PattyCount, Is.EqualTo(2));
        Assert.That(inventory.CountOf(FoodItem.Burger), Is.EqualTo(2));
        Assert.That(tray.Count, Is.Zero);
    }

    [Test]
    public void FullInventoryDoesNotConsumeOrComplete()
    {
        var inventory = new KitchenInventoryState(8);
        for (int i = 0; i < 8; i++) inventory.TryAdd(FoodItem.ColaCan);
        var tray = new PattyTrayState(2);
        var completion = new BurgerCompletionState();
        completion.TryAddPatty(tray.Count);
        var burger = Recipe(BurgerIngredient.Patty);
        int calls = 0;
        Assert.That(inventory.CanAddBurger, Is.False);
        Assert.That(completion.TryCompleteWithCommit(1, tray.Count,
            amount => inventory.TryAddBurger(burger, used => { calls++; return tray.TryConsume(used); })), Is.False);
        Assert.That(calls, Is.Zero);
        Assert.That(tray.Count, Is.EqualTo(2));
        Assert.That(inventory.Count, Is.EqualTo(8));
        Assert.That(completion.IsCompleted, Is.False);
    }

    [Test]
    public void InsufficientPattyStockCannotPartiallyRegisterBurger()
    {
        var inventory = new KitchenInventoryState(8);
        var tray = new PattyTrayState(1);
        var burger = Recipe(BurgerIngredient.Patty, BurgerIngredient.Patty);
        Assert.That(inventory.TryAddBurger(burger, tray.TryConsume), Is.False);
        Assert.That(inventory.Count, Is.Zero);
        Assert.That(tray.Count, Is.EqualTo(1));
        var extra = new KitchenInventoryState(8);
        extra.TryAdd(FoodItem.CookedPatty);
        tray.DepositAll(extra);
        Assert.That(inventory.TryAddBurger(burger, tray.TryConsume), Is.True);
        Assert.That(tray.Count, Is.Zero);
    }

    [Test]
    public void SameBurgerIdCannotBeRegisteredTwiceEvenAfterRemoval()
    {
        var inventory = new KitchenInventoryState(8);
        var tray = new PattyTrayState(3);
        var burger = Recipe(BurgerIngredient.Patty);
        Assert.That(inventory.TryAddBurger(burger, tray.TryConsume), Is.True);
        Assert.That(inventory.TryAddBurger(burger, tray.TryConsume), Is.False);
        inventory.TryDiscardAt(0);
        Assert.That(inventory.TryAddBurger(burger, tray.TryConsume), Is.False);
        Assert.That(tray.Count, Is.EqualTo(2));
        Assert.That(inventory.Count, Is.Zero);
    }

    [Test]
    public void ReentrantStockNotificationCannotTakeReservedSlotOrChangeItems()
    {
        var inventory = new KitchenInventoryState(8);
        for (int i = 0; i < 7; i++) inventory.TryAdd(FoodItem.ColaCan);
        var tray = new PattyTrayState(2);
        var burger = Recipe(BurgerIngredient.Patty);
        Assert.That(inventory.TryAddBurger(burger, amount =>
        {
            Assert.That(inventory.CanAddBurger, Is.False);
            Assert.That(inventory.TryAdd(FoodItem.CookedPatty), Is.False);
            Assert.That(inventory.TryDiscardAt(0), Is.False);
            Assert.That(inventory.TryConsume(FoodItem.ColaCan, 1), Is.False);
            Assert.That(inventory.TryAddBurger(burger, tray.TryConsume), Is.False);
            return tray.TryConsume(amount);
        }), Is.True);
        Assert.That(inventory.Count, Is.EqualTo(8));
        Assert.That(inventory.CountOf(FoodItem.ColaCan), Is.EqualTo(7));
        Assert.That(inventory.GetBurger(7), Is.SameAs(burger));
        Assert.That(tray.Count, Is.EqualTo(1));
    }

    [Test]
    public void FailedConsumerKeepsSlotAndBurgerIdAvailableForRetry()
    {
        var inventory = new KitchenInventoryState(8);
        var burger = Recipe(BurgerIngredient.Patty);
        Assert.That(inventory.TryAddBurger(burger, amount => false), Is.False);
        Assert.That(inventory.CanAddBurger, Is.True);
        Assert.That(inventory.Count, Is.Zero);
        var tray = new PattyTrayState(1);
        Assert.That(inventory.TryAddBurger(burger, tray.TryConsume), Is.True);
        Assert.That(inventory.Count, Is.EqualTo(1));
    }

    [Test]
    public void ExistingPattyTransferPreservesBurgerMetadataAndOtherFood()
    {
        var inventory = new KitchenInventoryState(8);
        var burger = Recipe(BurgerIngredient.Lettuce, BurgerIngredient.TopBun);
        inventory.TryAdd(FoodItem.CookedPatty);
        inventory.TryAddBurger(burger, amount => false);
        inventory.TryAdd(FoodItem.ColaBottle);
        var tray = new PattyTrayState();
        Assert.That(tray.DepositAll(inventory), Is.EqualTo(1));
        Assert.That(inventory.GetBurger(0), Is.SameAs(burger));
        Assert.That(inventory.GetItem(1), Is.EqualTo(FoodItem.ColaBottle));
        Assert.That(inventory.Count, Is.EqualTo(2));
    }

    [Test]
    public void DiscardKeepsRemainingBurgerAttachedToCorrectSlot()
    {
        var inventory = new KitchenInventoryState(8);
        inventory.TryAdd(FoodItem.ColaCan);
        var first = Recipe(BurgerIngredient.Cheese);
        var second = Recipe(BurgerIngredient.Onion);
        inventory.TryAddBurger(first, amount => true);
        inventory.TryAddBurger(second, amount => true);
        Assert.That(inventory.TryDiscardAt(1), Is.True);
        Assert.That(inventory.GetBurger(1), Is.SameAs(second));
        Assert.That(inventory.GetBurger(2), Is.Null);
    }

    [Test]
    public void RapidCompletionRegistersConsumesAndTransitionsOnce()
    {
        var inventory = new KitchenInventoryState(8);
        var tray = new PattyTrayState(4);
        var completion = new BurgerCompletionState();
        completion.TryAddPatty(tray.Count);
        completion.TryAddPatty(tray.Count);
        var burger = Recipe(BurgerIngredient.Patty, BurgerIngredient.Lettuce, BurgerIngredient.Patty);
        int transitions = 0;
        for (int i = 0; i < 100; i++)
            if (completion.TryCompleteWithCommit(3, tray.Count, amount =>
                amount == burger.PattyCount && inventory.TryAddBurger(burger, tray.TryConsume))) transitions++;
        Assert.That(transitions, Is.EqualTo(1));
        Assert.That(inventory.Count, Is.EqualTo(1));
        Assert.That(inventory.GetBurger(0).Layers, Is.EqualTo(burger.Layers));
        Assert.That(tray.Count, Is.EqualTo(2));
    }

    [Test]
    public void EmptyTrayBurgerStoresAndTransitionsOnlyOnceWithoutCallingPattyConsumer()
    {
        var inventory = new KitchenInventoryState(8);
        var tray = new PattyTrayState();
        var completion = new BurgerCompletionState();
        var burger = Recipe(BurgerIngredient.BottomBun, BurgerIngredient.Cheese, BurgerIngredient.TopBun);
        int calls = 0, transitions = 0;
        for (int i = 0; i < 100; i++)
            if (completion.TryCompleteWithCommit(3, tray.Count, amount =>
                amount == burger.PattyCount && inventory.TryAddBurger(burger, used => { calls++; return tray.TryConsume(used); }))) transitions++;
        Assert.That(transitions, Is.EqualTo(1));
        Assert.That(calls, Is.Zero);
        Assert.That(inventory.Count, Is.EqualTo(1));
        Assert.That(inventory.GetBurger(0), Is.SameAs(burger));
        Assert.That(inventory.GetBurger(0).Layers, Is.EqualTo(burger.Layers));
        Assert.That(tray.Count, Is.Zero);
    }

    [Test]
    public void UnfinishedAssemblyDoesNotRegisterOrConsumeAnything()
    {
        var inventory = new KitchenInventoryState(8);
        var tray = new PattyTrayState(2);
        var unfinished = new BurgerCompletionState();
        unfinished.TryAddPatty(tray.Count);
        var recipe = Recipe(BurgerIngredient.Patty);
        Assert.That(unfinished.IsCompleted, Is.False);
        Assert.That(inventory.Count, Is.Zero);
        Assert.That(tray.Count, Is.EqualTo(2));
        Assert.That(new BurgerCompletionState().PattyCount, Is.Zero);
    }

    [Test]
    public void ReentrantCompletionCannotRegisterSecondBurger()
    {
        var inventory = new KitchenInventoryState(8);
        var tray = new PattyTrayState(3);
        var completion = new BurgerCompletionState();
        completion.TryAddPatty(tray.Count);
        var burger = Recipe(BurgerIngredient.Patty);
        int nestedCommits = 0;
        Assert.That(completion.TryCompleteWithCommit(1, tray.Count, amount =>
            inventory.TryAddBurger(burger, used =>
            {
                Assert.That(completion.TryCompleteWithCommit(1, tray.Count, nested => { nestedCommits++; return inventory.TryAddBurger(burger, tray.TryConsume); }), Is.False);
                return tray.TryConsume(used);
            })), Is.True);
        Assert.That(nestedCommits, Is.Zero);
        Assert.That(inventory.Count, Is.EqualTo(1));
        Assert.That(tray.Count, Is.EqualTo(2));
    }
}
