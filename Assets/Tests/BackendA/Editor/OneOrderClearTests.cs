using CookAndRun.Progression;
using NUnit.Framework;
public sealed class OneOrderClearTests
{
    // 5번은 StudioRaceSessionTests의 방별 정산·오배달 즉시 실패 경로를 사용한다.
    [TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)]
    public void OneSettledOrderClearsRegardlessOfRevenueAndAccuracy(int chapter)
    {
        var session=new GameSession(0);
        Assert.IsTrue(session.StartSelectedChapter(chapter));
        Assert.IsFalse(session.TryFinishEarly());
        var outcome=new OrderOutcome(session.RunId,chapter,"one",100,new[]{new OrderViolation("TEST",100)});
        Assert.IsTrue(session.TrySettleOrder(outcome));
        Assert.IsFalse(session.TrySettleOrder(outcome));
        Assert.IsTrue(session.TryFinishEarly());
        Assert.IsTrue(session.LastResult.Passed);
        Assert.AreEqual(1,session.LastResult.CompletedOrders);
        Assert.AreEqual(0,session.LastResult.NetRevenue);
        Assert.IsFalse(session.TryFinishEarly());
    }
    [TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)][TestCase(5)]
    public void NoOrderFailsAtTimeout(int chapter)
    {
        var session=new GameSession(0);session.StartSelectedChapter(chapter);
        session.AdvanceTime(1000);
        Assert.IsFalse(session.LastResult.Passed);
    }
}
