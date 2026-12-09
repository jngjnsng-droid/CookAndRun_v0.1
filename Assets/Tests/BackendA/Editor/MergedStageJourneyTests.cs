using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Flow = CookAndRun.Progression.GameFlowController;
using Object = UnityEngine.Object;

public sealed class MergedStageJourneyTests
{
    [Test] public void GameplaySettingsRequireThreeSettlementsAndTwoSuccessesExceptFinal()
    {
        var settings=ScriptableObject.CreateInstance<ProgressionSettings>();
        try
        {
            foreach(var rule in settings.BuildRules())
            {
                Assert.AreEqual(3,rule.CompletedOrderTarget);
                Assert.AreEqual(rule.ChapterNumber==5?3:2,rule.RequiredAccurateOrders);
            }
        }
        finally { Object.DestroyImmediate(settings); }
    }
    [SetUp] public void Save() => TutorialTestActions.BeginSavedProfile(nameof(MergedStageJourneyTests), 15);
    [UnityTearDown] public IEnumerator StopPlay() { if(Application.isPlaying)yield return new ExitPlayMode(); }
    [TearDown] public void Restore() => TutorialTestActions.EndSavedProfile(nameof(MergedStageJourneyTests));

    [TestCase(1)] [TestCase(2)] [TestCase(3)]
    public void ThreeAccurateOrdersPassAndDuplicateDoesNotCount(int stage)
    {
        var session = new GameSession(0, true, Enumerable.Range(1,stage).Select(n=>new ChapterRules(n,180,45000,80,3)).ToArray());
        session.StartSelectedChapter(stage);
        for(int i=0;i<3;i++)
        {
            var order=new OrderOutcome(session.RunId,stage,"order-"+i,8000);
            Assert.IsTrue(session.TrySettleOrder(order));
            Assert.IsFalse(session.TrySettleOrder(order));
            if(i<2)Assert.IsFalse(session.TryFinishEarly());
        }
        Assert.IsTrue(session.TryFinishEarly());
        Assert.IsTrue(session.LastResult.Passed);
        Assert.AreEqual(3,session.LastResult.CompletedOrders);
        Assert.AreEqual(3,session.LastResult.AccurateOrders);Assert.AreEqual(24000,session.Wallet);
    }
    [TestCase(1)] [TestCase(2)] [TestCase(3)]
    public void AnyIncorrectOrderFailsAfterThreeSettlementsAndRetryResetsCounts(int stage)
    {
        foreach(int position in new[]{0,1,2})foreach(string kind in new[]{"FOOD","REQUEST","CASH","ZERO_PENALTY","CHANGE_LOSS","TIME_PENALTY"}) {
            var session=new GameSession(0,true,Enumerable.Range(1,stage).Select(n=>new ChapterRules(n,180,1,0,3)).ToArray());
            Assert.IsTrue(session.StartSelectedChapter(stage));
            for(int i=0;i<3;i++) {
                bool wrong=i==position;
                var violations=wrong && kind!="CHANGE_LOSS" && kind!="TIME_PENALTY"
                    ?new[]{new OrderViolation(kind,kind=="FOOD"?100:kind=="ZERO_PENALTY"?0:30)}:null;
                var outcome=new OrderOutcome(session.RunId,stage,"order-"+i,10000,violations,
                    wrong && kind=="CHANGE_LOSS"?1000:0,wrong && kind=="TIME_PENALTY"?1:0);
                Assert.IsTrue(session.TrySettleOrder(outcome));Assert.IsFalse(session.TrySettleOrder(outcome));
                if(i<2)Assert.IsFalse(session.TryFinishEarly());
            }
            Assert.IsTrue(session.TryFinishEarly());Assert.IsFalse(session.LastResult.Passed,$"{stage}: {kind}, 주문 {position+1}");
            Assert.AreEqual(3,session.LastResult.CompletedOrders);Assert.AreEqual(2,session.LastResult.AccurateOrders);
            Assert.IsFalse(session.TryFinishEarly());long wallet=session.Wallet;int token=session.RunId;
            Assert.IsTrue(session.RetryChapter(true));Assert.AreNotEqual(token,session.RunId);Assert.AreEqual(wallet,session.Wallet);
            Assert.AreEqual(0,session.CompletedOrders);Assert.AreEqual(0,session.AccurateOrders);Assert.IsNull(session.LastResult);
        }
    }
    [TestCase(1)] [TestCase(2)] [TestCase(3)]
    public void TimeoutBeforeThirdOrderFailsEvenAboveOldRevenueTarget(int stage)
    {
        var session=new GameSession(0,true,Enumerable.Range(1,stage).Select(n=>new ChapterRules(n,180,20000,0,3)).ToArray());
        session.StartSelectedChapter(stage);
        session.TrySettleOrder(new OrderOutcome(session.RunId,stage,"one",100000));
        session.AdvanceTime(180);
        Assert.IsFalse(session.LastResult.Passed);
    }
    [Test]public void RevenueAndAccuracyRulesWithoutOrderTargetRemainUnchanged()
    {
        var session=new GameSession(0,true,new[]{new ChapterRules(1,180,20000,50)});
        session.StartSelectedChapter(1);
        session.TrySettleOrder(new OrderOutcome(session.RunId,1,"correct",15000));
        session.TrySettleOrder(new OrderOutcome(session.RunId,1,"discounted",15000,new[]{new OrderViolation("REQUEST",30)}));
        Assert.IsTrue(session.TryFinishEarly());Assert.IsTrue(session.LastResult.Passed);
        Assert.AreEqual(0,session.LastResult.CompletedOrderTarget);Assert.AreEqual(50,session.LastResult.AccuracyPercent);
        Assert.AreEqual(25500,session.Wallet);
    }
    [Test] public void ForcedSchoolOrTheftFailureOverridesCount()
    {
        const int stage=3;
        var session=new GameSession(0,true,Enumerable.Range(1,3).Select(n=>new ChapterRules(n,180,0,0,3)).ToArray());
        session.StartSelectedChapter(stage);
        for(int i=0;i<3;i++)session.TrySettleOrder(new OrderOutcome(session.RunId,3,"o"+i,100));
        Assert.IsTrue(session.TryForceFailure());
        Assert.IsFalse(session.LastResult.Passed);
    }
    [UnityTest] public IEnumerator ApartmentThreeOrdersClearThenEnding() {yield return new EnterPlayMode();yield return Journey(1);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator SchoolOpeningThreeOrdersClearThenEnding() {yield return new EnterPlayMode();yield return Journey(2);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator NeighborhoodOpeningThreeOrdersClearThenEnding() {yield return new EnterPlayMode();yield return Journey(3);yield return new ExitPlayMode();}

    static IEnumerator Journey(int stage)
    {
        Debug.Log("Merged journey start: "+stage);
        yield return SceneManager.LoadSceneAsync(stage==1?"Stage1_Delivery":"Stage"+stage+"_Start");
        if(stage>1)
        {
            yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
            var type=CinematicType("Stage"+stage+"Opening");
            yield return Until(()=>Object.FindFirstObjectByType(type)!=null);
            type.GetMethod("Skip").Invoke(Object.FindFirstObjectByType(type),null);
            if(stage==2)
            {
                yield return Until(()=>Object.FindFirstObjectByType<SchoolCookingBriefing>()?.IsVisible==true);
                Object.FindFirstObjectByType<SchoolCookingBriefing>().Confirm();
            }
        }
        yield return Until(()=>Stage1Run.Instance?.Batch!=null && Flow.Instance.CanAcceptActions);
        Debug.Log("Merged opening complete: "+stage);
        var run=Stage1Run.Instance;var flow=Flow.Instance;int token=run.AttemptToken;
        Assert.AreEqual(stage,run.StageNumber);Assert.AreEqual(stage,flow.Session.ChapterNumber);
        Assert.AreEqual("Stage"+stage+"_Delivery",run.DeliveryScene);
        Assert.AreEqual(stage==2,run.IsSchool);Assert.AreEqual(stage==3,run.stageData!=null);
        Assert.AreEqual(3,run.Batch.OrderIds.Length,"오프닝 후 첫 주문 묶음");
        Assert.IsTrue(flow.IsStageUnlocked(4),"3번 클리어 기록이 있으면 4번 오프닝으로 진입한다.");Assert.IsTrue(flow.IsStageUnlocked(5));
        if(stage>1)
        {
            Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
            yield return Until(()=>SceneManager.GetActiveScene().name==run.DeliveryScene && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        }
        if(stage==2) { var school=Object.FindFirstObjectByType<SchoolDeliveryController>(); yield return Until(()=>school.BriefingOpen); school.ConfirmBriefing(); school.enabled=false; }
        yield return Until(()=>flow.CanAcceptActions);
        int ended=0;flow.ChapterEnded+=r=>ended++;
        for(int i=0;i<3;i++)
        {
            var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);
            string bag="merged-bag-"+i;
            Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id=bag,contents=order.expected},token));
            Assert.IsTrue(run.Batch.Delivery.TryDeliverAccepted(order.orderId,bag,order.required,
                run.Batch.Delivery.Revision,true,r=>run.Settle(r,run.Batch.Rooms[i],token),null,out var result,out var reason,order.payment==DeliveryPayment.Cash?(int?)(order.cashReceived-order.displayPrice):null),reason);
            flow.PublishStage1Settlement();
            Assert.IsFalse(flow.IsEndingPending,"확인 전 엔딩 금지");
            Assert.AreEqual(i==2,flow.IsStageClearPending);
        }
        Debug.Log("Merged three orders complete: "+stage);
        yield return null;
        Assert.AreEqual("3건 모두 성공",run.hud.targetValue.text);
        StringAssert.Contains("3건 모두 성공!",run.hud.resultText.text);
        long wallet=flow.Session.Wallet;
        flow.PublishStage1Settlement();Assert.AreEqual(1,ended);
        Assert.IsTrue(flow.Session.LastResult.Passed);Assert.IsFalse(flow.CanAcceptActions);
        yield return null;yield return null;
        Assert.IsTrue(run.hud.resultPanel.activeSelf);
        Assert.AreSame(run.hud.passed,run.hud.resultImage.sprite);
        Assert.IsFalse(run.hud.clear.gameObject.activeSelf);
        Assert.IsFalse(flow.ConfirmStageClear(token-1));
        Assert.IsTrue(flow.ConfirmStageClear(token));Assert.IsFalse(flow.ConfirmStageClear(token));
        var ending=CinematicType("Stage"+stage+"Ending");
        yield return Until(()=>GameObject.Find("Stage"+stage+"EndingCanvas")!=null);
        Debug.Log("Merged ending skip: "+stage);
        ending.GetMethod("Skip").Invoke(Object.FindFirstObjectByType(ending),null);
        bool observedReturn=false;float returnDeadline=Time.realtimeSinceStartup+35;
        while(SceneManager.GetActiveScene().name!="Stage_Select" || flow.IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive)
        {
            Assert.Less(Time.realtimeSinceStartup,returnDeadline);
            if(flow.IsReturningFromEnding)
            {
                observedReturn=true;
                var loading=GameObject.Find("LoadingCanvas");Assert.IsNotNull(loading);
                if(SceneManager.GetActiveScene().name!="Stage_Select")Assert.AreEqual(1,loading.GetComponent<CanvasGroup>().alpha,.001f,"주방은 검정 아래에 유지");
                Assert.AreEqual(0,loading.transform.Find("LoadingCharacter").GetComponent<Image>().color.a);
                Assert.IsFalse(loading.transform.Find("LoadingStatus").gameObject.activeSelf,"엔딩 복귀에는 로딩 문구 없음");
            }
            yield return null;
        }
        Assert.IsTrue(observedReturn);
        Assert.AreEqual(1,ended);Assert.AreEqual(wallet,flow.Session.Wallet);
        Assert.IsTrue(flow.IsStageCleared(stage));Assert.IsFalse(flow.IsEndingPending);
        Assert.IsTrue(flow.IsStageUnlocked(4),"3번 클리어 기록이 있으면 4번 오프닝으로 진입한다.");Assert.IsTrue(flow.IsStageUnlocked(5));
    }
    static Type CinematicType(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Opening."+name)).First(t=>t!=null);
    static IEnumerator Until(Func<bool> ready)
    {
        float deadline=Time.realtimeSinceStartup+35;
        while(!ready() && Time.realtimeSinceStartup<deadline){TutorialTestActions.ClickBriefingIfVisible();yield return null;}
        Assert.IsTrue(ready(),"통합 흐름 대기 시간 초과: "+SceneManager.GetActiveScene().name);
    }
}
