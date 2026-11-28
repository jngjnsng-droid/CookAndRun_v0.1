using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class Stage5KitchenFoulTests
{
    const string Profile = nameof(Stage5KitchenFoulTests), ProfileActive = "Stage5KitchenFoulTests.ProfileActive";
    [TearDown] public void RestoreProfile()
    {
        if (!UnityEditor.SessionState.GetBool(ProfileActive, false)) return;
        TutorialTestActions.EndSavedProfile(Profile);
        UnityEditor.SessionState.SetBool(ProfileActive, false);
        foreach (var key in new[] { PlayerProgressStore.DefaultKey, "CookAndRun.ClearedStages" })
        {
            UnityEditor.SessionState.EraseBool(Profile + ".Had." + key);
            UnityEditor.SessionState.EraseString(Profile + ".Value." + key);
        }
    }
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static GameSession Session(double cooking = 100, double duration = 10)
    {
        var session = new GameSession();
        Assert.IsTrue(session.PrepareSelectedChapter(5));
        Assert.IsTrue(session.ConfigureRivalTiming(cooking, 100));
        Assert.IsTrue(session.StartChapter());
        Assert.IsTrue(session.ConfigureKitchenFouls(1, duration, 7, 2));
        return session;
    }
    static void Help(GameSession session) { session.AdvanceTime(1 + Stage5KitchenFoulState.EntranceSeconds); Assert.IsTrue(session.KitchenFoul.IsHelping); }
    [Test] public void UnreportedEmployeeKeepsHelpingPastOldTimeoutUntilCookingEnds()
    {
        var session = Session(cooking: 1000, duration: .01); Help(session);
        double elapsed = session.ElapsedSeconds, rival = session.RivalElapsedSeconds;
        session.AdvanceTime(2);
        Assert.AreEqual(elapsed + 2, session.ElapsedSeconds, 1e-8);
        Assert.AreEqual(rival + 4, session.RivalElapsedSeconds, 1e-8);
        session.AdvanceTime(40);
        Assert.IsTrue(session.KitchenFoul.IsHelping, "이전 도움 제한 시간이 지나도 신고되지 않은 직원은 계속 돕는다.");
        Assert.IsTrue(double.IsPositiveInfinity(session.KitchenFoul.SecondsRemaining));
        Assert.AreEqual(1, session.KitchenFoul.IncidentId, "신고 전에는 자동 퇴장하거나 새 직원으로 교체하지 않는다.");
        Assert.AreEqual(elapsed + 42, session.ElapsedSeconds, 1e-8);
        Assert.AreEqual(rival + 84, session.RivalElapsedSeconds, 1e-8);
        Assert.IsTrue(session.TryReportKitchenFoul(session.RunId, session.KitchenFoul.IncidentId), "오래 지켜본 뒤에도 직접 신고할 수 있다.");
        Assert.AreEqual(0, session.Wallet);
    }
    [Test] public void ReportAcceptsOnceThenCardFreezesExactlyFiveBusinessSeconds()
    {
        var session = Session(); Help(session); var state = session.KitchenFoul;
        Assert.IsFalse(session.TryReportKitchenFoul(session.RunId - 1, state.IncidentId));
        Assert.IsFalse(session.TryReportKitchenFoul(session.RunId, state.IncidentId - 1));
        Assert.IsTrue(session.TryReportKitchenFoul(session.RunId, state.IncidentId));
        Assert.IsFalse(session.TryReportKitchenFoul(session.RunId, state.IncidentId));
        session.AdvanceTime(Stage5KitchenFoulState.RefereeSeconds);
        Assert.IsTrue(state.IsPenalized); Assert.AreEqual(5, state.SecondsRemaining, 1e-8);
        Assert.AreEqual(Stage5KitchenFoulState.RefereeSeconds, state.ReportElapsedSeconds, 1e-8);
        double progress = session.RivalProgress01, elapsed = session.ElapsedSeconds;
        session.AdvanceTime(4.999);
        Assert.IsTrue(state.IsPenalized); Assert.AreEqual(progress, session.RivalProgress01, 1e-10);
        session.AdvanceTime(.001);
        Assert.IsFalse(state.IsPenalized); Assert.AreEqual(progress, session.RivalProgress01, 1e-10);
        Assert.AreEqual(elapsed + 5, session.ElapsedSeconds, 1e-8);
        Assert.AreEqual(Stage5KitchenFoulState.RefereeSeconds + 5, state.ReportElapsedSeconds, 1e-8,
            "직원 도주는 심판의 카드 단계로 바뀌어도 신고 시점부터 이어진다.");
        session.AdvanceTime(.5); Assert.Greater(session.RivalProgress01, progress);
    }
    [Test] public void RefereeArrivalUsesRequestedBusinessDurationAndRejectsInvalidDurations()
    {
        var session = Session(); Help(session); var state = session.KitchenFoul;
        foreach (double duration in new[] { 0, -1, double.NaN, double.PositiveInfinity })
            Assert.IsFalse(session.TryReportKitchenFoul(session.RunId, state.IncidentId, duration));
        Assert.IsTrue(state.IsHelping);
        Assert.IsTrue(session.TryReportKitchenFoul(session.RunId, state.IncidentId, 3.75));
        Assert.AreEqual(3.75, state.RefereeApproachSeconds);
        session.AdvanceTime(3.749);
        Assert.AreEqual(Stage5KitchenFoulPhase.RefereeApproaching, state.Phase);
        session.AdvanceTime(.001);
        Assert.IsTrue(state.IsPenalized);
        Assert.AreEqual(5, state.SecondsRemaining, 1e-8);
    }
    [Test] public void PauseAndLoadingFreezeAssistanceAndPenalty()
    {
        var session = Session(); Help(session);
        foreach (bool penalty in new[] { false, true })
        {
            if (penalty) { session.TryReportKitchenFoul(session.RunId, session.KitchenFoul.IncidentId); session.AdvanceTime(Stage5KitchenFoulState.RefereeSeconds); }
            double time = session.ElapsedSeconds, rival = session.RivalElapsedSeconds, remaining = session.KitchenFoul.SecondsRemaining;
            double escapeTime = session.KitchenFoul.ReportElapsedSeconds;
            session.SetPaused(true); session.AdvanceTime(200); session.SetPaused(false);
            session.BeginLoading(); session.AdvanceTime(200); session.EndLoading();
            Assert.AreEqual(time, session.ElapsedSeconds); Assert.AreEqual(rival, session.RivalElapsedSeconds);
            Assert.AreEqual(remaining, session.KitchenFoul.SecondsRemaining);
            Assert.AreEqual(escapeTime, session.KitchenFoul.ReportElapsedSeconds);
        }
    }
    [Test] public void LargeFrameMatchesSmallFramesAcrossHelpPenaltyAndExit()
    {
        var large = Session(); var small = Session(); Help(large); Help(small);
        large.TryReportKitchenFoul(large.RunId, 1); small.TryReportKitchenFoul(small.RunId, 1);
        large.AdvanceTime(28);
        for (int i = 0; i < 2800; i++) small.AdvanceTime(.01);
        Assert.AreEqual(small.RivalElapsedSeconds, large.RivalElapsedSeconds, 1e-6);
        Assert.AreEqual(small.ElapsedSeconds, large.ElapsedSeconds, 1e-6);
        Assert.AreEqual(small.KitchenFoul.Phase, large.KitchenFoul.Phase);
        Assert.AreEqual(small.KitchenFoul.IncidentId, large.KitchenFoul.IncidentId);
    }
    [Test] public void DeliveryRecoveryUsesBusinessTimeWhileBossIsPenalized()
    {
        var session = Session(); Help(session);
        session.TryReportKitchenFoul(session.RunId, 1); session.AdvanceTime(Stage5KitchenFoulState.RefereeSeconds);
        Assert.IsTrue(session.TryBeginStudioEncounter(session.RunId, 1));
        Assert.IsTrue(session.TryResolveStudioEncounter(session.RunId, 1, false));
        double rival = session.RivalElapsedSeconds;
        session.AdvanceTime(3);
        Assert.AreEqual(Stage5RacePhase.AwaitingDelivery, session.StudioRace.Phase);
        Assert.AreEqual(rival, session.RivalElapsedSeconds);
    }
    [Test] public void AssistanceStopsAtCookingBoundaryAndNeverAcceleratesDelivery()
    {
        var session = Session(4); Help(session);
        session.AdvanceTime(1);
        Assert.AreEqual(Stage5KitchenFoulPhase.CookingFinished, session.KitchenFoul.Phase);
        double rival = session.RivalElapsedSeconds; session.AdvanceTime(10);
        Assert.AreEqual(rival + 10, session.RivalElapsedSeconds, 1e-8);
        Assert.IsFalse(session.TryReportKitchenFoul(session.RunId, 1));
    }
    [Test] public void PendingCardStillAppliesIfRivalReachesCookingBoundaryDuringApproach()
    {
        var session = Session(3); Help(session);
        Assert.IsTrue(session.TryReportKitchenFoul(session.RunId, 1));
        session.AdvanceTime(Stage5KitchenFoulState.RefereeSeconds);
        Assert.IsTrue(session.KitchenFoul.IsPenalized);
        double rival = session.RivalElapsedSeconds; session.AdvanceTime(5);
        Assert.AreEqual(rival, session.RivalElapsedSeconds, 1e-8);
        session.AdvanceTime(1); Assert.Greater(session.RivalElapsedSeconds, rival);
    }
    [Test] public void ExistingSessionWithoutFeatureKeepsOriginalRaceAndFreshChapterClearsFoul()
    {
        var session = new GameSession(); session.PrepareSelectedChapter(5); session.StartChapter(); session.AdvanceTime(10);
        Assert.IsNull(session.KitchenFoul); Assert.AreEqual(10, session.RivalElapsedSeconds);
        Assert.AreEqual(10.0 / 180, session.RivalProgress01, 1e-8);
        var foul = Session(); Help(foul); foul.TryReportKitchenFoul(foul.RunId, 1);
        foul.AdvanceTime(400); Assert.AreEqual(SessionState.Result, foul.State);
        int oldRun = foul.RunId; Assert.IsTrue(foul.RetryChapter(true));
        Assert.AreNotEqual(oldRun, foul.RunId); Assert.AreEqual(0, foul.RivalElapsedSeconds); Assert.IsNull(foul.KitchenFoul);
    }
    [Test] public void RivalFinishesWhenOnlyFloatingPointRemainderIsLeft()
    {
        var session = Session(); Assert.IsTrue(session.ConfigureKitchenFouls(1000, 1, 1000, 2));
        session.AdvanceTime(200 - 1e-10); Assert.AreEqual(SessionState.Playing, session.State);
        session.AdvanceTime(.001);
        Assert.AreEqual(SessionState.Result, session.State);
        Assert.AreEqual(Stage5RacePhase.RivalFinished, session.StudioRace.Phase);
    }

    [UnityTearDown] public IEnumerator Leave() { if (Application.isPlaying) yield return new ExitPlayMode(); }
    [UnityTest] public IEnumerator ScreenHintRequiresDirectWitnessAndReportFollowsPlayerWithVoiceAndCard()
    {
        // 도중 종료된 이전 실행이 남긴 프로필이 있으면 먼저 복구한다.
        if (UnityEditor.SessionState.GetString(Profile + ".Value." + PlayerProgressStore.DefaultKey, "<absent>") != "<absent>")
            TutorialTestActions.EndSavedProfile(Profile);
        TutorialTestActions.BeginSavedProfile(Profile);
        UnityEditor.SessionState.SetBool(ProfileActive, true);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        foreach (var frame in StudioTestSteps.Frames(Journey())) yield return frame;
        yield return new ExitPlayMode();
    }
    static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
    static T Read<T>(object target, string name) => (T)target.GetType().GetProperty(name, Flags).GetValue(target);
    [Test] public void RefereeRunKeepsHeadHeightAndUsesLongerStride()
    {
        var root = new GameObject("Referee Motion Test");
        object actor = null;
        try
        {
            var type = Runtime("CookAndRun.Stage5.Stage5KitchenFoulPresentation").GetNestedType("Actor", BindingFlags.NonPublic);
            var map = root.AddComponent<SpriteRenderer>();
            actor = Activator.CreateInstance(type, Flags, null, new object[] { root.transform, "Referee", Resources.Load<Texture2D>("Stage5/Fouls/Referee"), 4, 2, 2f, map, false }, null);
            var renderer = (SpriteRenderer)type.GetField("renderer", Flags).GetValue(actor);
            var place = type.GetMethod("Place", Flags);
            Action<float> render = x => place.Invoke(actor, new object[] { new Vector3(x, 0, 0), true, false, 0f, 4, -1, true });
            render(0);
            var first = renderer.sprite;
            float headTop = renderer.bounds.max.y;
            render(.3f);
            Assert.AreSame(first, renderer.sprite, "짧은 거리마다 달리기 프레임이 급하게 바뀌지 않는다.");
            for (int i = 1; i < 4; i++)
            {
                render(2f * 1.3f * i / 4 + .001f);
                Assert.AreNotSame(first, renderer.sprite);
                Assert.AreEqual(headTop, renderer.bounds.max.y, .001f, "달리기 포즈가 바뀌어도 머리 높이를 유지한다.");
            }
        }
        finally
        {
            if (actor != null)
                foreach (var sprite in (Sprite[])actor.GetType().GetField("frames", Flags).GetValue(actor))
                    Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(root);
        }
    }
    static IEnumerator Journey()
    {
        Application.runInBackground = true;
        var flow = GameFlowController.EnsureExists(); var settings = flow.Settings;
        float[] old = { settings.stage5FoulFirstDelay, settings.stage5FoulHelpDuration, settings.stage5FoulInterval, settings.stage5FoulHelpMultiplier };
        bool oldEnabled = settings.stage5KitchenFoulsEnabled;
        var keyboard = InputSystem.AddDevice<Keyboard>(); keyboard.MakeCurrent(); InputSystem.EnableDevice(keyboard);
        var oldInput = InputSystem.settings;
        var testInput = Object.Instantiate(oldInput);
        testInput.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        testInput.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = testInput;
        try
        {
            settings.stage5KitchenFoulsEnabled = true; settings.stage5FoulFirstDelay = .25f;
            settings.stage5FoulHelpDuration = 60; settings.stage5FoulInterval = 10; settings.stage5FoulHelpMultiplier = 2;
            yield return SceneManager.LoadSceneAsync("Stage5_Kitchen");
            yield return Until(() => flow.CanAcceptActions && !flow.IsClockSuspended && !GameplayLoadingBridge.IsTransitionActive && flow.Session.KitchenFoul?.IsHelping == true);
            CookAndRun.Delivery.Stage1Run.Instance.hud.CloseOrders();
            yield return null;
            var presentation = (Component)Object.FindFirstObjectByType(Runtime("CookAndRun.Stage5.Stage5KitchenFoulPresentation"));
            var movement = (Component)Object.FindFirstObjectByType(Runtime("PlayerMovement"));
            var body = movement.GetComponent<Rigidbody2D>();
            var staff = Read<SpriteRenderer>(presentation, "Employee");
            Assert.IsTrue(staff.enabled); Assert.AreEqual("Employee", staff.sprite.texture.name);
            var bossRenderer = GameObject.Find("Boss Chef").GetComponent<SpriteRenderer>();
            var playerCostume = movement.transform.Find("Stage5 Costume");
            var playerSprite = playerCostume.GetComponent<SpriteRenderer>();
            var playerMesh = playerCostume.GetComponentInChildren<MeshRenderer>();
            Assert.Greater(playerSprite.sortingOrder, staff.sortingOrder, "주인공 달리기 표시는 직원 앞에 보인다.");
            Assert.Greater(playerSprite.sortingOrder, bossRenderer.sortingOrder, "주인공은 사장 앞에 보인다.");
            Assert.Greater(playerMesh.sortingOrder, staff.sortingOrder, "주인공 정지 표시는 직원 앞에 보인다.");
            Assert.Greater(VisibleSpriteHeight(staff), VisibleSpriteHeight(bossRenderer) * 1.05f,
                "마른 직원도 사장 옆에서 잘 보이는 키로 표시한다.");
            Assert.IsFalse(Read<bool>(presentation, "CanReport"), "모니터로만 보면 신고할 수 없다.");
            Assert.IsFalse(flow.TryReportStage5KitchenFoul(presentation, flow.Session.RunId, flow.Session.KitchenFoul.IncidentId));
            Assert.IsNotNull(GameObject.Find("Player Monitor Camera")); Capture("Monitor");
            body.position = new Vector2(staff.transform.position.x - 1, body.position.y); Physics2D.SyncTransforms();
            yield return Until(() => Read<bool>(presentation, "CanReport"));
            yield return new WaitForSecondsRealtime(.35f); Capture("DirectWitness");
            // 캡처 중 NPC/카메라가 갱신될 수 있으므로 실제 입력 프레임의 직접 목격 상태를 다시 확인한다.
            yield return Until(() => Read<bool>(presentation, "CanReport"));
            int run = flow.Session.RunId, incident = flow.Session.KitchenFoul.IncidentId;
            float escapeFrom = staff.transform.position.x;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F)); InputSystem.Update();
            // 에디터의 실제 키보드로 current가 바뀌어도 신고 입력 검사는 이 테스트 장치를 사용한다.
            keyboard.MakeCurrent();
            Assert.IsTrue(keyboard.fKey.wasPressedThisFrame, "신고 프레임에 테스트 키보드의 F 입력을 전달한다.");
            presentation.GetType().GetMethod("Update", Flags).Invoke(presentation, null);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
            Assert.AreEqual(Stage5KitchenFoulPhase.RefereeApproaching, flow.Session.KitchenFoul.Phase);
            Assert.IsFalse(flow.TryReportStage5KitchenFoul(presentation, run, incident));
            var speech = Read<Text>(presentation, "ReportSpeech");
            yield return null;
            Assert.AreEqual("여기 부정행위해요!!", speech.text); Assert.IsTrue(speech.transform.parent.gameObject.activeSelf);
            var audio = presentation.GetComponent<AudioSource>(); Assert.IsNotNull(audio.clip); Assert.Greater(audio.clip.length, .5f);
            Assert.AreSame(CookAndRun.Audio.GameAudio.ReactionClip(CookAndRun.Audio.NpcVoice.Male, false), audio.clip,
                "신고는 기존 웅얼거림 음성을 재사용한다.");
            Assert.IsTrue(audio.isPlaying);
            Assert.IsTrue(Read<bool>(movement, "IsMovementBlocked"), "F 신고 음성 중에는 이동을 멈춘다.");
            body.linearVelocity = new Vector2(5, body.linearVelocity.y);
            movement.GetType().GetMethod("FixedUpdate", Flags).Invoke(movement, null);
            Assert.AreEqual(0, body.linearVelocity.x, .001f, "신고 중에는 남아 있던 이동 속도도 멈춘다.");
            Assert.IsFalse(movement.GetComponent<Animator>().GetBool("isWalking"));
            // 코루틴과 LateUpdate의 실행 순서에 영향받지 않도록 같은 모델 시각에 표시를 맞춘다.
            presentation.GetType().GetMethod("LateUpdate", Flags).Invoke(presentation, null);
            var approachingReferee = Read<SpriteRenderer>(presentation, "Referee");
            Assert.IsTrue(approachingReferee.enabled);
            Assert.Greater(approachingReferee.transform.position.x, bossRenderer.transform.position.x,
                "심판은 사장 오른쪽에서 접근한다.");
            float refereeFrom = approachingReferee.transform.position.x;
            double escapeStartedAt = flow.Session.KitchenFoul.ReportElapsedSeconds;
            float escapeStartedX = staff.transform.position.x;
            yield return new WaitForSecondsRealtime(.25f);
            presentation.GetType().GetMethod("LateUpdate", Flags).Invoke(presentation, null);
            Assert.Greater(staff.transform.position.x, escapeFrom + .5f, "신고 직후 직원은 오른쪽으로 달아난다.");
            Assert.That(staff.sprite.rect.center.y, Is.InRange(staff.sprite.texture.height / 3f, staff.sprite.texture.height * 2 / 3f),
                "오른쪽 이동 프레임으로 도주한다.");
            double escapeDelta = flow.Session.KitchenFoul.ReportElapsedSeconds - escapeStartedAt;
            float runSpeed = (float)movement.GetType().GetField("runSpeed").GetValue(movement);
            Assert.AreEqual(escapeDelta * runSpeed * 1.35f, staff.transform.position.x - escapeStartedX, .05f,
                "도주는 조정 전보다 1.5배 빠르게 진행한다.");
            Assert.IsTrue(staff.enabled, "도주 중인 모습을 볼 수 있어야 한다.");
            Assert.AreEqual(Stage5KitchenFoulPhase.RefereeApproaching, flow.Session.KitchenFoul.Phase);
            Assert.Less(approachingReferee.transform.position.x, refereeFrom, "심판은 오른쪽에서 왼쪽으로 접근한다.");
            Assert.AreEqual(escapeDelta * Mathf.Max(1, runSpeed * .9f) * 1.1f,
                refereeFrom - approachingReferee.transform.position.x, .05f,
                "심판은 조정 전 도둑 속도보다 10% 빠른 일정 속도로 접근한다.");
            Capture("EmployeeFleeing");
            body.position += Vector2.right * .5f; Physics2D.SyncTransforms(); yield return null; yield return null;
            var panel = (RectTransform)speech.transform.parent;
            float playerX = Camera.main.WorldToScreenPoint(movement.transform.position).x;
            Assert.Less(Mathf.Abs(panel.position.x - playerX), 80, "신고 말풍선은 이동하는 주인공을 따라간다.");
            yield return Until(() => flow.Session.KitchenFoul.IsPenalized);
            // 모델 Update 다음 LateUpdate에서 카드/사장의 최종 자세가 함께 그려진 뒤 비교한다.
            yield return null; yield return null;
            var referee = Read<SpriteRenderer>(presentation, "Referee"); Assert.IsTrue(referee.enabled);
            Assert.Greater(playerSprite.sortingOrder, referee.sortingOrder, "주인공 달리기 표시는 심판 앞에 보인다.");
            Assert.Greater(playerMesh.sortingOrder, referee.sortingOrder, "주인공 정지 표시는 심판 앞에 보인다.");
            Assert.Greater(referee.transform.position.x, bossRenderer.transform.position.x);
            Assert.IsTrue(referee.flipX, "오른쪽 심판은 카드 포즈에서 왼쪽 사장을 본다.");
            Assert.IsTrue(bossRenderer.flipX, "사장은 오른쪽 심판을 본다.");
            var bossMotion = bossRenderer.GetComponent(Runtime("CookAndRun.Stage5.Stage5CostumeMotion"));
            Assert.IsFalse(Read<bool>(bossMotion, "IsUsingRunFrames"), "경고 중 사장은 달리기 대신 정지 자세로 마주본다.");
            Assert.GreaterOrEqual(flow.Session.KitchenFoul.SecondsRemaining, 4.7);
            var boss = GameObject.Find("Boss Chef").transform;
            Vector3 bossPosition = boss.position; double rival = flow.Session.RivalElapsedSeconds;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(rival, flow.Session.RivalElapsedSeconds, 1e-8); Assert.Less(Vector3.Distance(bossPosition, boss.position), .001f);
            Capture("YellowCard");
            flow.SetPaused(true); double remaining = flow.Session.KitchenFoul.SecondsRemaining;
            yield return new WaitForSecondsRealtime(.15f); Assert.AreEqual(remaining, flow.Session.KitchenFoul.SecondsRemaining);
            flow.SetPaused(false);
            yield return Until(() => !staff.enabled, 10);
            var rivalKitchen = (SpriteRenderer)presentation.GetType().GetField("kitchen", Flags).GetValue(presentation);
            Assert.Greater(staff.transform.position.x, rivalKitchen.bounds.max.x, "직원 전체가 오른쪽 주방 밖까지 빠져나간다.");
            yield return Until(() => !flow.Session.KitchenFoul.IsPenalized, 8);
            yield return new WaitForSecondsRealtime(.15f); Assert.Greater(flow.Session.RivalElapsedSeconds, rival);
            Assert.IsFalse(staff.enabled, "사장 제재가 끝나도 신고된 직원이 다시 나타나지 않는다.");
            yield return Until(() => !Read<bool>(movement, "IsMovementBlocked"), 5);
            Assert.IsFalse(audio.isPlaying, "음성이 끝나면 신고의 이동 제한이 해제된다.");
            Assert.AreEqual(0, flow.Session.CompletedOrders); Assert.AreEqual(0, flow.Session.Wallet);
        }
        finally
        {
            settings.stage5KitchenFoulsEnabled = oldEnabled; settings.stage5FoulFirstDelay = old[0];
            settings.stage5FoulHelpDuration = old[1]; settings.stage5FoulInterval = old[2]; settings.stage5FoulHelpMultiplier = old[3];
            InputSystem.RemoveDevice(keyboard); InputSystem.settings = oldInput; Object.Destroy(testInput);
        }
    }
    static IEnumerator Until(Func<bool> ready, float seconds = 30)
    {
        double end = Time.realtimeSinceStartupAsDouble + seconds;
        while (!ready() && Time.realtimeSinceStartupAsDouble < end)
        {
            GameObject.Find("StudioRulesUnderstood")?.GetComponent<Button>().onClick.Invoke();
            yield return null;
        }
        Assert.IsTrue(ready(), "부정행위 흐름 대기 시간 초과: " + SceneManager.GetActiveScene().name);
    }
    static void Capture(string name)
    {
        var audit = Runtime("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit");
        // 버전 관리 도구가 기존 PNG를 열고 있어도 검증을 막지 않도록 실행 캡처는 Logs에 기록한다.
        audit.GetMethod("CaptureScene").Invoke(null, new object[] { "Logs/Stage5FoulValidation/" + name + ".png", 1280, 720 });
    }
    static float VisibleSpriteHeight(SpriteRenderer renderer)
    {
        // 사장의 달리기 프레임은 투명 여백까지 포함하므로 실제 알파 픽셀의 키로 비교한다.
        var sprite = renderer.sprite; var texture = sprite.texture; var pixels = texture.GetPixels32();
        var rect = sprite.rect; int bottom = int.MaxValue, top = -1;
        for (int y = Mathf.CeilToInt(rect.yMin); y < Mathf.FloorToInt(rect.yMax); y++)
        for (int x = Mathf.CeilToInt(rect.xMin); x < Mathf.FloorToInt(rect.xMax); x++)
            if (pixels[y * texture.width + x].a >= 64) { bottom = Mathf.Min(bottom, y); top = Mathf.Max(top, y); }
        Assert.GreaterOrEqual(top, bottom, "캐릭터에 보이는 픽셀이 있어야 한다.");
        return (top - bottom + 1) / sprite.pixelsPerUnit * Mathf.Abs(renderer.transform.lossyScale.y);
    }
}
