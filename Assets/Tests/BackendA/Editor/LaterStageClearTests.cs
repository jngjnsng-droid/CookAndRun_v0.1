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
    [UnityTest] public IEnumerator StageFourFadesToOneOrderResult()
    {
        yield return new EnterPlayMode();
        // 5번은 독립 대결 오프닝 미리보기로 전환되어 Stage5OpeningTests에서 검증한다.
        foreach(int stage in new[]{4})
        {
            yield return SceneManager.LoadSceneAsync("Stage"+stage+"_Start");
            yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && !GameplayLoadingBridge.IsTransitionActive && !Flow.Instance.IsSwitchingScene);
            yield return Until(()=>Flow.Instance.CanAcceptActions && Stage1Run.Instance.Batch!=null);
            var flow=Flow.Instance;int token=flow.Session.RunId,ended=0;
            flow.ChapterEnded+=r=>ended++;
            Assert.AreEqual(stage,flow.Session.ChapterNumber);
            Assert.IsTrue(flow.TrySettleStage1Order(new OrderOutcome(token,stage,"single",0)));
            flow.PublishStage1Settlement();
            Assert.IsTrue(flow.IsGenericEndingPending);Assert.IsFalse(flow.CanAcceptActions);
            Assert.IsFalse(flow.CompleteGenericEnding(token-1));
            Assert.IsFalse(Stage1Run.Instance.NextBatch());
            // 4번은 전용 공원/대표실 엔딩을 거친 뒤 같은 결과 페이드로 연결한다.
            var endingType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Opening.Stage4Ending")).First(t=>t!=null);
            yield return Until(()=>UnityEngine.Object.FindFirstObjectByType(endingType)!=null);
            yield return null;
            endingType.GetMethod("Skip").Invoke(UnityEngine.Object.FindFirstObjectByType(endingType),null);
            yield return Until(()=>GameplayLoadingBridge.IsTransitionActive);
            var overlay=GameObject.Find("LoadingCanvas").GetComponent<CanvasGroup>();
            // 전용 엔딩이 이미 암전한 상태이므로 공통 전환은 결과 밝히기만 담당한다.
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
