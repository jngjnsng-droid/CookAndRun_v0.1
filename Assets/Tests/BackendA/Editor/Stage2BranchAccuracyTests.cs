using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class Stage2BranchAccuracyTests
{

    static GameSession Session(int stage,long target=30000)=>new GameSession(0,true,
        Enumerable.Range(1,stage).Select(n=>new ChapterRules(n,180,target,0,3)).ToArray());
    [TestCase(1)][TestCase(2)]public void ThreeAccurateOrdersPassRegardlessOfLegacyRevenue(int stage)
    {
        var s=Session(stage,99999);Assert.IsTrue(s.StartSelectedChapter(stage));
        for(int i=0;i<3;i++) {
            var order=new OrderOutcome(s.RunId,stage,"correct-"+i,8000);
            Assert.IsTrue(s.TrySettleOrder(order));Assert.IsFalse(s.TrySettleOrder(order));
            if(i<2)Assert.IsFalse(s.TryFinishEarly());
        }
        Assert.IsTrue(s.TryFinishEarly());Assert.IsTrue(s.LastResult.Passed);
        Assert.AreEqual(3,s.AccurateOrders);Assert.AreEqual(24000,s.Wallet);Assert.IsFalse(s.TryFinishEarly());
    }
    [Test]public void IncorrectOrderCannotBeOffsetByRevenueOrLaterSuccess(
        [Values(1,2)]int stage,[Values("FOOD","REQUEST","CASH","ZERO_PENALTY","CHANGE_LOSS","TIME_PENALTY")]string kind)
    {
        foreach(int position in new[]{0,1,2}) {
            var s=Session(stage,1);s.StartSelectedChapter(stage);
            for(int i=0;i<3;i++) {
                bool wrong=i==position;
                var violations=wrong && kind!="CHANGE_LOSS" && kind!="TIME_PENALTY"
                    ?new[]{new OrderViolation(kind,kind=="FOOD"?100:kind=="ZERO_PENALTY"?0:30)}:null;
                var order=new OrderOutcome(s.RunId,stage,"order-"+i,10000,violations,
                    wrong && kind=="CHANGE_LOSS"?1000:0,wrong && kind=="TIME_PENALTY"?1:0);
                Assert.IsTrue(s.TrySettleOrder(order));Assert.IsFalse(s.TrySettleOrder(order));
                if(i<2)Assert.IsFalse(s.TryFinishEarly());
            }
            Assert.IsTrue(s.TryFinishEarly());Assert.IsFalse(s.LastResult.Passed,$"{kind}, 주문 {position+1}");
            Assert.AreEqual(3,s.CompletedOrders);Assert.AreEqual(2,s.AccurateOrders);
            long wallet=s.Wallet;int token=s.RunId;Assert.IsTrue(s.RetryChapter(true));
            Assert.AreNotEqual(token,s.RunId);Assert.AreEqual(wallet,s.Wallet);
            Assert.AreEqual(0,s.CompletedOrders);Assert.AreEqual(0,s.AccurateOrders);Assert.IsNull(s.LastResult);
        }
    }
    [TestCase(1)][TestCase(2)]public void TimeoutWithTwoHighValueOrdersStillFails(int stage)
    {
        var s=Session(stage);s.StartSelectedChapter(stage);
        for(int i=0;i<2;i++)s.TrySettleOrder(new OrderOutcome(s.RunId,stage,"high-"+i,50000));
        Assert.IsFalse(s.TryFinishEarly());s.AdvanceTime(180);Assert.IsFalse(s.LastResult.Passed);
    }
    [Test]public void DetectionOverridesThreeCorrectOrders()
    {
        var s=Session(2);s.StartSelectedChapter(2);
        for(int i=0;i<3;i++)s.TrySettleOrder(new OrderOutcome(s.RunId,2,"correct-"+i,10000));
        Assert.IsTrue(s.TryFailChapter("선생님에게 들켰어요!"));Assert.IsFalse(s.LastResult.Passed);
    }
    [Test]public void LegacyRevenueRulesAndTutorialRemainUnchanged()
    {
        var s=new GameSession(0,true,new[]{new ChapterRules(1,180,20000,50)});s.StartChapter();
        s.TrySettleOrder(new OrderOutcome(s.RunId,1,"correct",15000));
        s.TrySettleOrder(new OrderOutcome(s.RunId,1,"discounted",15000,new[]{new OrderViolation("REQUEST",30)}));
        Assert.IsTrue(s.TryFinishEarly());Assert.IsTrue(s.LastResult.Passed);Assert.AreEqual(0,s.LastResult.CompletedOrderTarget);
        var tutorial=new GameSession(0,true,new[]{new ChapterRules(0,0,0)});tutorial.StartSelectedChapter(0);
        Assert.IsFalse(tutorial.TryFinishEarly());Assert.IsNull(tutorial.LastResult);
        Assert.Throws<ArgumentOutOfRangeException>(()=>new ChapterRules(1,180,1,0,-1));
    }

    [SetUp]public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(Stage2BranchAccuracyTests));
    [TearDown]public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(Stage2BranchAccuracyTests));
    [UnityTearDown]public IEnumerator Stop(){GameplayLoadingBridge.SceneLoader=null;if(Application.isPlaying)yield return new ExitPlayMode();}
    [UnityTest]public IEnumerator ApartmentWrongLastBagFailsAndCanRetry(){Prepare();yield return new EnterPlayMode();yield return Run(1);yield return new ExitPlayMode();}
    [UnityTest]public IEnumerator SchoolWrongLastBagFailsAndCanRetry(){Prepare();yield return new EnterPlayMode();yield return Run(2);yield return new ExitPlayMode();}
    static void Prepare()=>EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    static IEnumerator Run(int stage)
    {
        GameplayLoadingBridge.SceneLoader=Load;
        yield return Load("Stage"+stage+"_Delivery");
        yield return Until(()=>Stage1Run.Instance?.Batch!=null && Object.FindFirstObjectByType<Stage1DeliveryController>()!=null);
        var run=Stage1Run.Instance;var flow=GameFlowController.Instance;
        if(stage==2) {
            var school=Object.FindFirstObjectByType<SchoolDeliveryController>();
            yield return Until(()=>school.BriefingOpen);school.ConfirmBriefing();school.enabled=false;
        }
        yield return Until(()=>flow.CanAcceptActions);
        int token=run.AttemptToken,ended=0;flow.ChapterEnded+=_=>ended++;
        for(int i=0;i<3;i++) {
            var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);var meal=order.expected;
            if(i==2) {
                // 실제 조리 가능한 버거에 토마토 하나를 더 넣는다. 음식 수량과 버거 목록은 일치해야 한다.
                var burger=meal.burgers[0];burger.ingredients.Add(new Amount("tomato","토마토",1));
            }
            string bag="accuracy-"+i;
            Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id=bag,contents=meal},token),$"Stage{stage} 주문 {i+1}: 유효한 조리 봉투 수신");
            Assert.IsTrue(run.Batch.Delivery.TryDeliverAccepted(order.orderId,bag,order.required,run.Batch.Delivery.Revision,true,
                r=>run.Settle(r,run.Batch.Rooms[i],token),null,out var result,out var reason,
                order.payment==DeliveryPayment.Cash?(int?)(order.cashReceived-order.displayPrice):null),reason);
            Assert.AreEqual(i<2,result.Success);flow.PublishStage1Settlement();
            if(i<2){Assert.IsFalse(run.Ended);Assert.IsNull(flow.Session.LastResult);}
        }
        Assert.AreEqual(3,flow.Session.CompletedOrders);Assert.AreEqual(2,flow.Session.AccurateOrders);
        Assert.IsFalse(flow.Session.LastResult.Passed);Assert.IsTrue(run.Ended);Assert.AreEqual(1,ended);
        Assert.IsFalse(flow.IsEndingPending);Assert.IsFalse(stage==2?flow.CompleteStage2Ending(token):flow.CompleteStage1Ending(token));
        Assert.IsFalse(flow.IsStageCleared(stage));Assert.IsFalse(flow.CanAcceptActions);
        flow.PublishStage1Settlement();Assert.AreEqual(1,ended,"중복 마감 이벤트 금지");
        yield return Until(()=>GameObject.Find("FailureReason")?.GetComponent<Text>()?.text.Contains("성공 2 / 3건")==true);
        Assert.IsTrue(GameplayLoadingBridge.IsStageFailure);
        Assert.IsNull(GameObject.Find("Stage"+stage+"EndingCanvas"));
        long wallet=flow.Session.Wallet;run.Retry();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
        Assert.AreNotEqual(token,run.AttemptToken);Assert.AreEqual(wallet,flow.Session.Wallet);
        Assert.AreEqual(0,flow.Session.CompletedOrders);Assert.AreEqual(0,flow.Session.AccurateOrders);
        Assert.IsNull(flow.Session.LastResult);Assert.IsFalse(run.Ended);Assert.IsFalse(flow.IsStageCleared(stage));
        GameplayLoadingBridge.SceneLoader=null;
    }
    static IEnumerator Load(string name){var op=SceneManager.LoadSceneAsync(name);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> ready)
    {
        float end=Time.realtimeSinceStartup+60;
        while(!ready() && Time.realtimeSinceStartup<end){TutorialTestActions.ClickBriefingIfVisible();yield return null;}
        Assert.IsTrue(ready(),"오배달 결과/재도전 준비 시간 초과");
    }
}
