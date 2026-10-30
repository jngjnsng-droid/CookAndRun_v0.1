using NUnit.Framework;
using CookAndRun.Cooking;

public sealed class PattyInventoryStateTests
{
    [Test]
    public void EightCellsStoreEightPattiesAndRejectNinth()
    {
        var inventory = new PattyInventoryState(8);
        for (int i = 0; i < 8; i++) Assert.That(inventory.TryAdd(), Is.True);
        Assert.That(inventory.Count, Is.EqualTo(8));
        Assert.That(inventory.TryAdd(), Is.False);
        Assert.That(inventory.Count, Is.EqualTo(8));
    }

    [Test]
    public void GrillAndInventoryTransferOnceAndFullInventoryKeepsPatty()
    {
        var inventory = new PattyInventoryState(1);
        var slot = new GrillSlotState();
        slot.TryInteract(null); slot.Tick(8, 8, 5);
        Assert.That(slot.TryInteract(inventory.TryAdd), Is.True);
        Assert.That(inventory.Count, Is.EqualTo(1));
        Assert.That(slot.State, Is.EqualTo(PattyState.Empty));
        slot.TryInteract(null); slot.Tick(8, 8, 5);
        Assert.That(slot.TryInteract(inventory.TryAdd), Is.False);
        Assert.That(slot.State, Is.EqualTo(PattyState.Cooked));
        slot.Tick(5, 8, 5);
        Assert.That(slot.TryInteract(inventory.TryAdd), Is.True);
        Assert.That(inventory.Count, Is.EqualTo(1));
        Assert.That(slot.State, Is.EqualTo(PattyState.Empty));
    }
    [Test]
    public void DiscardFromFullInventoryFreesSpaceForAnotherPatty()
    {
        var inventory = new PattyInventoryState(8);
        for (int i = 0; i < 8; i++) inventory.TryAdd();
        Assert.That(inventory.TryDiscardAt(3), Is.True);
        Assert.That(inventory.Count, Is.EqualTo(7));
        Assert.That(inventory.TryAdd(), Is.True);
        Assert.That(inventory.Count, Is.EqualTo(8));
        Assert.That(inventory.TryAdd(), Is.False);
    }

    [Test]
    public void EmptyAndInvalidSlotsDoNotDiscardAnotherPatty()
    {
        var inventory = new PattyInventoryState(8);
        Assert.That(inventory.TryDiscardAt(0), Is.False);
        inventory.TryAdd();
        Assert.That(inventory.TryDiscardAt(-1), Is.False);
        Assert.That(inventory.TryDiscardAt(1), Is.False);
        Assert.That(inventory.TryDiscardAt(8), Is.False);
        Assert.That(inventory.Count, Is.EqualTo(1));
        Assert.That(inventory.TryDiscardAt(0), Is.True);
        Assert.That(inventory.TryDiscardAt(0), Is.False);
        Assert.That(inventory.Count, Is.Zero);
    }

    [Test]
    public void AllEightPattiesCanBeDiscardedWithoutNegativeCount()
    {
        var inventory = new PattyInventoryState(8);
        for (int i = 0; i < 8; i++) inventory.TryAdd();
        for (int i = 7; i >= 0; i--)
            Assert.That(inventory.TryDiscardAt(i), Is.True);
        Assert.That(inventory.Count, Is.Zero);
        Assert.That(inventory.TryDiscardAt(0), Is.False);
    }
}
