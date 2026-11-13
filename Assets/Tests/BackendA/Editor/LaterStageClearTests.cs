using System;
using System.Collections;
using System.Linq;
using CookAndRun.Progression;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Flow=CookAndRun.Progression.GameFlowController;

public sealed class LaterStageClearTests
{
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(LaterStageClearTests),63);
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(LaterStageClearTests));
    [UnityTest] public IEnumerator StagesThreeThroughFiveFadeToOneOrderResult()
    {
        yield return new EnterPlayMode();
        for(int stage=3;stage<=5;stage++)
        {
            yield return SceneManager.LoadSceneAsync("Stage"+stage+"_Start");
            yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && !GameplayLoadingBridge.IsTransitionActive && !Flow.Instance.IsSwitchingScene);
            if(stage==3)
            {
                var opening=GameObject.Find("Stage3Opening").GetComponents<MonoBehaviour>().Single(c=>c.GetType().Name=="Stage3Opening");
                opening.GetType().GetMethod("Skip").Invoke(opening,null);
            }
            yield return Until(()=>Flow.Instance.CanAcceptActions && Stage1Run.Instance.Batch!=null);
            var flow=Flow.Instance;int token=flow.Session.RunId,ended=0;
            flow.ChapterEnded+=r=>ended++;
            Assert.AreEqual(stage,flow.Session.ChapterNumber);
            Assert.IsTrue(flow.TrySettleStage1Order(new OrderOutcome(token,stage,"single",0)));
            flow.PublishStage1Settlement();
            Assert.IsTrue(flow.IsGenericEndingPending);Assert.IsFalse(flow.CanAcceptActions);
            Assert.IsFalse(flow.CompleteGenericEnding(token-1));
            Assert.IsFalse(Stage1Run.Instance.NextBatch());
            yield return Until(()=>GameplayLoadingBridge.IsTransitionActive);
            var overlay=GameObject.Find("LoadingCanvas").GetComponent<CanvasGroup>();
            yield return Until(()=>overlay.alpha>.1f && overlay.alpha<.9f);
            Assert.IsTrue(flow.IsGenericEndingPending);Assert.AreEqual(0,ended);
            yield return Until(()=>flow.Session.LastResult!=null);
            Assert.Greater(overlay.alpha,.95f);Assert.AreEqual(1,ended);
            Assert.IsTrue(flow.Session.LastResult.Passed);Assert.AreEqual(1,flow.Session.CompletedOrders);
            Assert.IsFalse(flow.CompleteGenericEnding(token));
            yield return Until(()=>overlay.alpha>.1f && overlay.alpha<.9f);
            Assert.IsTrue(GameplayLoadingBridge.IsTransitionActive);
            yield return Until(()=>!GameplayLoadingBridge.IsTransitionActive);
            Assert.AreEqual(0,overlay.alpha);Assert.IsFalse(overlay.blocksRaycasts);
            Assert.IsTrue(flow.ReturnToStageSelection());
            yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        }
        yield return new ExitPlayMode();
    }
    static IEnumerator Until(Func<bool> condition)
    {
        float end=Time.realtimeSinceStartup+60;
        while(!condition() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(condition(),"스테이지/페이드 대기 시간 초과");
    }
}
