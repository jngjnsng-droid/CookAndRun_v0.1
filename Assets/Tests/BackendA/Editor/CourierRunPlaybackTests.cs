using System.Collections.Generic;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;

public sealed class CourierRunPlaybackTests
{
    static GameSession Playing(int stage)
    {
        var session=new GameSession(rules:Enumerable.Range(0,6)
            .Select(n=>new ChapterRules(n,n==0 || n==5?0:180,0)).ToArray());
        Assert.IsTrue(session.StartSelectedChapter(stage));return session;
    }

    [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)][TestCase(5)]
    public void EveryStageUsesFinalStageCadenceAndPauseRules(int stage)
    {
        var session=Playing(stage);float distance=0;var frames=new HashSet<int>();
        for(int i=0;i<120;i++)
        {
            distance=CourierRunFrames.AdvanceDistance(distance,7,1f/60,true,
                CourierRunFrames.CanAdvance(session,false,false,false));
            frames.Add(CourierRunFrames.Frame(distance));
        }
        Assert.AreEqual(6,frames.Count);Assert.AreEqual(14,distance,.0001f);
        session.SetPaused(true);
        Assert.AreEqual(distance,CourierRunFrames.AdvanceDistance(distance,7,1,true,
            CourierRunFrames.CanAdvance(session,false,false,false)));
        session.SetPaused(false);session.BeginLoading();
        Assert.IsFalse(CourierRunFrames.CanAdvance(session,false,false,false));session.EndLoading();
        Assert.IsFalse(CourierRunFrames.CanAdvance(session,true,false,false));
        Assert.IsFalse(CourierRunFrames.CanAdvance(session,false,true,false));
        Assert.IsFalse(CourierRunFrames.CanAdvance(session,false,false,true));
        Assert.AreEqual(0,CourierRunFrames.AdvanceDistance(distance,7,1,false,true));
    }

    [Test]
    public void ThiefChaseBlocksOrdersButDoesNotFreezeRunning()
    {
        var session=Playing(3);
        Assert.IsTrue(session.TryBeginStage3Encounter(0,-1,-100,100));
        session.AdvanceStage3Encounter(.72,-1,false);
        session.AdvanceStage3Encounter(NeighborhoodTugState.SurpriseSeconds,-1,false);
        Assert.AreEqual(ThiefEncounterPhase.Chasing,session.Stage3Tug.Phase);
        Assert.IsTrue(session.Stage3Tug.InProgress,"일반 주문 입력은 차단되는 추격 상태");
        Assert.IsTrue(CourierRunFrames.CanAdvance(session,false,false,false));
        var frames=new HashSet<int>();float distance=0;
        for(int i=0;i<60;i++)
        {
            distance=CourierRunFrames.AdvanceDistance(distance,7,1f/60,true,
                CourierRunFrames.CanAdvance(session,false,false,false));
            frames.Add(CourierRunFrames.Frame(distance));
        }
        Assert.AreEqual(6,frames.Count,"추격 중에도 결승과 같은 6컷이 모두 재생된다");
    }
}
