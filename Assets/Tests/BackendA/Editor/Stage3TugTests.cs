using System.Linq;
using CookAndRun.Progression;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using SessionState=CookAndRun.Progression.SessionState;
public sealed class Stage3TugTests
{
    static RectInt OpaqueBounds(Color32[] pixels,int width,RectInt area)
    {
        int left=area.xMax,right=-1,bottom=area.yMax,top=-1;
        for(int y=area.yMin;y<area.yMax;y++)for(int x=area.xMin;x<area.xMax;x++)if(pixels[y*width+x].a>=248) {
            left=System.Math.Min(left,x);right=System.Math.Max(right,x);bottom=System.Math.Min(bottom,y);top=System.Math.Max(top,y);
        }
        return new RectInt(left,bottom,right-left+1,top-bottom+1);
    }
    [Test] public void UnmaskCourierKeepsOriginalHeadWidthAndFixedHeightAcrossPoses()
    {
        const string originalPath="Assets/Sprites/Tutorial/TutorialPlayer_Delivery.png";
        var original=new Texture2D(2,2);var unmask=new Texture2D(2,2);
        try {
            original.LoadImage(System.IO.File.ReadAllBytes(originalPath));unmask.LoadImage(System.IO.File.ReadAllBytes("Assets/Resources/Stage3Tug/CourierUnmaskV1.png"));
            var sprite=AssetDatabase.LoadAllAssetsAtPath(originalPath).OfType<Sprite>().First(s=>s.name=="TutorialDelivery_00");
            var originalPixels=original.GetPixels32();var pixels=unmask.GetPixels32();var rect=sprite.rect;
            var body=OpaqueBounds(originalPixels,original.width,new RectInt((int)rect.x,(int)rect.y,(int)rect.width,(int)rect.height));
            // 모자/머리의 윗부분만 비교해 높이 든 손이 머리 너비에 포함되지 않게 한다.
            var head=OpaqueBounds(originalPixels,original.width,new RectInt(body.xMin,body.yMax-Mathf.CeilToInt(body.height*.48f),body.width,Mathf.CeilToInt(body.height*.48f)));
            float expected=(float)head.width/body.height;
            for(int i=0;i<4;i++) {
                int left=Mathf.FloorToInt(i*unmask.width/4f),right=Mathf.FloorToInt((i+1)*unmask.width/4f);
                var pose=OpaqueBounds(pixels,unmask.width,new RectInt(left,unmask.height/2,right-left,unmask.height-unmask.height/2));
                var poseHead=OpaqueBounds(pixels,unmask.width,new RectInt(pose.xMin,pose.yMax-Mathf.CeilToInt(pose.height*.48f),pose.width,Mathf.CeilToInt(pose.height*.48f)));
                Assert.AreEqual(expected,(float)poseHead.width/pose.height,.04f,"모자 동작에서도 원본의 넓은 머리/키 비율: "+i);
                Assert.AreEqual(352,pose.height,2,"같은 키로 팔 동작만 달라져야 한다: "+i);
            }
        } finally {UnityEngine.Object.DestroyImmediate(original);UnityEngine.Object.DestroyImmediate(unmask);}
    }
    static GameSession Session()
    {
        var s=new GameSession(0,true,new[]{new ChapterRules(1,300,1),new ChapterRules(2,300,1),new ChapterRules(3,300,1)});
        s.PrepareSelectedChapter(3);s.StartChapter();return s;
    }
    [Test] public void OrdersCoverBothLeftCountsAndNeverDuplicateOrMutateProfiles()
    {
        var d=AssetDatabase.LoadAssetAtPath<DeliveryStageData>("Assets/Sprites/Stage3/Delivery/Stage3BasicOrders.asset");
        bool one=false,two=false;
        for(int seed=0;seed<80;seed++) {
            var b=new Stage1Batch(seed,"t");Assert.IsTrue(b.InitializeNeighborhood(d.NeighborhoodProfiles(),d.addresses));
            Assert.AreEqual(3,b.Rooms.Length);Assert.AreEqual(3,b.Rooms.Distinct().Count());
            int left=b.Rooms.Count(r=>r<103);one|=left==1;two|=left==2;
            Assert.That(left,Is.InRange(1,2));Assert.IsTrue(b.Rooms.Take(left).All(r=>r<103));
            Assert.IsFalse(b.InitializeNeighborhood(d.NeighborhoodProfiles(),d.addresses));
            foreach(var id in b.OrderIds){var o=b.Delivery.ReadOrder(id);Assert.AreEqual("stage3-"+o.destinationId,o.customerId);}
        }
        Assert.IsTrue(one && two);Assert.AreEqual(3,d.orders.Length);
    }
    [Test] public void HeldEntryAndRepeatedHeldSamplesNeverScoreAndPauseFreezesGauge()
    {
        var s=Session();Assert.IsTrue(s.TryBeginStage3Tug(true));double time=s.RemainingSeconds;
        for(int i=0;i<10;i++)s.AdvanceStage3Tug(.1,true);
        Assert.AreEqual(30,s.Stage3Tug.Gauge,.001);s.AdvanceTime(20);Assert.AreEqual(time-20,s.RemainingSeconds);
        s.SetPaused(true);s.AdvanceStage3Tug(90,false);Assert.AreEqual(30,s.Stage3Tug.Gauge,.001);
        s.SetPaused(false);s.AdvanceStage3Tug(0,true);Assert.AreEqual(30,s.Stage3Tug.Gauge,.001);
        s.AdvanceStage3Tug(0,false);s.AdvanceStage3Tug(0,true);Assert.AreEqual(35,s.Stage3Tug.Gauge,.001);
    }
    [Test] public void VictoryPreservesOrdersWalletAndRejectsSecondEncounter()
    {
        var s=Session();Assert.IsTrue(s.TryBeginStage3Tug(false));
        for(int i=0;i<10;i++){s.AdvanceStage3Tug(0,false);s.AdvanceStage3Tug(0,true);}
        Assert.IsTrue(s.Stage3Tug.Won);Assert.IsFalse(s.Stage3Tug.Active);Assert.IsFalse(s.TryBeginStage3Tug(false));
        Assert.AreEqual(SessionState.Playing,s.State);Assert.AreEqual(0,s.Wallet);Assert.AreEqual(0,s.CompletedOrders);
        s.AdvanceTime(1);Assert.AreEqual(299,s.RemainingSeconds);
    }
    [Test] public void LossOverridesRevenueAndRetryCreatesNewEncounter()
    {
        var s=Session();Assert.IsTrue(s.TrySettleOrder(new OrderOutcome(s.RunId,3,"paid",100)));
        Assert.IsTrue(s.TryBeginStage3Tug(false));s.AdvanceStage3Tug(4,false);
        Assert.AreEqual(SessionState.Result,s.State);Assert.IsFalse(s.LastResult.Passed);Assert.AreEqual(100,s.LastResult.NetRevenue);
        Assert.IsFalse(s.TryForceFailure());Assert.IsTrue(s.RetryChapter(true));s.StartChapter();
        Assert.IsFalse(s.Stage3Tug.Encountered);Assert.IsTrue(s.TryBeginStage3Tug(false));
    }
    [TestCase(-1)] [TestCase(1)] public void TheftSurpriseAndRealCatchPrecedeTugInBothDirections(int direction)
    {
        var s=Session();double player=-direction;
        Assert.IsTrue(s.TryBeginStage3Encounter(0,player,-10,10));
        Assert.AreEqual(ThiefEncounterPhase.Snatching,s.Stage3Tug.Phase);Assert.IsFalse(s.Stage3Tug.Active);
        s.AdvanceStage3Encounter(.72,player,true);Assert.AreEqual(ThiefEncounterPhase.Surprised,s.Stage3Tug.Phase);
        double x=s.Stage3Tug.ThiefX;s.SetPaused(true);s.AdvanceStage3Encounter(5,player,false);
        Assert.AreEqual(x,s.Stage3Tug.ThiefX);s.SetPaused(false);
        s.AdvanceStage3Encounter(NeighborhoodTugState.SurpriseSeconds,player,true);Assert.AreEqual(ThiefEncounterPhase.Chasing,s.Stage3Tug.Phase);
        s.AdvanceStage3Encounter(1,player,true);Assert.IsFalse(s.Stage3Tug.Active);
        s.AdvanceTime(30);Assert.AreEqual(270,s.RemainingSeconds);
        s.AdvanceStage3Encounter(.01,s.Stage3Tug.ThiefX,true);Assert.IsTrue(s.Stage3Tug.IsJumping);Assert.IsFalse(s.Stage3Tug.Active);
        double height=s.Stage3Tug.JumpHeight;s.SetPaused(true);s.AdvanceStage3Encounter(1,player,false);Assert.AreEqual(height,s.Stage3Tug.JumpHeight);s.SetPaused(false);
        s.AdvanceStage3Encounter(.7,player,false);Assert.IsFalse(s.Stage3Tug.IsJumping);
        s.AdvanceStage3Encounter(.01,s.Stage3Tug.ThiefX,true);Assert.IsTrue(s.Stage3Tug.Active,"착지 후에는 실제로 잡을 수 있다");
        s.AdvanceStage3Tug(0,true);Assert.AreEqual(50,s.Stage3Tug.Gauge,"추격 중 유지한 F는 무효");
        Assert.IsFalse(s.TryBeginStage3Encounter(0,player,-10,10));
    }
    [Test] public void ThiefKeepsRoamingAcrossTheWholeMapInsteadOfStopping()
    {
        var s=Session();s.TryBeginStage3Encounter(0,-1,-12,12);s.AdvanceStage3Encounter(.72,-1,false);s.AdvanceStage3Encounter(NeighborhoodTugState.SurpriseSeconds,-1,false);
        double travelled=0,previous=s.Stage3Tug.ThiefX;int turns=0,previousDirection=s.Stage3Tug.EscapeDirection;
        for(int i=0;i<1800;i++) {
            s.AdvanceStage3Encounter(1d/60,500,false);double x=s.Stage3Tug.ThiefX;
            Assert.That(x,Is.InRange(-12d,12d));travelled+=System.Math.Abs(x-previous);previous=x;
            if(previousDirection!=s.Stage3Tug.EscapeDirection)turns++;previousDirection=s.Stage3Tug.EscapeDirection;
        }
        Assert.Greater(travelled,180);Assert.Greater(turns,5);Assert.IsFalse(s.Stage3Tug.Active);
    }
    [Test] public void RunningPursuitRequiresAnEvasionAndStillHasACatchWindow()
    {
        var s=Session();double player=-1;s.TryBeginStage3Encounter(0,player,-12,12);s.AdvanceStage3Encounter(.72,player,false);s.AdvanceStage3Encounter(NeighborhoodTugState.SurpriseSeconds,player,false);
        bool jumped=false;int frame=0;
        for(;frame<900 && !s.Stage3Tug.Active;frame++) {
            double delta=s.Stage3Tug.ThiefX-player;player+=System.Math.Sign(delta)*System.Math.Min(System.Math.Abs(delta),10d/60);
            s.AdvanceStage3Encounter(1d/60,player,false);jumped|=s.Stage3Tug.IsJumping;
        }
        Assert.IsTrue(jumped);Assert.Greater(frame,45,"직진 달리기로 즉시 잡히지 않는다");Assert.IsTrue(s.Stage3Tug.Active,"착지/선회 후 잡을 틈이 있다");
    }
    [Test] public void SlowMashingLosesButSixFreshPressesPerSecondCanWin()
    {
        foreach(int rate in new[]{3,6}) {
            var s=Session();s.TryBeginStage3Tug(false);
            for(int i=0;i<120 && s.Stage3Tug.Active;i++){s.AdvanceStage3Tug(.5/rate,false);s.AdvanceStage3Tug(.5/rate,true);}
            Assert.AreEqual(rate==6,s.Stage3Tug.Won);
        }
    }
    [Test] public void StandingPlayerNeverCatchesAThiefRunningIntoThem()
    {
        var s=Session();s.TryBeginStage3Encounter(0,-1,-12,12);
        s.AdvanceStage3Encounter(.72,-1,false);s.AdvanceStage3Encounter(NeighborhoodTugState.SurpriseSeconds,-1,false);
        for(int i=0;i<3600;i++) {
            double before=s.Stage3Tug.ThiefX;
            bool airborne=s.Stage3Tug.IsJumping;
            s.AdvanceStage3Encounter(1d/60,-1,false);
            Assert.IsFalse(s.Stage3Tug.Active,"가만히 있는 주인공에게 도둑이 스스로 잡히면 안 된다");
            if(!airborne && !s.Stage3Tug.IsJumping && s.Stage3Tug.ClimbPhase==ThiefClimbPhase.None)
                Assert.GreaterOrEqual((s.Stage3Tug.ThiefX-before)*(before+1),-.001,"지상 도주는 주인공 반대 방향");
        }
    }
    [Test] public void RandomPursuitsCanBeCaughtByFollowingAndKeepThePlayerMoving()
    {
        for(int round=0;round<20;round++) {
            var s=Session();double player=-1;s.TryBeginStage3Encounter(0,player,-12,12);
            s.AdvanceStage3Encounter(.72,player,false);s.AdvanceStage3Encounter(NeighborhoodTugState.SurpriseSeconds,player,false);
            for(int frame=0;frame<1800 && !s.Stage3Tug.Active;frame++) {
                double delta=s.Stage3Tug.ThiefX-player;
                player+=System.Math.Sign(delta)*System.Math.Min(System.Math.Abs(delta),10d/60);
                s.AdvanceStage3Encounter(1d/60,player,false);
            }
            Assert.IsTrue(s.Stage3Tug.Active,"무작위 도주에도 추격하여 잡을 기회가 있어야 한다: "+round);
        }
    }
    [Test] public void NewRoundsChooseDifferentRoutes()
    {
        var paths=new System.Collections.Generic.HashSet<string>();
        for(int run=0;run<4;run++) {
            var s=Session();s.TryBeginStage3Encounter(0,-1,-12,12);s.AdvanceStage3Encounter(.72,-1,false);s.AdvanceStage3Encounter(NeighborhoodTugState.SurpriseSeconds,-1,false);
            string path="";for(int i=0;i<30;i++){s.AdvanceStage3Encounter(.1,500,false);path+=System.Math.Round(s.Stage3Tug.ThiefX,2)+",";}paths.Add(path);
        }
        Assert.Greater(paths.Count,1);
    }
    [TestCase(ThiefClimbKind.Pole)] [TestCase(ThiefClimbKind.Wall)]
    public void RegisteredTerrainClimbHoldsForTwoSecondsAndPauses(ThiefClimbKind kind)
    {
        var s=Session();Assert.IsTrue(s.ConfigureStage3Climbs(new[]{new ThiefClimbSpot(0,1.8,kind)}));
        s.TryBeginStage3Encounter(0,-1,-12,12);s.AdvanceStage3Encounter(.72,-1,false);s.AdvanceStage3Encounter(NeighborhoodTugState.SurpriseSeconds,-1,false);
        s.AdvanceStage3Encounter(.01,s.Stage3Tug.ThiefX,false);s.AdvanceStage3Encounter(.7,500,false);
        for(int i=0;i<6000 && s.Stage3Tug.ClimbPhase!=ThiefClimbPhase.Holding;i++)s.AdvanceStage3Encounter(.02,500,false);
        Assert.AreEqual(ThiefClimbPhase.Holding,s.Stage3Tug.ClimbPhase);Assert.AreEqual(kind,s.Stage3Tug.ClimbKind);
        Assert.AreEqual(0,s.Stage3Tug.ThiefX,.001);Assert.AreEqual(1.8,s.Stage3Tug.JumpHeight,.001);
        s.SetPaused(true);s.AdvanceStage3Encounter(9,0,true);Assert.AreEqual(0,s.Stage3Tug.ClimbSeconds);s.SetPaused(false);
        s.AdvanceStage3Encounter(1.99,0,true);Assert.AreEqual(ThiefClimbPhase.Holding,s.Stage3Tug.ClimbPhase);Assert.IsFalse(s.Stage3Tug.Active);
        s.AdvanceStage3Encounter(.02,0,true);Assert.AreEqual(ThiefClimbPhase.Descending,s.Stage3Tug.ClimbPhase);
        s.AdvanceStage3Encounter(kind==ThiefClimbKind.Wall ? .8 : .55,0,true);Assert.AreEqual(0,s.Stage3Tug.JumpHeight,.001);
        Assert.IsFalse(s.Stage3Tug.Active,"착지만으로 정지 플레이어에게 잡히지 않는다");
        s.AdvanceStage3Encounter(.01,s.Stage3Tug.ThiefX-1,true);
        s.AdvanceStage3Encounter(.01,s.Stage3Tug.ThiefX,true);Assert.IsTrue(s.Stage3Tug.Active);
    }
    [TestCase(-8,-1)] [TestCase(8,1)] public void WinnerRunsToNearestMapEdgeAndPauseFreezesExit(double start,int direction)
    {
        var s=Session();double player=-1;s.TryBeginStage3Encounter(0,player,-12,12);s.AdvanceStage3Encounter(.72,player,false);s.AdvanceStage3Encounter(NeighborhoodTugState.SurpriseSeconds,player,false);
        // 반응 길이가 달라져도 지도 끝의 자동 공중 회피를 강제로 건너뛰지 않고 실제 추격으로 승리를 준비한다.
        for(int i=0;i<1800 && !s.Stage3Tug.Active;i++) {
            double delta=s.Stage3Tug.ThiefX-player;player+=System.Math.Sign(delta)*System.Math.Min(System.Math.Abs(delta),10d/60);
            s.AdvanceStage3Encounter(1d/60,player,false);
        }
        Assert.IsTrue(s.Stage3Tug.Active);for(int i=0;i<10;i++){s.AdvanceStage3Tug(0,false);s.AdvanceStage3Tug(0,true);}
        Assert.IsTrue(s.BeginStage3Exit(start));Assert.AreEqual(direction,s.Stage3Tug.ExitDirection);
        s.SetPaused(true);s.AdvanceStage3Exit(5);Assert.AreEqual(start,s.Stage3Tug.ThiefX);s.SetPaused(false);
        s.AdvanceTime(1);Assert.AreEqual(299,s.RemainingSeconds,"퇴장 중 배달은 재개된다");
        s.AdvanceStage3Exit(1);Assert.IsFalse(s.Stage3Tug.IsExiting);Assert.That(s.Stage3Tug.ThiefX*direction,Is.GreaterThan(12));
        Assert.IsFalse(s.BeginStage3Exit(start),"퇴장이 끝나도 같은 도둑을 다시 시작하지 않는다");
    }
    [Test] public void WallLaunchesUseBothDirectionsAndWaitingUnderWallDoesNotCatch()
    {
        var directions=new System.Collections.Generic.HashSet<int>();
        for(int round=0;round<32;round++) {
            var s=Session();s.ConfigureStage3Climbs(new[]{new ThiefClimbSpot(0,1.8,ThiefClimbKind.Wall)});
            s.TryBeginStage3Encounter(0,-1,-12,12);s.AdvanceStage3Encounter(.72,-1,false);s.AdvanceStage3Encounter(NeighborhoodTugState.SurpriseSeconds,-1,false);
            s.AdvanceStage3Encounter(.01,s.Stage3Tug.ThiefX,false);s.AdvanceStage3Encounter(.7,500,false);
            for(int i=0;i<6000 && s.Stage3Tug.ClimbPhase!=ThiefClimbPhase.Holding;i++)s.AdvanceStage3Encounter(.02,500,false);
            Assert.AreEqual(ThiefClimbPhase.Holding,s.Stage3Tug.ClimbPhase);s.AdvanceStage3Encounter(2.01,0,false);
            Assert.IsTrue(s.Stage3Tug.IsJumping);directions.Add(s.Stage3Tug.EscapeDirection);
            s.AdvanceStage3Encounter(.4,0,false);Assert.IsTrue(s.Stage3Tug.IsJumping);Assert.Greater(System.Math.Abs(s.Stage3Tug.ThiefX),2);
            s.SetPaused(true);double x=s.Stage3Tug.ThiefX;s.AdvanceStage3Encounter(5,0,true);Assert.AreEqual(x,s.Stage3Tug.ThiefX);s.SetPaused(false);
            s.AdvanceStage3Encounter(.41,0,false);s.AdvanceStage3Encounter(.01,0,true);
            Assert.IsFalse(s.Stage3Tug.Active,"원래 담벽 아래에서 기다리기만 하면 잡히지 않는다");Assert.Greater(System.Math.Abs(s.Stage3Tug.ThiefX),4);
        }
        Assert.AreEqual(2,directions.Count);
    }
}
