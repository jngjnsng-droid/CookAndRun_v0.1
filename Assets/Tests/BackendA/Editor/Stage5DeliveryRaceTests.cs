using System;
using CookAndRun.Progression;
using NUnit.Framework;

public sealed class Stage5DeliveryRaceTests
{
    [Test]
    public void ParcelGaugeUsesStageThreeRulesIncludingHeldKeyAndPause()
    {
        var race = new Stage5DeliveryRace(1000);
        DeliverCorrectly(race, 1, 0);
        Assert.IsTrue(race.TryBeginEncounter(2, 0));
        void Tick(double seconds, bool held, bool paused = false) => race.AdvanceParcelTug(seconds, held, paused);
        Tick(0, false);
        Assert.AreEqual(50, race.ParcelTug.Gauge);
        Tick(.5, false);
        Assert.AreEqual(40, race.ParcelTug.Gauge);
        Tick(0, true);
        Assert.AreEqual(45, race.ParcelTug.Gauge);
        Tick(.25, true);
        Assert.AreEqual(40, race.ParcelTug.Gauge, "유지 키는 가산하지 않고 초당 20 감소한다.");
        Tick(10, false, true);
        Tick(0, true);
        Assert.AreEqual(40, race.ParcelTug.Gauge, "정지 중 입력은 재개 직후 보너스가 되지 않는다.");
        for (int i = 0; i < 12; i++) { Tick(0, false); Tick(0, true); }
        Assert.AreEqual(100, race.ParcelTug.Gauge);
        Assert.IsTrue(race.ParcelTug.Won);
        Assert.IsFalse(race.ParcelTug.Active);
        Assert.AreEqual(Stage5RacePhase.Encounter, race.Phase, "회수 연출 뒤 기존 요청으로 결과를 확정한다.");
        Assert.IsTrue(race.TryResolveEncounter(2, true, 0));
        Tick(100, false);
        Assert.AreEqual(100, race.ParcelTug.Gauge, "완료된 방은 추가 진행하지 않는다.");
    }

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
    public void FallsUseTheirOwnActiveRecoveryDurationWithoutRestartingOnRepeatedInput(int room)
    {
        var race = new Stage5DeliveryRace(180);
        for (int n = 1; n < room; n++) DeliverCorrectly(race, n, n);
        Assert.That(race.TryBeginEncounter(room, 20), Is.True);
        Assert.That(race.TryResolveEncounter(room, false, 21), Is.True);
        Assert.That(race.Phase, Is.EqualTo(Stage5RacePhase.Recovering));
        double duration = 1.8;
        Assert.That(race.RecoverySecondsRemaining, Is.EqualTo(duration).Within(.000001));
        Assert.That(race.TryResolveEncounter(room, false, 21.5), Is.False);
        Assert.That(race.RecoverySecondsRemaining, Is.EqualTo(duration - .5).Within(.000001));
        // No elapsed business time during pause/loading, irrespective of render frames.
        race.AdvanceTo(21.5);
        race.AdvanceTo(21.5);
        Assert.That(race.RecoverySecondsRemaining, Is.EqualTo(duration - .5).Within(.000001));
        Assert.That(race.TryBeginEncounter(room, 21.5), Is.False);
        Assert.That(race.TryDeliver(room, true, 21 + duration - .001), Is.False);
        Assert.That(race.TryDeliver(room, true, 21 + duration), Is.True);
        Assert.That(race.RecoverySecondsRemaining, Is.Zero);
        Assert.That(race.CompletedRooms, Is.EqualTo(room));
    }

    [Test]
    public void SameTimestampCommandsDoNotRoundTheSeparateRivalClockBackwards()
    {
        var race = new Stage5DeliveryRace(180);
        // 로딩/제재 때문에 두 시계가 달라진 실제 세션 조건을 재현한다.
        var sync = typeof(Stage5DeliveryRace).GetMethod("AdvanceTo",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            null, new[] { typeof(double), typeof(double) }, null);
        Assert.IsTrue((bool)sync.Invoke(race, new object[] { 20.2, 10.1 }));
        Assert.IsTrue(race.TryBeginEncounter(1, 20.2));
        Assert.IsTrue(race.TryResolveEncounter(1, true, 20.2));
        Assert.IsTrue(race.TryDeliver(1, true, 20.2));
        Assert.AreEqual(1, race.CompletedRooms);
    }

    [Test]
    public void BothFallsKeepCrawlingUntilTheCurrentDoorDelivery()
    {
        var race = new Stage5DeliveryRace(180);
        Assert.IsFalse(race.IsCrawling);
        race.TryBeginEncounter(1, 10);
        race.TryResolveEncounter(1, false, 11);
        Assert.IsTrue(race.IsCrawling);
        race.AdvanceTo(14);
        Assert.AreEqual(Stage5RacePhase.AwaitingDelivery, race.Phase);
        Assert.IsTrue(race.IsCrawling, "시간 경과만으로 일어나지 않는다.");
        Assert.IsFalse(race.TryDeliver(2, true, 15));
        Assert.IsTrue(race.IsCrawling, "다른 문 요청은 기는 상태를 해제하지 않는다.");
        Assert.IsTrue(race.TryDeliver(1, true, 16));
        Assert.IsFalse(race.IsCrawling);
        DeliverCorrectly(race, 2, 20);
        race.TryBeginEncounter(3, 21);
        race.TryResolveEncounter(3, false, 22);
        Assert.IsTrue(race.IsCrawling, "세 번째 날아차기도 같은 네 발 기기를 사용한다.");
        race.AdvanceTo(24);
        Assert.IsTrue(race.IsCrawling);
        Assert.IsTrue(race.TryDeliver(3, true, 24));
        Assert.IsFalse(race.IsCrawling);
        Assert.IsFalse(new Stage5DeliveryRace(180).IsCrawling);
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
