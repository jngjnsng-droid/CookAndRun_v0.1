using NUnit.Framework;
using CookAndRun.Cooking;

public sealed class GrillSlotStateTests
{
    [Test]
    public void EmptyStartsCookingAndCannotBeCollectedEarly()
    {
        var slot = new GrillSlotState();
        Assert.That(slot.State, Is.EqualTo(PattyState.Empty));
        Assert.That(slot.TryInteract(null), Is.True);
        slot.Tick(7.99, 8, 5);
        Assert.That(slot.State, Is.EqualTo(PattyState.Cooking));
        Assert.That(slot.TryInteract(() => { Assert.Fail("조리 중 지급 금지"); return true; }), Is.False);
    }

    [Test]
    public void ExactBoundariesBecomeCookedThenBurnt()
    {
        var slot = new GrillSlotState();
        slot.TryInteract(null);
        slot.Tick(8, 8, 5);
        Assert.That(slot.State, Is.EqualTo(PattyState.Cooked));
        slot.Tick(4.99, 8, 5);
        Assert.That(slot.State, Is.EqualTo(PattyState.Cooked));
        slot.Tick(0.02, 8, 5);
        Assert.That(slot.State, Is.EqualTo(PattyState.Burnt));
    }

    [Test]
    public void SuccessfulCollectionStoresExactlyOneAndClearsSlot()
    {
        var slot = new GrillSlotState();
        int count = 0;
        slot.TryInteract(null); slot.Tick(8, 8, 5);
        Assert.That(slot.TryInteract(() => { count++; return true; }), Is.True);
        Assert.That(count, Is.EqualTo(1));
        Assert.That(slot.State, Is.EqualTo(PattyState.Empty));
        Assert.That(slot.ElapsedSeconds, Is.Zero);
    }

    [Test]
    public void FullInventoryLeavesCookedPattyAndItCanStillBurn()
    {
        var slot = new GrillSlotState();
        slot.TryInteract(null); slot.Tick(8, 8, 5);
        Assert.That(slot.TryInteract(() => false), Is.False);
        Assert.That(slot.State, Is.EqualTo(PattyState.Cooked));
        slot.Tick(5, 8, 5);
        Assert.That(slot.State, Is.EqualTo(PattyState.Burnt));
    }

    [Test]
    public void BurntDiscardsWithoutEverCallingInventory()
    {
        var slot = new GrillSlotState();
        slot.TryInteract(null); slot.Tick(100, 8, 5);
        Assert.That(slot.TryInteract(() => { Assert.Fail("탄 패티 지급 금지"); return true; }), Is.True);
        Assert.That(slot.State, Is.EqualTo(PattyState.Empty));
    }

    [Test]
    public void FourSlotsCookIndependently()
    {
        var slots = new[] { new GrillSlotState(), new GrillSlotState(), new GrillSlotState(), new GrillSlotState() };
        slots[0].TryInteract(null); slots[1].TryInteract(null);
        foreach (var slot in slots) slot.Tick(4, 8, 5);
        slots[2].TryInteract(null);
        foreach (var slot in slots) slot.Tick(4, 8, 5);
        Assert.That(slots[0].State, Is.EqualTo(PattyState.Cooked));
        Assert.That(slots[1].State, Is.EqualTo(PattyState.Cooked));
        Assert.That(slots[2].State, Is.EqualTo(PattyState.Cooking));
        Assert.That(slots[3].State, Is.EqualTo(PattyState.Empty));
    }

    [Test]
    public void PauseAndEmptySlotsDoNotAccumulateTime()
    {
        var slot = new GrillSlotState();
        slot.Tick(10, 8, 5);
        Assert.That(slot.ElapsedSeconds, Is.Zero);
        slot.TryInteract(null); slot.Tick(0, 8, 5); slot.Tick(-1, 8, 5);
        Assert.That(slot.ElapsedSeconds, Is.Zero);
    }

    [Test]
    public void InspectorTimesCanUseDifferentThresholds()
    {
        var slot = new GrillSlotState();
        slot.TryInteract(null); slot.Tick(2, 2, 3);
        Assert.That(slot.State, Is.EqualTo(PattyState.Cooked));
        slot.Tick(3, 2, 3);
        Assert.That(slot.State, Is.EqualTo(PattyState.Burnt));
        slot.Reset();
        Assert.That(slot.State, Is.EqualTo(PattyState.Empty));
    }

    [Test]
    public void MissingReceiverDoesNotRemoveCookedPatty()
    {
        var slot = new GrillSlotState();
        slot.TryInteract(null); slot.Tick(8, 8, 5);
        Assert.That(slot.TryInteract(null), Is.False);
        Assert.That(slot.State, Is.EqualTo(PattyState.Cooked));
    }
}
