using CookAndRun.Progression;
using NUnit.Framework;

public sealed class StudioRaceSessionTests
{
    private GameSession session;

    [SetUp]
    public void Begin()
    {
        session = new GameSession();
        Assert.IsTrue(session.PrepareSelectedChapter(5));
        Assert.IsTrue(session.ConfigureRivalTiming(12, 8));
        Assert.IsTrue(session.StartChapter());
    }

    private OrderOutcome Order(int room) => new OrderOutcome(session.RunId, 5, "order-" + room, 1000);

    private void ClearEncounter(int room)
    {
        Assert.IsTrue(session.TryBeginStudioEncounter(session.RunId, room));
        Assert.IsTrue(session.TryResolveStudioEncounter(session.RunId, room, true));
    }

    [Test]
    public void OnlyThreeDifferentRoomsWinImmediatelyAndPayOnce()
    {
        for (int room = 1; room <= 3; room++)
        {
            var order = Order(room);
            Assert.IsFalse(session.TrySettleOrder(order));
            Assert.IsFalse(session.TrySettleStudioOrder(room, order));
            ClearEncounter(room);
            Assert.IsFalse(session.TrySettleStudioOrder(room + 1, order));
            Assert.IsTrue(session.TrySettleStudioOrder(room, order));
            Assert.IsFalse(session.TrySettleStudioOrder(room, order));
            Assert.AreEqual(room * 1000, session.Wallet);
            Assert.AreEqual(room, session.StudioRace.CompletedRooms);
            Assert.IsFalse(session.TryFinishEarly());
        }
        Assert.AreEqual(SessionState.Result, session.State);
        Assert.IsTrue(session.LastResult.Passed);
        Assert.AreEqual(3, session.LastResult.CompletedOrderTarget);
        Assert.AreEqual(3, session.LastResult.AccurateOrders);
    }

    [Test]
    public void ClearBonusPaysExactlyOnceWithoutChangingDeliveryRevenue()
    {
        var rules = ChapterRules.CreateDefaults();
        rules[4] = new ChapterRules(5, 0, 80000, 80, 3, 4000);
        session = new GameSession(rules: rules);
        Assert.IsTrue(session.StartSelectedChapter(5));
        for (int room = 1; room <= 3; room++)
        {
            ClearEncounter(room);
            Assert.IsTrue(session.TrySettleStudioOrder(room, Order(room)));
        }
        Assert.IsTrue(session.LastResult.Passed);
        Assert.AreEqual(3000, session.LastResult.NetRevenue);
        Assert.AreEqual(4000, session.LastResult.ClearBonus);
        Assert.AreEqual(7000, session.Wallet);
        Assert.IsFalse(session.TrySettleStudioOrder(3, Order(3)));
        Assert.AreEqual(7000, session.LastResult.WalletAtFinish);
    }

    [Test]
    public void ThirdDeliveryInSameFrameAsRivalAssistancePaysAndWinsTogether()
    {
        session = new GameSession();
        Assert.IsTrue(session.StartSelectedChapter(5));
        Assert.IsTrue(session.ConfigureKitchenFouls(18, 14, 22, 1.8f));
        for (int room = 1; room <= 2; room++)
        {
            ClearEncounter(room);
            Assert.IsTrue(session.TrySettleStudioOrder(room, Order(room)));
        }

        ClearEncounter(3);
        // 60 FPS에서 19.2초에 같은 프레임의 입력을 보낸다. 보조 직원 때문에 두 시계는 다른 값이다.
        for (int frame = 0; frame < 1152; frame++)
            session.AdvanceTime(1f / 60f);
        Assert.Greater(session.RivalElapsedSeconds, session.ElapsedSeconds);
        Assert.IsTrue(session.TrySettleStudioOrder(3, Order(3)));
        Assert.AreEqual(3, session.StudioRace.CompletedRooms);
        Assert.AreEqual(3, session.CompletedOrders);
        Assert.AreEqual(3000, session.Wallet);
        Assert.AreEqual(Stage5RacePhase.Won, session.StudioRace.Phase);
        Assert.IsTrue(session.LastResult.Passed);
        Assert.IsFalse(session.TrySettleStudioOrder(3, Order(3)));
        Assert.AreEqual(3000, session.Wallet);
    }

    [Test]
    public void WalletOverflowLeavesRoomAndOrderAvailableForRetry()
    {
        session = new GameSession(long.MaxValue - 1);
        Assert.IsTrue(session.StartSelectedChapter(5));
        ClearEncounter(1);
        Assert.IsFalse(session.TrySettleStudioOrder(1, Order(1)));
        Assert.AreEqual(long.MaxValue - 1, session.Wallet);
        Assert.AreEqual(0, session.CompletedOrders);
        Assert.AreEqual(0, session.ChapterRevenue);
        Assert.AreEqual(0, session.StudioRace.CompletedRooms);
        Assert.AreEqual(Stage5RacePhase.AwaitingDelivery, session.StudioRace.Phase);

        var affordable = new OrderOutcome(session.RunId, 5, "order-1", 1);
        Assert.IsTrue(session.TrySettleStudioOrder(1, affordable));
        Assert.AreEqual(long.MaxValue, session.Wallet);
        Assert.AreEqual(1, session.StudioRace.CompletedRooms);
        Assert.AreEqual(1, session.CompletedOrders);
    }

    [Test]
    public void FinalIgnoresLegacyTimeLimitUntilRivalActuallyFinishes()
    {
        var rules = ChapterRules.CreateDefaults();
        rules[4] = new ChapterRules(5, 180, 80000);
        var final = new GameSession(rules: rules);
        Assert.IsTrue(final.PrepareSelectedChapter(5));
        Assert.IsTrue(final.ConfigureRivalTiming(150, 90));
        Assert.IsTrue(final.StartChapter());
        Assert.IsFalse(final.CurrentRules.HasTimeLimit);
        final.AdvanceTime(180);
        Assert.IsTrue(final.CanAcceptActions);
        Assert.AreEqual(.75, final.RivalProgress01, .00001);
        final.AdvanceTime(60);
        Assert.AreEqual(Stage5RacePhase.RivalFinished, final.StudioRace.Phase);
        Assert.IsFalse(final.LastResult.Passed);
    }

    [Test]
    public void WrongDeliveryCompletesOneReceiptThenEndsTheRun()
    {
        ClearEncounter(1);
        var wrong = new OrderOutcome(session.RunId, 5, "wrong", 1000, new[] { new OrderViolation("CASH_CHANGE", 30) });
        Assert.IsTrue(session.TrySettleStudioOrder(1, wrong));
        Assert.AreEqual(SessionState.Result, session.State);
        Assert.IsFalse(session.LastResult.Passed);
        Assert.AreEqual(700, session.Wallet);
        Assert.AreEqual(0, session.StudioRace.CompletedRooms);
        Assert.IsFalse(session.TrySettleStudioOrder(1, wrong));
    }

    [Test]
    public void RecoveryUsesBusinessTimeAndRivalWinsAtDeadline()
    {
        session.AdvanceTime(16);
        Assert.IsTrue(session.TryBeginStudioEncounter(session.RunId, 1));
        Assert.IsTrue(session.TryResolveStudioEncounter(session.RunId, 1, false));
        session.BeginLoading();
        session.AdvanceTime(40);
        session.EndLoading();
        session.SetPaused(true);
        session.AdvanceTime(40);
        session.SetPaused(false);
        session.AdvanceTime(.6);
        Assert.AreEqual(1.2, session.StudioRace.RecoverySecondsRemaining, .00001);
        Assert.AreEqual(.83, session.RivalProgress01, .00001);
        Assert.IsFalse(session.TrySettleStudioOrder(1, Order(1)));
        session.AdvanceTime(1.2);
        Assert.AreEqual(Stage5RacePhase.AwaitingDelivery, session.StudioRace.Phase);
        session.AdvanceTime(2.2);
        Assert.AreEqual(1, session.RivalProgress01);
        Assert.AreEqual(Stage5RacePhase.RivalFinished, session.StudioRace.Phase);
        Assert.IsFalse(session.LastResult.Passed);
        Assert.IsFalse(session.TrySettleStudioOrder(1, Order(1)));
        Assert.AreEqual(0, session.Wallet);
    }

    [Test]
    public void BagLossEndsImmediatelyAndRetryInvalidatesTheOldAttempt()
    {
        int oldRun = session.RunId;
        ClearEncounter(1);
        Assert.IsTrue(session.TrySettleStudioOrder(1, Order(1)));
        Assert.IsTrue(session.TryBeginStudioEncounter(oldRun, 2));
        Assert.IsTrue(session.TryResolveStudioEncounter(oldRun, 2, false));
        Assert.AreEqual(Stage5RacePhase.BagLost, session.StudioRace.Phase);
        Assert.IsFalse(session.LastResult.Passed);
        Assert.IsTrue(session.RetryChapter(true));
        Assert.IsTrue(session.StartChapter());
        Assert.AreEqual(0, session.RivalProgress01);
        Assert.IsFalse(session.TryBeginStudioEncounter(oldRun, 1));
        Assert.IsTrue(session.TryBeginStudioEncounter(session.RunId, 1));
    }
}
