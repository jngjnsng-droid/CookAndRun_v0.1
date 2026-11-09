using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Audio;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class OrderArrivalTests
{
    [SetUp] public void PrepareSavedProfile()=>TutorialTestActions.BeginSavedProfile(nameof(OrderArrivalTests),1);
    [TearDown] public void RestoreSavedProfile()=>TutorialTestActions.EndSavedProfile(nameof(OrderArrivalTests));
    static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
    static int ArrivalFrame => ((int[])typeof(GameAudio).GetField("playedFrames",BindingFlags.Instance|BindingFlags.NonPublic)
        .GetValue(Object.FindFirstObjectByType<GameAudio>()))[(int)SoundCue.OrderArrived];
    static IEnumerator Load(string name) {var op=SceneManager.LoadSceneAsync(name);while(!op.isDone)yield return null;}
    static void AssertNoArrivalPanel(Stage1HUD hud)
    {
        Assert.IsNull(hud.transform.Find("OrderArrivalNotice"),"주문 버튼 아래 별도 안내 칸을 만들지 않는다.");
        Assert.IsFalse(hud.modeLabel.gameObject.activeSelf,"이전 안내 Text도 표시하지 않는다.");
    }
    static IEnumerator Until(Func<bool> condition)
    {
        float deadline=Time.realtimeSinceStartup+45;
        while(!condition() && Time.realtimeSinceStartup<deadline)yield return null;
        Assert.IsTrue(condition(),$"씬/주문 안내 준비 시간 초과: {SceneManager.GetActiveScene().name}, " +
            $"조작={GameFlowController.Instance?.CanAcceptActions}, 오프닝={Stage1HUD.OpeningOrderPending}, " +
            $"주문창={Stage1Run.Instance?.hud?.ordersPanel.activeSelf}");
    }
    [UnityTest] public IEnumerator TutorialThenStage1AnnouncesEachBatchOnceWithoutChangingGameplay()
    {
        yield return new EnterPlayMode();yield return Journey();yield return new ExitPlayMode();
    }
    static IEnumerator Journey()
    {
        Application.runInBackground=true;GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();Assert.IsTrue(flow.StartTutorialGame());yield return TutorialTestActions.AcceptBriefing();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions && Stage1HUD.OpeningOrderReady);
        var opening=Object.FindFirstObjectByType(Runtime("CookAndRun.Opening.KitchenOpening"));
        int tutorialChime=ArrivalFrame;Assert.GreaterOrEqual(tutorialChime,0);
        var receipt=(Button)opening.GetType().GetProperty("OrderReceiptButton").GetValue(opening);
        receipt.onClick.Invoke();yield return null;
        var tutorialHud=Stage1Run.Instance.hud;
        AssertNoArrivalPanel(tutorialHud);
        tutorialHud.CloseOrders();yield return null;Assert.AreEqual(tutorialChime,ArrivalFrame,"튜토리얼 알림 중복 금지");

        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene);
        Assert.IsTrue(flow.TrySelectStage(1));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions && Stage1Run.Instance!=null);
        var run=Stage1Run.Instance;var hud=run.hud;
        yield return Until(()=>ArrivalFrame>tutorialChime);
        int firstChime=ArrivalFrame;Assert.Greater(firstChime,tutorialChime);
        AssertNoArrivalPanel(hud);
        Assert.IsFalse(Stage1HUD.OpeningOrderPending,"본편 진입에 오프닝을 다시 재생하지 않음");
        Assert.IsFalse(flow.IsClockSuspended);
        Capture("ArrivalLandscape",1280,720);Capture("ArrivalPortrait",523,807);
        int revision=run.Batch.Delivery.Revision;long wallet=flow.Session.Wallet;int completed=flow.Session.CompletedOrders;
        double seconds=flow.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.1f);
        Assert.Less(flow.Session.RemainingSeconds,seconds,"도착 안내 중에도 영업 시간 진행");
        hud.OpenOrders();yield return null;yield return null;
        AssertNoArrivalPanel(hud);
        var header=(RectTransform)hud.ordersClose.transform;
        var tabs=(RectTransform)hud.ordersPanel.transform.Find("Orders");
        var viewport=(RectTransform)hud.ordersPanel.transform.Find("OrderViewport");
        Assert.Less(header.rect.width,((RectTransform)hud.ordersPanel.transform).rect.width*.6f);
        var panel=(RectTransform)hud.ordersPanel.transform;
        Assert.Greater(panel.rect.width,panel.rect.height*3,"주문서는 오른쪽으로 길게 펼친다");
        Assert.Less(viewport.rect.height,panel.rect.height);
        Assert.AreEqual(new Vector2(0,1),((RectTransform)hud.orders.transform).anchorMin);
        Assert.IsTrue(hud.TimerRect.name=="중앙 타이머" && hud.TimerRect.gameObject.activeSelf);
        Assert.Greater(header.anchoredPosition.x,tabs.anchoredPosition.x+tabs.rect.width,"닫기와 주문 탭은 같은 줄에서 겹치지 않는다");
        Assert.Less(-tabs.anchoredPosition.y+tabs.rect.height,-viewport.anchoredPosition.y);
        Capture("OrdersLandscape",1280,720);Capture("OrdersPortrait",523,807);
        hud.CloseOrders();run.NotifyChanged();yield return null;
        Assert.AreEqual(firstChime,ArrivalFrame);Assert.AreEqual(revision,run.Batch.Delivery.Revision);
        Assert.AreEqual(wallet,flow.Session.Wallet);Assert.AreEqual(completed,flow.Session.CompletedOrders);
        Assert.IsTrue(flow.LoadGameplayScene("Stage1_Delivery"));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage1_Delivery" && flow.CanAcceptActions);
        yield return null;Assert.AreEqual(firstChime,ArrivalFrame);
        Assert.IsTrue(flow.LoadGameplayScene("Kitchen"));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
        yield return null;Assert.AreEqual(firstChime,ArrivalFrame,"같은 주문으로 주방 왕복 시 재생 금지");

        // 실제 포장 인계/원자적 배달 수락/정산 경로로 세 주문을 완료한 뒤 다음 묶음을 확인한다.
        foreach(string id in run.Batch.OrderIds) {
            var order=run.Batch.Delivery.ReadOrder(id);string bagId="arrival-test-"+id;
            Assert.IsTrue(run.TryReceiveCookedBag(new Bag {id=bagId,contents=order.expected},run.AttemptToken));
            yield return null;Assert.AreEqual(firstChime,ArrivalFrame,"포장 인계는 새 주문이 아님");
            Assert.IsTrue(run.Batch.Delivery.TryDeliverAccepted(id,bagId,order.required,run.Batch.Delivery.Revision,true,
                result=>run.Settle(result,int.Parse(order.destinationId),run.AttemptToken),null,out var result,out var reason),reason);
            Assert.IsTrue(result.Success);
        }
        flow.SetPaused(true);int loading=flow.BeginLoading();Assert.IsTrue(run.NextBatch());
        yield return null;yield return null;
        Assert.AreEqual(firstChime,ArrivalFrame,"로딩/일시정지 중 새 주문 알림 보류");
        flow.EndLoading(loading);yield return null;Assert.AreEqual(firstChime,ArrivalFrame);
        flow.SetPaused(false);
        yield return Until(()=>ArrivalFrame>firstChime);
        int secondChime=ArrivalFrame;Assert.Greater(secondChime,firstChime);
        Assert.AreEqual(2,run.Batch.BatchNumber);Assert.AreEqual(3,flow.Session.CompletedOrders);
        Assert.AreEqual(wallet+24000,flow.Session.Wallet);
        flow.SetPaused(true);yield return null;
        AssertNoArrivalPanel(hud);
        flow.SetPaused(false);yield return null;yield return null;
        AssertNoArrivalPanel(hud);
        Assert.AreEqual(secondChime,ArrivalFrame,"일시정지에서 복귀하면 안내만 복원");
        hud.OpenOrders();hud.CloseOrders();yield return null;Assert.AreEqual(secondChime,ArrivalFrame);
    }
    static void Capture(string name,int width,int height) => Runtime("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")
        .GetMethod("CaptureScene").Invoke(null,new object[]{"UserSettings/OrderArrivalValidation/"+name+".png",width,height});
    [UnityTearDown] public IEnumerator Cleanup()
    {
        GameplayLoadingBridge.SceneLoader=null;Time.timeScale=1;
        if(Application.isPlaying)yield return new ExitPlayMode();
    }
}
