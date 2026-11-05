using System.Collections;
using System.Linq;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class SceneTransitionTests
{
    [UnityTest]
    public IEnumerator TransitionUsesSheetAndReleasesLoadingThenSkipsBurger()
    {
        yield return new EnterPlayMode();
        Assert.IsNotNull(GameplayLoadingBridge.SceneLoader);
        var flow = GameFlowController.EnsureExists();
        var loading = Resources.Load<ScriptableObject>("LoadingAnimation");
        Assert.IsNotNull(loading);
        Assert.IsNotNull(loading.GetType().GetField("sheet").GetValue(loading));
        int depth = flow.Session.LoadingDepth;
        float started = Time.realtimeSinceStartup;
        // 영업 시간/입력이 멈춘 상태에서도 unscaled 시간으로 끝나야 한다.
        Time.timeScale = 0;
        flow.StartCoroutine(GameplayLoadingBridge.LoadScene("Help"));
        yield return WaitForScene("Help");
        Assert.AreEqual("Help", SceneManager.GetActiveScene().name);
        Assert.GreaterOrEqual(Time.realtimeSinceStartup - started, 2.9f);
        Assert.IsFalse(GameplayLoadingBridge.IsTransitionActive);
        Assert.AreEqual(depth, flow.Session.LoadingDepth);
        var actor = Resources.FindObjectsOfTypeAll<Image>().Single(i => i.name == "LoadingCharacter");
        Assert.IsNotNull(actor.sprite);
        Assert.AreEqual(443.5f, actor.sprite.rect.width, 0.1f);
        Assert.AreEqual(443.5f, actor.sprite.rect.height, 0.1f);
        Assert.AreEqual(0, actor.GetComponentInParent<CanvasGroup>().alpha);
        flow.StartCoroutine(GameplayLoadingBridge.LoadScene("Making_Burger"));
        yield return WaitForScene("Making_Burger");
        Assert.AreEqual("Making_Burger", SceneManager.GetActiveScene().name);
        Assert.IsFalse(GameplayLoadingBridge.IsTransitionActive);
        Assert.AreEqual(0, actor.GetComponentInParent<CanvasGroup>().alpha);
        Assert.AreEqual(depth, flow.Session.LoadingDepth);
        flow.StartCoroutine(GameplayLoadingBridge.LoadScene("Help"));
        yield return WaitForScene("Help");
        Assert.AreEqual(0, actor.GetComponentInParent<CanvasGroup>().alpha);
        Assert.AreEqual(depth, flow.Session.LoadingDepth);
        flow.StartCoroutine(GameplayLoadingBridge.LoadScene("Kitchen"));
        float timeout = Time.realtimeSinceStartup + 20;
        var group = actor.GetComponentInParent<CanvasGroup>();
        while (actor.color.a > 0 || SceneManager.GetActiveScene().name != "Kitchen")
        {
            Assert.Less(Time.realtimeSinceStartup, timeout);
            // 오토바이가 사라지는 동안에는 주방이 비치지 않아야 한다.
            if (actor.color.a < 1) Assert.AreEqual(1f, group.alpha);
            yield return null;
        }
        Assert.AreEqual(1f, group.alpha, "오토바이가 사라진 뒤 완전한 검정이어야 한다.");
        Assert.IsTrue(GameplayLoadingBridge.IsTransitionActive);
        float blackAt = Time.realtimeSinceStartup;
        yield return new WaitForSecondsRealtime(1f);
        Assert.That(group.alpha, Is.InRange(0.3f, 0.7f));
        Assert.AreEqual(0f, actor.color.a);
        yield return WaitForScene("Kitchen");
        Assert.That(Time.realtimeSinceStartup - blackAt, Is.InRange(1.9f, 2.5f));
        Assert.AreEqual(0f, group.alpha);
        flow.StartCoroutine(GameplayLoadingBridge.LoadScene("Help"));
        Assert.AreEqual(1f, actor.color.a, "다음 로딩에서는 오토바이를 다시 표시한다.");
        yield return WaitForScene("Help");
        yield return new ExitPlayMode();
    }
    [UnityTest]
    public IEnumerator GameStartKeepsMotorcycleOnBlackThroughBootstrapScene()
    {
        yield return new EnterPlayMode();
        var flow = GameFlowController.EnsureExists();
        Assert.IsTrue(flow.StartTutorialGame());
        var actor = Resources.FindObjectsOfTypeAll<Image>().Single(i => i.name == "LoadingCharacter");
        var group = actor.GetComponentInParent<CanvasGroup>();
        Assert.AreEqual(1f, group.alpha, "시작 즉시 다른 화면을 불투명 검정으로 가린다.");
        Assert.AreEqual("CookAndRun/LoadingSilhouette", actor.material.shader.name);
        float deadline = Time.realtimeSinceStartup + 25;
        Sprite first = actor.sprite;
        bool animated = false, sawBootstrap = false, captured = false;
        while (GameplayLoadingBridge.IsTransitionActive)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline);
            string scene = SceneManager.GetActiveScene().name;
            if (scene == "Stage1_Start") sawBootstrap = true;
            animated |= actor.sprite != first;
            if (!captured && scene == "Kitchen" && actor.color.a == 1f)
            {
                var audit = System.AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t => t != null);
                audit.GetMethod("CaptureScene").Invoke(null, new object[] {
                    System.IO.Path.Combine(System.IO.Path.GetTempPath(), "CookAndRun-LoadingValidation", "Motorcycle.png"), 1920, 1080 });
                captured = true;
            }
            if (scene != "Kitchen" || actor.color.a > 0)
                Assert.AreEqual(1f, group.alpha, "중간 씬/오토바이 뒤로 버튼이나 게임 화면이 비치면 안 된다.");
            yield return null;
        }
        Assert.IsTrue(sawBootstrap, "기존 공유 Run을 준비하는 씬을 유지한다.");
        Assert.IsTrue(animated, "로딩 잠금 중에도 오토바이가 움직인다.");
        Assert.AreEqual("Kitchen", SceneManager.GetActiveScene().name);
        while (flow.IsSwitchingScene || CookAndRun.Delivery.Stage1Run.Instance?.Batch == null)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline);
            yield return null;
        }
        Assert.IsTrue(flow.TutorialMode);
        Assert.AreEqual(0f, group.alpha);
        int kitchenHandle = SceneManager.GetActiveScene().handle;
        // Entry는 오프닝 잠금이 풀린 뒤 실행되므로 그 시점까지 확인한다.
        while (flow.Session.LoadingDepth > 0)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline);
            yield return null;
        }
        yield return new WaitForSecondsRealtime(.5f);
        Assert.AreEqual(kitchenHandle, SceneManager.GetActiveScene().handle, "주방을 다시 로드하지 않는다.");
        Assert.IsFalse(GameplayLoadingBridge.IsTransitionActive, "Stage1Entry가 두 번째 로딩을 시작하지 않는다.");
        yield return new ExitPlayMode();
    }

    private static IEnumerator WaitForScene(string name)
    {
        float timeout = Time.realtimeSinceStartup + 20;
        do
        {
            Assert.Less(Time.realtimeSinceStartup, timeout, "전환 완료 시간 초과: " + name);
            yield return null;
        } while (SceneManager.GetActiveScene().name != name || GameplayLoadingBridge.IsTransitionActive);
    }
}
