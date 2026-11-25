using System;
using CookAndRun.Progression;
using NUnit.Framework;

public sealed class Stage5DeliveryRaceTests
{
    private static void ReachDoor(Stage5DeliveryRace race, int room, double time)
    {
        Assert.That(race.TryBeginEncounter(room, time), Is.True);
        Assert.That(race.TryResolveEncounter(room, true, time), Is.True);
    }

    private static void DeliverCorrectly(Stage5DeliveryRace race, int room, double time)
    {
        ReachDoor(race, room, time);
        Assert.That(race.TryDeliver(room, true, time), Is.True);
    }

    [Test]
    public void ThreeDistinctCorrectDeliveriesWinImmediatelyAndCannotBeCountedAgain()
    {
        var race = new Stage5DeliveryRace(100);
        Assert.That(race.TryBeginEncounter(2, 10), Is.False);
        Assert.That(race.TryDeliver(1, true, 10), Is.False);
        DeliverCorrectly(race, 1, 20);
        Assert.That(race.TryBeginEncounter(1, 20), Is.False);
        ReachDoor(race, 2, 40);
        Assert.That(race.TryDeliver(1, true, 40), Is.False);
        Assert.That(race.TryDeliver(2, true, 40), Is.True);
        DeliverCorrectly(race, 3, 99.999);
        Assert.That(race.Phase, Is.EqualTo(Stage5RacePhase.Won));
        Assert.That(race.RoomNumber, Is.EqualTo(3));
        Assert.That(race.TryDeliver(3, true, 99.999), Is.False);
        Assert.That(race.AdvanceTo(100), Is.False);
        Assert.That(race.CompletedRooms, Is.EqualTo(3));
        Assert.That(race.Phase, Is.EqualTo(Stage5RacePhase.Won));
    }

    [TestCase(1)]
    [TestCase(3)]
    public void BothFallsConsumeThreeActiveSecondsWithoutRestartingOnRepeatedInput(int room)
    {
        var race = new Stage5DeliveryRace(180);
        for (int n = 1; n < room; n++) DeliverCorrectly(race, n, n);
        Assert.That(race.TryBeginEncounter(room, 20), Is.True);
        Assert.That(race.TryResolveEncounter(room, false, 21), Is.True);
        Assert.That(race.Phase, Is.EqualTo(Stage5RacePhase.Recovering));
        Assert.That(race.RecoverySecondsRemaining, Is.EqualTo(3.0));
        Assert.That(race.TryResolveEncounter(room, false, 22), Is.False);
        Assert.That(race.RecoverySecondsRemaining, Is.EqualTo(2.0));
        // No elapsed business time during pause/loading, irrespective of render frames.
        race.AdvanceTo(22);
        race.AdvanceTo(22);
        Assert.That(race.RecoverySecondsRemaining, Is.EqualTo(2.0));
        Assert.That(race.TryBeginEncounter(room, 23), Is.False);
        Assert.That(race.TryDeliver(room, true, 23.999), Is.False);
        Assert.That(race.TryDeliver(room, true, 24), Is.True);
        Assert.That(race.RecoverySecondsRemaining, Is.Zero);
        Assert.That(race.CompletedRooms, Is.EqualTo(room));
    }

    [Test]
    public void LosingTheBagIsImmediatelyTerminalWithoutARecoveryWindow()
    {
        var race = new Stage5DeliveryRace(180);
        DeliverCorrectly(race, 1, 5);
        Assert.That(race.TryBeginEncounter(2, 10), Is.True);
        Assert.That(race.TryResolveEncounter(2, false, 11), Is.True);
        Assert.That(race.Phase, Is.EqualTo(Stage5RacePhase.BagLost));
        Assert.That(race.IsFinished, Is.True);
        Assert.That(race.RecoverySecondsRemaining, Is.Zero);
        Assert.That(race.TryResolveEncounter(2, true, 11), Is.False);
        Assert.That(race.TryDeliver(2, true, 12), Is.False);
        Assert.That(race.AdvanceTo(200), Is.False);
        Assert.That(race.Phase, Is.EqualTo(Stage5RacePhase.BagLost));
    }

    [TestCase(100)]
    [TestCase(105)]
    public void ThirdDeliveryAtOrAfterRivalFinishLosesWithoutASeparateClockTick(double arrival)
    {
        var race = new Stage5DeliveryRace(100);
        DeliverCorrectly(race, 1, 1);
        DeliverCorrectly(race, 2, 2);
        ReachDoor(race, 3, 99);
        Assert.That(race.TryDeliver(3, true, arrival), Is.False);
        Assert.That(race.Phase, Is.EqualTo(Stage5RacePhase.RivalFinished));
        Assert.That(race.CompletedRooms, Is.EqualTo(2));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void IncorrectDeliveryEndsTheAttemptWithoutCountingThatRoom(int room)
    {
        var race = new Stage5DeliveryRace(180);
        for (int n = 1; n < room; n++) DeliverCorrectly(race, n, n);
        ReachDoor(race, room, 10);
        Assert.That(race.TryDeliver(room, false, 11), Is.True);
        Assert.That(race.Phase, Is.EqualTo(Stage5RacePhase.WrongDelivery));
        Assert.That(race.CompletedRooms, Is.EqualTo(room - 1));
        Assert.That(race.TryDeliver(room, true, 12), Is.False);
        Assert.That(race.AdvanceTo(180), Is.False);
    }

    [Test]
    public void RivalCanFinishDuringKitchenOrRecoveryWithoutInput()
    {
        var kitchen = new Stage5DeliveryRace(42);
        kitchen.AdvanceTo(42);
        Assert.That(kitchen.Phase, Is.EqualTo(Stage5RacePhase.RivalFinished));
        var recovery = new Stage5DeliveryRace(42);
        recovery.TryBeginEncounter(1, 39);
        recovery.TryResolveEncounter(1, false, 40);
        recovery.AdvanceTo(43);
        Assert.That(recovery.Phase, Is.EqualTo(Stage5RacePhase.RivalFinished));
        Assert.That(recovery.RecoverySecondsRemaining, Is.Zero);
    }

    [Test]
    public void ClockRejectsInvalidOrStaleTimesAndFreshRaceStartsAtRoomOne()
    {
        foreach (var invalid in new[] { -1d, 0d, double.NaN, double.PositiveInfinity })
            Assert.Throws<ArgumentOutOfRangeException>(() => new Stage5DeliveryRace(invalid));
        var race = new Stage5DeliveryRace(100);
        race.TryBeginEncounter(1, 50);
        foreach (var invalid in new[] { -1d, 49d, double.NaN, double.PositiveInfinity })
            Assert.That(race.TryResolveEncounter(1, true, invalid), Is.False);
        Assert.That(race.Phase, Is.EqualTo(Stage5RacePhase.Encounter));
        var retry = new Stage5DeliveryRace(100);
        Assert.That(retry.RoomNumber, Is.EqualTo(1));
        Assert.That(retry.CompletedRooms, Is.Zero);
        Assert.That(retry.Phase, Is.EqualTo(Stage5RacePhase.AwaitingEncounter));
    }
}
