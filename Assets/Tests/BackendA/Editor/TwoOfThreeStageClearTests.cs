using System.Linq;
using CookAndRun.Progression;
using NUnit.Framework;

public sealed class TwoOfThreeStageClearTests
{
    static GameSession Start(int stage)
    {
        var rules = Enumerable.Range(1,4).Select(n => new ChapterRules(n,180,999999,100,3,4000,2)).ToArray();
        var session = new GameSession(rules: rules);
        Assert.IsTrue(session.StartSelectedChapter(stage));
        Assert.AreEqual(2, session.CurrentRules.RequiredAccurateOrders);
        return session;
    }

    [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
    public void SuccessWaitsForAllOrdersButSecondFailureEndsImmediately(int stage)
    {
        foreach (int successes in new[]{0,1,2,3})
        foreach (int failedPosition in new[]{0,1,2})
        {
            var session = Start(stage);
            bool finished=false;int completed=0;
            for (int i=0;i<3;i++)
            {
                bool accurate = successes == 3 || (successes == 2 ? i != failedPosition : successes == 1 && i == failedPosition);
                var order = new OrderOutcome(session.RunId, stage, "order-"+i, 10000,
                    accurate ? null : new[]{new OrderViolation("FOOD",100)});
                Assert.IsTrue(session.TrySettleOrder(order));
                Assert.IsFalse(session.TrySettleOrder(order));
                completed++;
                if(session.OrderSuccessTargetUnreachable)
                {
                    Assert.IsTrue(session.TryFinishEarly());finished=true;break;
                }
                if(i<2)
                {
                    Assert.IsFalse(session.TryFinishEarly(), "두 건을 먼저 성공해도 마지막 주문까지 진행");
                    Assert.IsNull(session.LastResult);
                    Assert.IsTrue(session.CanAcceptActions);
                }
            }
            if(stage==4 && successes>=2)
            {
                Assert.IsTrue(session.Stage4AwaitingCourierCapture);
                Assert.IsFalse(session.TryFinishEarly());
                Assert.IsTrue(session.TryBeginStage4CourierChase(0,0,-100,100));
                Assert.IsTrue(session.TryBindStage4Courier());
            }
            if(!finished)Assert.IsTrue(session.TryFinishEarly());
            Assert.AreEqual(successes>=2,session.LastResult.Passed);
            Assert.AreEqual(completed,session.LastResult.CompletedOrders);
            Assert.AreEqual(2,session.LastResult.RequiredAccurateOrders);
            Assert.AreEqual(session.AccurateOrders*10000,session.LastResult.NetRevenue);
            long wallet = session.AccurateOrders*10000 + (successes>=2 ? 4000 : 0);
            Assert.AreEqual(wallet,session.Wallet);
            Assert.IsFalse(session.TryFinishEarly());
            Assert.AreEqual(wallet,session.Wallet,"추가 마감은 중복 보상 금지");
        }
    }

    [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
    public void TwoSuccessesAllowElectionWithoutGivingThirdOrderReward(int stage)
    {
        var session = Start(stage);
        Assert.IsFalse(session.TryChooseEarlyClear());
        for (int i = 0; i < 2; i++)
            Assert.IsTrue(session.TrySettleOrder(new OrderOutcome(session.RunId, stage, "order-" + i, 10000)));
        Assert.IsTrue(session.CanChooseEarlyClear);
        Assert.IsFalse(session.TryFinishEarly(), "자동 마감은 플레이어의 선택을 기다린다.");
        Assert.IsTrue(session.TryChooseEarlyClear());
        if (stage == 4)
        {
            Assert.IsTrue(session.Stage4AwaitingCourierCapture);
            Assert.IsNull(session.LastResult);
            Assert.IsFalse(session.TrySettleOrder(new OrderOutcome(session.RunId, stage, "skipped", 10000)));
            Assert.IsTrue(session.TryBeginStage4CourierChase(0, 0, -100, 100));
            Assert.IsTrue(session.TryBindStage4Courier());
            Assert.IsTrue(session.TryFinishEarly());
        }
        Assert.IsTrue(session.LastResult.Passed);
        Assert.AreEqual(2, session.LastResult.CompletedOrders);
        Assert.AreEqual(20000, session.LastResult.NetRevenue);
        Assert.AreEqual(24000, session.Wallet);
        Assert.IsFalse(session.TryChooseEarlyClear());
        Assert.IsFalse(session.TryFinishEarly());
        Assert.AreEqual(24000, session.Wallet);
    }

    [Test]
    public void ParkEarlyChoiceStillFailsIfCaptureTimesOut()
    {
        var session = Start(4);
        for (int i = 0; i < 2; i++)
            Assert.IsTrue(session.TrySettleOrder(new OrderOutcome(session.RunId, 4, "park-" + i, 10000)));
        Assert.IsTrue(session.TryChooseEarlyClear());
        session.AdvanceTime(session.CurrentRules.DurationSeconds);
        Assert.IsFalse(session.LastResult.Passed);
        Assert.AreEqual(0, session.LastResult.ClearBonus);
    }

    [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
    public void FirstTwoFailuresEndWithTwoReceiptsAndNoRemainingOrderOrClearBonus(int stage)
    {
        var session=Start(stage);int token=session.RunId;
        var first=new OrderOutcome(token,stage,"first-failure",10000,new[]{new OrderViolation("FOOD",100)});
        Assert.IsTrue(session.TrySettleOrder(first));Assert.IsFalse(session.TrySettleOrder(first));
        Assert.IsFalse(session.TryFinishEarly());Assert.IsTrue(session.CanAcceptActions);
        Assert.IsTrue(session.TrySettleOrder(new OrderOutcome(token,stage,"second-failure",10000,new[]{new OrderViolation("REQUEST",30)})));
        Assert.IsTrue(session.OrderSuccessTargetUnreachable);Assert.IsTrue(session.TryFinishEarly());
        Assert.IsFalse(session.LastResult.Passed);Assert.AreEqual(2,session.LastResult.CompletedOrders);
        Assert.AreEqual(0,session.LastResult.AccurateOrders);Assert.AreEqual(0,session.LastResult.ClearBonus);
        Assert.AreEqual(7000,session.Wallet);Assert.IsFalse(session.CanAcceptActions);
        Assert.IsFalse(session.TrySettleOrder(new OrderOutcome(token,stage,"remaining",10000)));
        Assert.IsFalse(session.TryFinishEarly());Assert.AreEqual(7000,session.Wallet);
        Assert.IsTrue(session.RetryChapter(true));Assert.AreNotEqual(token,session.RunId);
        Assert.AreEqual(0,session.CompletedOrders);Assert.IsFalse(session.OrderSuccessTargetUnreachable);
        Assert.AreEqual(7000,session.Wallet);
    }

    [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
    public void TwoSuccessesDoNotPassTimeoutWithThirdOrderRemaining(int stage)
    {
        var session=Start(stage);
        for(int i=0;i<2;i++)Assert.IsTrue(session.TrySettleOrder(new OrderOutcome(session.RunId,stage,"order-"+i,10000)));
        session.AdvanceTime(session.CurrentRules.DurationSeconds);
        Assert.IsFalse(session.LastResult.Passed);
        Assert.AreEqual(0,session.LastResult.ClearBonus);
    }

    [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
    public void ForcedFailureStillOverridesTwoSuccesses(int stage)
    {
        var session=Start(stage);
        for(int i=0;i<2;i++)Assert.IsTrue(session.TrySettleOrder(new OrderOutcome(session.RunId,stage,"order-"+i,10000)));
        Assert.IsTrue(session.TryFailChapter("강제 실패"));
        Assert.IsFalse(session.LastResult.Passed);
    }
}

