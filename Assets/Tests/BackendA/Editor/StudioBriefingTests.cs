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

public class StudioBriefingTests
{
    [SetUp] public void Save() => TutorialTestActions.BeginSavedProfile(nameof(StudioBriefingTests), 31);
    [TearDown] public void Restore() => TutorialTestActions.EndSavedProfile(nameof(StudioBriefingTests));
    [UnityTearDown] public IEnumerator LeavePlayMode() { if (Application.isPlaying) yield return new ExitPlayMode(); }

    [Test]
    public void StudioGuideArtReferencesAllGuestsAndThreeSecretaryPoses()
    {
        var cast = StudioCast.Load();
        Assert.NotNull(cast);
        Assert.NotNull(cast.boss);
        Assert.NotNull(cast.secretaryTrip);
        Assert.NotNull(cast.secretaryTripBack);
        Assert.NotNull(cast.secretaryKickBack);
        Assert.NotNull(cast.secretaryRun1);
        Assert.NotNull(cast.secretaryRun2);
        Assert.NotNull(cast.secretaryIdol);
        Assert.NotNull(cast.secretaryKick);
        for (int room = 1; room <= 3; room++)
            foreach (StudioGuestPose pose in Enum.GetValues(typeof(StudioGuestPose)))
                Assert.NotNull(cast.Guest(room, pose), $"대기실 {room} / {pose}");
        Assert.IsNull(cast.Guest(0, StudioGuestPose.Idle));
    }

    [UnityTest]
    public IEnumerator CookingAndDeliveryBriefingsPauseAndAppearOncePerAttempt()
    {
        if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        foreach (var frame in StudioTestSteps.Frames(CheckVisit())) yield return frame;
        yield return new ExitPlayMode();
    }

    static IEnumerator CheckVisit()
    {
        yield return SceneManager.LoadSceneAsync("Stage5_Kitchen");
        yield return Until(() => GameObject.Find("StudioRulesUnderstood") != null);
        var run = Stage1Run.Instance;
        var flow = GameFlowController.Instance;
        Assert.AreEqual(5, flow.Session.ChapterNumber);
        yield return CheckAndConfirm("결승 주문 준비하기");
        yield return Until(() => flow.CanAcceptActions);
        var hud = run.hud;
        yield return Until(() => hud.ordersPanel.activeInHierarchy && hud.ordersClose.isActiveAndEnabled);
        hud.ordersClose.onClick.Invoke();
        yield return Until(() => hud.orders.isActiveAndEnabled && hud.orders.interactable);
        Canvas.ForceUpdateCanvases();
        Rect orderButton = BoundsOf((RectTransform)hud.orders.transform);
        Rect summary = BoundsOf((RectTransform)hud.HeaderRect.Find("StageInfo_UI"));
        Assert.IsFalse(hud.TimerRect.gameObject.activeInHierarchy, "결승의 시간 표시는 숨긴다.");
        Rect money = BoundsOf((RectTransform)hud.HeaderRect.Find("Money_UI"));
        Assert.Less(orderButton.xMax, summary.xMin, "주문 버튼은 왼쪽에서 독립적으로 누를 수 있어야 한다.");
        Assert.Less(summary.xMax, money.xMin);
        hud.orders.onClick.Invoke();
        yield return Until(() => hud.ordersPanel.activeInHierarchy);
        hud.RefreshResponsiveLayout();
        Canvas.ForceUpdateCanvases();
        Assert.Less(BoundsOf((RectTransform)hud.ordersPanel.transform).yMax, BoundsOf(hud.HeaderRect).yMin,
            "열린 주문서 위에도 재화와 진행 상황이 모두 보여야 한다.");
        hud.ordersClose.onClick.Invoke();
        Assert.IsFalse(hud.ordersPanel.activeSelf);
        var order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag { id="guide-test", contents=order.expected }, run.AttemptToken));
        Assert.IsTrue(run.Travel(run.DeliveryScene));
        yield return Until(() => GameObject.Find("StudioRulesUnderstood") != null);
        yield return CheckAndConfirm("결승 대기실로 배달하기");
        yield return Until(() => flow.CanAcceptActions);
        Assert.IsTrue(flow.LoadGameplayScene("Kitchen"));
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage5_Kitchen" &&
            !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        yield return null;
        yield return null;
        Assert.IsNull(GameObject.Find("StudioRulesUnderstood"), "주방 왕복 시 안내 중복");
    }

    static Rect BoundsOf(RectTransform rect)
    {
        Assert.NotNull(rect);
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    static IEnumerator CheckAndConfirm(string title)
    {
        var panel = GameObject.Find("StudioBriefingCanvas/FinalGuide").transform;
        Assert.AreEqual(title, panel.Find("Title").GetComponent<Text>().text);
        for (int i = 1; i <= 3; i++)
        {
            var card = panel.Find("Card" + i);
            Assert.IsNotEmpty(card.Find("Caption").GetComponent<Text>().text);
            Assert.IsTrue(Array.Exists(card.GetComponentsInChildren<Image>(), img => img.sprite != null));
        }
        var session = GameFlowController.Instance.Session;
        double elapsed = session.ElapsedSeconds;
        double rival = session.RivalProgress01;
        yield return null;
        yield return null;
        Assert.AreEqual(elapsed, session.ElapsedSeconds);
        Assert.AreEqual(rival, session.RivalProgress01);
        Assert.IsFalse(GameFlowController.Instance.CanAcceptActions);
        panel.Find("StudioRulesUnderstood").GetComponent<Button>().onClick.Invoke();
        Assert.IsNull(GameObject.Find("StudioRulesUnderstood"));
    }

    static IEnumerator Until(Func<bool> ready)
    {
        float deadline = Time.realtimeSinceStartup + 50;
        while (!ready() && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsTrue(ready(), "결승 안내 대기 시간 초과 / " + SceneManager.GetActiveScene().name);
    }
}
