using System;
using System.Collections;
using System.Linq;
using CookAndRun.Cooking;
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
        AssertStudioHeaderHidden(hud);
        Canvas.ForceUpdateCanvases();
        var root = (RectTransform)hud.transform;
        Rect orderButton = AssertInsideHud((RectTransform)hud.orders.transform, root);
        Assert.AreEqual(new Vector2(0,1), ((RectTransform)hud.orders.transform).anchorMin);
        Assert.IsNotNull(hud.orders.image.sprite, "공용 주문 버튼 이미지를 사용한다.");
        hud.orders.onClick.Invoke();
        yield return Until(() => hud.ordersPanel.activeInHierarchy);
        hud.RefreshResponsiveLayout();
        Canvas.ForceUpdateCanvases();
        Rect orderPanel = AssertInsideHud((RectTransform)hud.ordersPanel.transform, root);
        Assert.AreEqual(orderButton.xMin, orderPanel.xMin, 1f);
        Assert.Greater(orderButton.yMin, orderPanel.yMax, "주문서는 왼쪽의 공용 버튼 바로 아래에 열린다.");
        var gauge = GameObject.Find("사장 진행도")?.GetComponent<RectTransform>();
        Assert.IsTrue(DeliveryUiLayout.Visible(gauge));
        Assert.IsFalse(orderPanel.Overlaps(DeliveryUiLayout.Bounds(gauge, root)));
        hud.ordersClose.onClick.Invoke();
        Assert.IsFalse(hud.ordersPanel.activeSelf);

        Assert.IsTrue(run.Travel("Making_Burger"));
        yield return Until(() => SceneManager.GetActiveScene().name == "Making_Burger" && flow.CanAcceptActions &&
            BurgerAssemblyHud.Active != null && !GameplayLoadingBridge.IsTransitionActive);
        var back = BurgerAssemblyHud.Active.ToolbarBottom.GetComponent<Button>();
        yield return Until(() => hud.orders.interactable && back.interactable);
        hud.orders.onClick.Invoke();
        yield return null;
        AssertStudioHeaderHidden(hud);
        Assert.IsTrue(hud.ordersPanel.activeInHierarchy);
        AssertInsideHud((RectTransform)hud.ordersPanel.transform, root);
        hud.ordersClose.onClick.Invoke();
        back.onClick.Invoke();
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage5_Kitchen" && flow.CanAcceptActions &&
            !GameplayLoadingBridge.IsTransitionActive);

        var order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag { id="guide-test", contents=order.expected }, run.AttemptToken));
        yield return Until(() => hud.travel.isActiveAndEnabled && hud.travel.interactable);
        Assert.AreEqual("배달 시작", hud.travelLabel.text);
        hud.travel.onClick.Invoke();
        yield return Until(() => GameObject.Find("StudioRulesUnderstood") != null);
        yield return CheckAndConfirm("결승 대기실로 배달하기");
        yield return Until(() => flow.CanAcceptActions);
        yield return null;
        hud = Stage1Run.Instance.hud;
        AssertStudioHeaderHidden(hud);
        yield return Until(() => hud.orders.isActiveAndEnabled && hud.orders.interactable);
        hud.orders.onClick.Invoke();
        Assert.IsTrue(hud.ordersPanel.activeInHierarchy);
        hud.ordersClose.onClick.Invoke();
        Assert.IsFalse(hud.ordersPanel.activeSelf);
        AssertInsideHud((RectTransform)hud.orders.transform, (RectTransform)hud.transform);
        Assert.IsTrue(flow.LoadGameplayScene("Kitchen"));
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage5_Kitchen" &&
            !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        yield return null;
        yield return null;
        Assert.IsNull(GameObject.Find("StudioRulesUnderstood"), "주방 왕복 시 안내 중복");
    }

    static void AssertStudioHeaderHidden(Stage1HUD hud)
    {
        Assert.IsNull(hud.HeaderRect);
        Assert.IsFalse(DeliveryUiLayout.Visible(hud.TimerRect));
        var panels = hud.GetComponentsInChildren<Image>(true);
        foreach (string name in new[] { "StageInfo_UI", "Money_UI" })
            Assert.IsFalse(DeliveryUiLayout.Visible(panels.Single(panel => panel.name == name).rectTransform), name);
    }

    static Rect AssertInsideHud(RectTransform element, RectTransform root)
    {
        var bounds = DeliveryUiLayout.Bounds(element, root);
        Assert.Greater(bounds.width, 0);
        Assert.Greater(bounds.height, 0);
        Assert.IsTrue(root.rect.Contains(bounds.min) && root.rect.Contains(bounds.max), element.name);
        return bounds;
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
