using System;
using System.Collections;
using System.Linq;
using CookAndRun.Progression;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class LaterStageClearTests
{
    [SetUp] public void Save() => TutorialTestActions.BeginSavedProfile(nameof(LaterStageClearTests));
    [TearDown] public void Restore() => TutorialTestActions.EndSavedProfile(nameof(LaterStageClearTests));
    [UnityTearDown] public IEnumerator Leave() { if (Application.isPlaying) yield return new ExitPlayMode(); }

    [UnityTest]
    public IEnumerator ParkTwoSuccessesRequireThirdSettlementAndCaptureBeforeEnding()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        foreach(var frame in StudioTestSteps.Frames(Journey()))yield return frame;
        yield return new ExitPlayMode();
    }
    static IEnumerator Journey()
    {
        yield return SceneManager.LoadSceneAsync("Stage_Select");
        yield return Until(()=>GameFlowController.Instance!=null && !GameplayLoadingBridge.IsSceneLoading && !GameplayLoadingBridge.IsTransitionActive);
        var flow=GameFlowController.Instance;
        Assert.IsTrue(flow.TrySelectStage(4));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions && Stage1Run.Instance?.Batch?.OrderIds.Length==3);
        Assert.AreEqual("Stage4_Delivery",Stage1Run.Instance.DeliveryScene);
        int token=flow.Session.RunId,ended=0;
        long wallet=flow.Session.Wallet+4000;
        flow.ChapterEnded+=result=>ended++;
        Assert.IsTrue(flow.LoadGameplayScene("Stage4_Delivery"));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage4_Delivery" && flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        // A 경계 검증: B의 주문/인상착의/봉투 판정은 Stage4RivalEventsTests가 실제 화면에서 별도로 검증한다.
        for(int i=0;i<3;i++) {
            Assert.IsTrue(flow.TrySettleStage1Order(new OrderOutcome(token,4,"park-clear-"+i,0,i==2?new[]{new OrderViolation("FOOD",100)}:null)));
            flow.PublishStage1Settlement();
            if(i<2){Assert.IsNull(flow.Session.LastResult);Assert.IsFalse(flow.Session.Stage4AwaitingCourierCapture);Assert.IsFalse(flow.TryClearStage4());}
        }
        Assert.AreEqual(2,flow.Session.AccurateOrders);
        Assert.IsTrue(flow.Session.Stage4AwaitingCourierCapture);
        Assert.IsNull(flow.Session.LastResult);Assert.AreEqual(0,ended);
        Assert.IsFalse(flow.IsEndingPending);Assert.IsFalse(flow.TryClearStage4());
        Assert.IsFalse(flow.TryBindStage4Courier(token-1));
        Assert.IsTrue(flow.TryBeginStage4CourierChase(token,0,0,-100,100));
        Assert.IsTrue(flow.TryBindStage4Courier(token));
        Assert.IsTrue(flow.TryClearStage4());
        Assert.IsFalse(flow.TryClearStage4());
        Assert.IsTrue(flow.Session.LastResult.Passed);Assert.AreEqual(3,flow.Session.LastResult.CompletedOrders);
        Assert.AreEqual(4000,flow.Session.LastResult.ClearBonus);
        Assert.AreEqual(0,ended);Assert.IsTrue(flow.IsStage4EndingPending);
        Assert.IsFalse(flow.IsStageClearPending);Assert.IsFalse(flow.ConfirmStageClear(token));
        Assert.IsFalse(flow.CompleteStage4Ending(token-1));
        yield return Until(()=>GameObject.Find("Stage4EndingCanvas")!=null);
        Assert.IsFalse(Stage1Run.Instance.hud.resultPanel.activeInHierarchy);
        var ending=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(c=>c.GetType().Name=="Stage4Ending");
        ending.GetType().GetMethod("Skip").Invoke(ending,null);
        yield return Until(()=>!flow.IsEndingPending && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsFalse(flow.CompleteStage4Ending(token));Assert.AreEqual(1,ended);
        Assert.IsTrue(flow.IsStageClearPending);Assert.AreEqual(wallet,flow.Session.Wallet);
        yield return Until(()=>Stage1Run.Instance.hud.resultPanel.activeInHierarchy);
        Assert.IsFalse(flow.ConfirmStageClear(token-1));
        Stage1Run.Instance.hud.menu.onClick.Invoke();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !GameplayLoadingBridge.IsSceneLoading && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsTrue(flow.IsStageCleared(4));Assert.IsFalse(flow.HasRun);Assert.IsFalse(flow.IsEndingPending);
        Assert.AreEqual(1,ended);Assert.AreEqual(wallet,flow.Session.Wallet);
    }
    static IEnumerator Until(Func<bool> ready)
    {
        float deadline=Time.realtimeSinceStartup+45;
        while(!ready() && Time.realtimeSinceStartup<deadline) {
            var opening=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(c=>c.GetType().Name=="Stage3Opening");
            opening?.GetType().GetMethod("Skip").Invoke(opening,null);
            yield return null;
        }
        Assert.IsTrue(ready(),"공원 오프닝/결산 연결 대기 초과");
    }
}
