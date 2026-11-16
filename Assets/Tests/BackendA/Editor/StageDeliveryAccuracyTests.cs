using System;
using System.Collections;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class StageDeliveryAccuracyTests
{
    [SetUp]public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(StageDeliveryAccuracyTests));
    [TearDown]public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(StageDeliveryAccuracyTests));
    [UnityTearDown]public IEnumerator Stop(){GameplayLoadingBridge.SceneLoader=null;if(Application.isPlaying)yield return new ExitPlayMode();}
    [UnityTest]public IEnumerator ApartmentWrongLastBagFailsAndCanRetry(){Prepare();yield return new EnterPlayMode();yield return Run(1);yield return new ExitPlayMode();}
    [UnityTest]public IEnumerator SchoolWrongLastBagFailsAndCanRetry(){Prepare();yield return new EnterPlayMode();yield return Run(2);yield return new ExitPlayMode();}
    [UnityTest]public IEnumerator NeighborhoodWrongLastBagFailsAndCanRetry(){Prepare();yield return new EnterPlayMode();yield return Run(3);yield return new ExitPlayMode();}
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
        if(stage==3)yield return TutorialTestActions.FinishStage3Encounter();
        int token=run.AttemptToken,ended=0;flow.ChapterEnded+=_=>ended++;
        for(int i=0;i<3;i++) {
            var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);var meal=order.expected;
            if(i==2) {
                // 실제 조리 가능한 버거에 토마토 하나를 더 넣는다. 음식 수량과 버거 목록은 일치해야 한다.
                var burger=meal.burgers[0];burger.ingredients.Add(new Amount("tomato","토마토",1));
                if(burger.layers!=null && burger.layers.Count>0)burger.layers.Insert(burger.layers.Count-1,"tomato");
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
        Assert.IsFalse(flow.IsStageClearPending);Assert.IsFalse(flow.IsEndingPending);Assert.IsFalse(flow.ConfirmStageClear(token));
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
