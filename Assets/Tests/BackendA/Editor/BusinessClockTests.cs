using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Flow = CookAndRun.Progression.GameFlowController;

public sealed class BusinessClockTests
{
    static IEnumerator Until(Func<bool> ready, string message)
    {
        float deadline = Time.realtimeSinceStartup + 40;
        while (!ready() && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsTrue(ready(), message);
    }

    static IEnumerator CheckClockRate(GameSession session)
    {
        double before = session.RemainingSeconds;
        float begin = Time.realtimeSinceStartup;
        yield return new WaitForSecondsRealtime(.6f);
        double elapsed = Time.realtimeSinceStartup - begin;
        Assert.AreEqual(elapsed, before - session.RemainingSeconds, .15,
            "영업 시간은 실시간과 같은 속도로 한 번만 차감되어야 한다");
    }

    [UnityTest]
    public IEnumerator MainPlaySharesOneClockAcrossKitchenDeliveryReturnAndRetry()
    {
        yield return new EnterPlayMode();
        // PlayMode 진입의 도메인 재로드 뒤에 캡처된 로컬 상태를 만든다.
        yield return MainPlayClockJourney();
        yield return new ExitPlayMode();
    }

    static IEnumerator MainPlayClockJourney()
    {
        var menuLoading = SceneManager.LoadSceneAsync("MainPlay");
        while (!menuLoading.isDone) yield return null;
        yield return null;
        Assert.IsFalse(Flow.Instance.HasRun, "메뉴 자체에서는 영업을 시작하지 않는다");
        // 본편 시계 회귀는 기존 본편 진입 씬을 사용한다. MainPlay의 0번 경로는 Stage0JourneyTests에서 검증한다.
        var stageLoading = SceneManager.LoadSceneAsync("Stage1_Start");
        while (!stageLoading.isDone) yield return null;
        yield return Until(() => SceneManager.GetActiveScene().name == "Kitchen" &&
            Flow.Instance.CanAcceptActions, "최초 시작은 오프닝/로딩 후 주방이어야 한다");

        Assert.IsNotNull(Flow.Instance, "주방 진입 후 A 관리자 유지");
        var flow = Flow.Instance;
        var session = flow.Session;
        var run = Stage1Run.Instance;
        Assert.IsNotNull(run, "본편 시작에서 생성한 Stage1Run 유지");
        Assert.IsNotNull(run.hud, "본편 시작에서 연결한 공통 HUD 유지");
        var hud = run.hud;
        int token = run.AttemptToken;
        Assert.IsTrue(flow.Stage1Mode);
        Assert.IsFalse(run.practiceMode);
        Assert.AreEqual(180, session.CurrentRules.DurationSeconds);
        Assert.That(session.RemainingSeconds, Is.InRange(175d, 180d));
        Assert.IsNull(Object.FindFirstObjectByType<Stage1DeliveryController>());
        var player = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .Single(component => component.GetType().Name == "PlayerMovement");
        Assert.AreEqual("Kitchen", player.gameObject.scene.name);
        Assert.IsTrue(player.enabled);
        Assert.IsNotNull(Camera.main);
        Assert.AreEqual("Kitchen", Camera.main.gameObject.scene.name);
        run.hud.CloseOrders();
        yield return CheckClockRate(session);

        flow.SetPaused(true);
        double before = session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.15f);
        Assert.AreEqual(before, session.RemainingSeconds, "일시정지는 시간 정지");
        flow.SetPaused(false);
        int firstLoading = flow.BeginLoading();
        int secondLoading = flow.BeginLoading();
        before = session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.15f);
        flow.EndLoading(firstLoading);
        yield return new WaitForSecondsRealtime(.15f);
        Assert.AreEqual(before, session.RemainingSeconds, "중첩 로딩은 마지막 토큰까지 정지");
        flow.EndLoading(secondLoading);
        yield return CheckClockRate(session);

        Assert.IsFalse(run.Travel("Stage1_Delivery"), "실제 봉투 없는 배달 출발 거부");
        var order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
        Assert.IsTrue(run.TryReceiveCookedBag(new Bag { id = "clock-test", contents = order.expected }, token));
        hud.OpenOrders();
        yield return null;
        Assert.IsTrue(hud.ordersPanel.activeInHierarchy);
        Assert.IsTrue(hud.travel.isActiveAndEnabled && hud.travel.IsInteractable());
        before = session.RemainingSeconds;
        hud.travel.onClick.Invoke();
        Assert.IsTrue(flow.IsSwitchingScene);
        double loadingTime = session.RemainingSeconds;
        float loadingDeadline = Time.realtimeSinceStartup + 40;
        while (flow.IsSwitchingScene || session.LoadingDepth > 0)
        {
            Assert.Less(Time.realtimeSinceStartup, loadingDeadline, "배달 로딩 완료 제한 시간");
            Assert.AreSame(session, flow.Session);
            Assert.AreEqual(loadingTime, session.RemainingSeconds, "씬 로딩 중 시간 유지");
            yield return null;
        }
        Assert.AreEqual("Stage1_Delivery", SceneManager.GetActiveScene().name);
        Assert.AreEqual(token, run.AttemptToken);
        Assert.LessOrEqual(session.RemainingSeconds, before);
        Assert.AreSame(hud, run.hud, "주방/배달은 같은 HUD를 사용한다");
        yield return CheckClockRate(session);

        // 실제 전달 API로 NPC 반응을 시작한다. 가방 선택/확인의 정지와 구분한다.
        var delivery = Object.FindFirstObjectByType<Stage1DeliveryController>();
        delivery.player.position = delivery.doors[run.Batch.Rooms[0] - 101].position;
        yield return null;
        delivery.OpenInteraction();
        delivery.ChooseDelivery(DeliveryAction.Door);
        delivery.SelectBag("clock-test");
        delivery.OpenConfirmation();
        yield return null;
        before = session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.12f);
        Assert.AreEqual(before, session.RemainingSeconds, "전달 확인 창의 기존 시간 정지는 유지");
        delivery.Confirm();
        Assert.IsNotNull(delivery.LastResult);
        yield return null;
        Assert.IsFalse(flow.IsClockSuspended, "NPC 반응은 영업 정지 토큰을 잡지 않는다");
        yield return CheckClockRate(session);
        yield return Until(() => delivery.ReactionFinished, "NPC 반응 완료");
        delivery.AcknowledgeResult();

        before = session.RemainingSeconds;
        Assert.IsTrue(run.Travel("Kitchen"));
        loadingTime = session.RemainingSeconds;
        loadingDeadline = Time.realtimeSinceStartup + 40;
        while (flow.IsSwitchingScene || session.LoadingDepth > 0)
        {
            Assert.Less(Time.realtimeSinceStartup, loadingDeadline, "주방 복귀 로딩 완료 제한 시간");
            Assert.AreEqual(loadingTime, session.RemainingSeconds, "복귀 페이드 중 시간 유지");
            yield return null;
        }
        Assert.AreEqual("Kitchen", SceneManager.GetActiveScene().name);
        Assert.AreSame(session, flow.Session);
        Assert.AreSame(run, Stage1Run.Instance);
        Assert.AreSame(hud, run.hud);
        Assert.AreEqual(token, run.AttemptToken);
        Assert.LessOrEqual(session.RemainingSeconds, before);
        Assert.AreEqual(1, session.CompletedOrders);
        Assert.AreEqual(1, Object.FindObjectsByType<Flow>(FindObjectsSortMode.None).Length);
        Assert.AreEqual(1, Object.FindObjectsByType<Stage1Run>(FindObjectsSortMode.None).Length);
        run.EnsureStarted();
        Assert.AreSame(session, flow.Session);
        yield return CheckClockRate(session);
        Assert.IsTrue(hud.status.text.Contains($"{(int)Math.Ceiling(session.RemainingSeconds) / 60:00}:"));

        int endings = 0;
        Action<ChapterResult> onEnded = _ => endings++;
        flow.ChapterEnded += onEnded;
        try
        {
            // 테스트에서만 시간을 단축하고 마감/알림은 실제 A LateUpdate로 실행한다.
            typeof(GameSession).GetField("<RemainingSeconds>k__BackingField",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(session, .02d);
            yield return Until(() => run.Ended, "주방에서도 A의 마감 처리가 실행된다");
            yield return new WaitForSecondsRealtime(.15f);
            Assert.AreEqual(1, endings, "마감 알림 중복 금지");
            Assert.AreEqual(0, session.RemainingSeconds);
            run.Retry();
            yield return Until(() => flow.CanAcceptActions && SceneManager.GetActiveScene().name == "Kitchen", "새 시도 주방 준비");
            Assert.AreNotEqual(token, run.AttemptToken);
            Assert.That(session.RemainingSeconds, Is.InRange(175d, 180d));
            Assert.AreEqual(0, session.CompletedOrders);
            Assert.AreEqual(0, run.Batch.Delivery.BagCount);
        }
        finally { flow.ChapterEnded -= onEnded; }
    }

    [Test]
    public void ResultAndShopDoNotTickAndOnlyNextChapterPreparesNewTime()
    {
        var session = new GameSession(0, true, new[] { new ChapterRules(1, 180, 0), new ChapterRules(2, 240, 0) });
        Assert.IsTrue(session.StartChapter());
        session.AdvanceTime(20);
        Assert.AreEqual(160, session.RemainingSeconds);
        Assert.IsTrue(session.TryFinishEarly());
        session.AdvanceTime(10);
        Assert.AreEqual(SessionState.Result, session.State);
        Assert.AreEqual(0, session.RemainingSeconds);
        Assert.IsTrue(session.ContinueAfterResult());
        session.AdvanceTime(10);
        Assert.AreEqual(SessionState.Shop, session.State);
        Assert.AreEqual(0, session.RemainingSeconds);
        Assert.IsTrue(session.PrepareNextChapter());
        Assert.AreEqual(240, session.RemainingSeconds);
        session.AdvanceTime(10);
        Assert.AreEqual(240, session.RemainingSeconds, "새 챕터도 준비 중에는 감소하지 않는다");
        Assert.IsTrue(session.StartChapter());
        session.AdvanceTime(10);
        Assert.AreEqual(230, session.RemainingSeconds);
    }
}
