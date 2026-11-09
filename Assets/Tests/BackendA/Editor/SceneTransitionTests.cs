using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CookAndRun.Progression;
using CookAndRun.Delivery;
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
        float started = Time.realtimeSinceStartup;
        Assert.IsTrue(flow.StartTutorialGame());
        var actor = Resources.FindObjectsOfTypeAll<Image>().Single(i => i.name == "LoadingCharacter");
        var group = actor.GetComponentInParent<CanvasGroup>();
        Assert.That(group.alpha, Is.InRange(0f, .01f), "시작 메뉴에서 검정 화면으로 서서히 어두워진다.");
        Assert.AreEqual(0f, actor.color.a, "메뉴가 어두워지기 전에는 오토바이를 표시하지 않는다.");
        Assert.AreEqual("CookAndRun/LoadingSilhouette", actor.material.shader.name);
        float deadline = Time.realtimeSinceStartup + 40;
        Sprite first = actor.sprite;
        bool animated = false, sawBootstrap = false, captured = false, verifiedReveal = false;
        var walkingFrames = new HashSet<Sprite>();
        SpriteRenderer walkingRenderer = null;
        bool sawGentleReveal = false;
        bool darkened = false;
        float previousAlpha = group.alpha, revealStarted = -1f;
        while (GameplayLoadingBridge.IsTransitionActive)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline);
            string scene = SceneManager.GetActiveScene().name;
            if (!darkened)
            {
                Assert.GreaterOrEqual(group.alpha + .001f, previousAlpha, "시작 메뉴가 단계적으로 어두워진다.");
                if (group.alpha < .999f) Assert.AreEqual(0f, actor.color.a);
                previousAlpha = group.alpha;
                if (group.alpha >= 1f)
                {
                    darkened = true;
                    Assert.That(Time.realtimeSinceStartup - started, Is.InRange(1.7f, 2.4f));
                }
            }
            else if (scene == "Kitchen" && actor.color.a == 0f && group.alpha < 1f && revealStarted < 0f)
                revealStarted = Time.realtimeSinceStartup;
            if (revealStarted > 0f && !sawGentleReveal &&
                Time.realtimeSinceStartup - revealStarted > .6f && Time.realtimeSinceStartup - revealStarted < 1f)
            {
                Assert.Greater(group.alpha, .7f, "밝아짐 초반에는 검정이 천천히 걷혀야 한다.");
                sawGentleReveal = true;
            }
            if (scene == "Stage1_Start") sawBootstrap = true;
            animated |= actor.sprite != first;
            if (!verifiedReveal && scene == "Kitchen" && actor.color.a == 0f && group.alpha < .8f && group.alpha > .4f)
            {
                var opening = GameObject.Find("KitchenOpening").GetComponent<MonoBehaviour>();
                var dialogue = (Text)opening.GetType().GetField("dialogue",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(opening);
                Assert.IsTrue(string.IsNullOrEmpty(dialogue.text),
                    "걸어오는 동안에는 기존 첫 대사를 시작하지 않는다.");
                var initialPosition = (Vector3)opening.GetType().GetField("playerStartPosition",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(opening);
                var walkingPlayer = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                    .Single(c => c.GetType().Name == "PlayerMovement");
                Assert.Less(walkingPlayer.transform.position.x, initialPosition.x - .1f,
                    "튀김기 쪽에서 원래 자리로 걸어와야 한다.");
                walkingRenderer = walkingPlayer.GetComponent<SpriteRenderer>();
                Assert.IsTrue(walkingRenderer.enabled);
                Assert.IsTrue(Stage1HUD.OpeningOrderPending);
                Assert.IsFalse(Stage1Run.Instance.hud.GetComponent<Canvas>().enabled,
                    "오프닝 중에는 배달 시작·주문서 버튼이 보이면 안 된다.");
                var audit = System.AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t => t != null);
                audit.GetMethod("CaptureScene").Invoke(null, new object[] {
                    System.IO.Path.Combine(System.IO.Path.GetTempPath(), "CookAndRun-LoadingValidation", "WalkingIntoKitchen.png"), 1920, 1080 });
                verifiedReveal = true;
            }
            if (walkingRenderer != null && walkingRenderer.enabled && scene == "Kitchen" &&
                actor.color.a == 0f && group.alpha < 1f)
                walkingFrames.Add(walkingRenderer.sprite);
            if (!captured && scene == "Kitchen" && actor.color.a == 1f)
            {
                var audit = System.AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t => t != null);
                audit.GetMethod("CaptureScene").Invoke(null, new object[] {
                    System.IO.Path.Combine(System.IO.Path.GetTempPath(), "CookAndRun-LoadingValidation", "Motorcycle.png"), 1920, 1080 });
                captured = true;
            }
            if (darkened && (scene != "Kitchen" || actor.color.a > 0))
                Assert.AreEqual(1f, group.alpha, "중간 씬/오토바이 뒤로 버튼이나 게임 화면이 비치면 안 된다.");
            yield return null;
        }
        Assert.IsTrue(sawBootstrap, "기존 공유 Run을 준비하는 씬을 유지한다.");
        Assert.IsTrue(darkened);
        Assert.IsTrue(animated, "로딩 잠금 중에도 오토바이가 움직인다.");
        Assert.IsTrue(verifiedReveal, "화면이 밝아질 때 걸어오는 캐릭터와 숨겨진 HUD를 확인한다.");
        Assert.Greater(walkingFrames.Count, 1, "이동 중 실제 걷기 스프라이트가 바뀌어야 한다.");
        Assert.IsTrue(sawGentleReveal);
        Assert.Greater(revealStarted, 0f);
        Assert.That(Time.realtimeSinceStartup - revealStarted, Is.InRange(2.7f, 3.4f));
        Assert.AreEqual("Kitchen", SceneManager.GetActiveScene().name);
        float fullyBrightAt = Time.realtimeSinceStartup;
        var standingOpening = GameObject.Find("KitchenOpening").GetComponent<MonoBehaviour>();
        var standingDialogue = (Text)standingOpening.GetType().GetField("dialogue",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(standingOpening);
        while (string.IsNullOrEmpty(standingDialogue.text))
        {
            Assert.Less(Time.realtimeSinceStartup, deadline);
            yield return null;
        }
        Assert.That(Time.realtimeSinceStartup - fullyBrightAt, Is.InRange(0f, .7f));
        StringAssert.Contains("남은 돈", standingDialogue.text);
        while (flow.IsSwitchingScene || CookAndRun.Delivery.Stage1Run.Instance?.Batch == null)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline);
            yield return null;
        }
        Assert.IsTrue(flow.TutorialMode);
        Assert.AreEqual(0f, group.alpha);
        int kitchenHandle = SceneManager.GetActiveScene().handle;
        // Entry는 오프닝 잠금이 풀린 뒤 실행되므로 그 시점까지 확인한다.
        yield return TutorialTestActions.AcceptBriefing();
        while (flow.Session.LoadingDepth > 0)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline);
            yield return null;
        }
        yield return new WaitForSecondsRealtime(.5f);
        Assert.AreEqual(kitchenHandle, SceneManager.GetActiveScene().handle, "주방을 다시 로드하지 않는다.");
        Assert.IsFalse(GameplayLoadingBridge.IsTransitionActive, "Stage1Entry가 두 번째 로딩을 시작하지 않는다.");
        Assert.IsTrue(Stage1HUD.OpeningOrderPending);
        Assert.IsTrue(Stage1HUD.OpeningOrderReady);
        Assert.IsTrue(Stage1Run.Instance.hud.GetComponent<Canvas>().enabled);
        Assert.IsTrue(Stage1Run.Instance.hud.orders.gameObject.activeSelf);
        var orderRect=(RectTransform)Stage1Run.Instance.hud.orders.transform;
        Assert.AreEqual(0f,orderRect.anchorMin.x);
        Assert.LessOrEqual(orderRect.rect.width,164f);
        var orderImage=Stage1Run.Instance.hud.orders.GetComponent<Image>();
        Assert.IsTrue(orderImage.enabled);
        Assert.IsNotNull(orderImage.sprite);
        Assert.AreSame(orderImage,Stage1Run.Instance.hud.orders.targetGraphic);
        Assert.IsFalse(Stage1Run.Instance.hud.travel.gameObject.activeInHierarchy);
        var openingObject = GameObject.Find("KitchenOpening").GetComponent<MonoBehaviour>();
        var receipt = (Button)openingObject.GetType().GetField("receipt",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(openingObject);
        Assert.AreSame(Stage1Run.Instance.hud.orders,receipt);
        receipt.onClick.Invoke();
        yield return null;
        Assert.IsFalse(Stage1HUD.OpeningOrderPending);
        Assert.IsFalse(Stage1HUD.OpeningOrderReady);
        Assert.IsTrue(Stage1Run.Instance.hud.GetComponent<Canvas>().enabled);
        Assert.IsTrue(Stage1Run.Instance.hud.ordersPanel.activeSelf);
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
