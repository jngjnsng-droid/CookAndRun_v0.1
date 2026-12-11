using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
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

public sealed class Stage5HallPlayTests
{
    [SetUp] public void Save() => TutorialTestActions.BeginSavedProfile(nameof(Stage5HallPlayTests), 63);
    [TearDown] public void Restore() => TutorialTestActions.EndSavedProfile(nameof(Stage5HallPlayTests));
    [UnityTearDown] public IEnumerator Leave() { if (Application.isPlaying) yield return new ExitPlayMode(); }

    [UnityTest]
    public IEnumerator ChoiHoldsWrongBagUntilConfirmationThenReactsOnce()
    {
        if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        foreach (var frame in StudioTestSteps.Frames(PlayHall(false, wrongChoiBag: true))) yield return frame;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator ThreeDoorTriggersRecoveryKeyboardAndGuestButtonsReachImmediateVictory()
    {
        if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        foreach (var frame in StudioTestSteps.Frames(PlayHall(false))) yield return frame;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator MissingTheBagDefenseDeadlineEndsTheRunAtTheSecondDoor()
    {
        if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        foreach (var frame in StudioTestSteps.Frames(PlayHall(true))) yield return frame;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator EarlyTripInputFallsAndWrongPaymentShowsTheGuestsResponse()
    {
        if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        foreach (var frame in StudioTestSteps.Frames(PlayHall(false, true))) yield return frame;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator MissingThirdKickFallsThenCrawlsToTheThirdDoor()
    {
        if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        foreach (var frame in StudioTestSteps.Frames(PlayHall(false, false, true))) yield return frame;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator PracticeSceneSuppliesThreeBagsCompletesAllDoorsAndRestoresProgress()
    {
        if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        foreach (var frame in StudioTestSteps.Frames(PlayHall(false, false, practice: true))) yield return frame;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator PracticeFailureRetriesInDeliveryWithFreshBags()
    {
        if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        foreach (var frame in StudioTestSteps.Frames(RetryPractice())) yield return frame;
        yield return new ExitPlayMode();
    }

    static IEnumerator RetryPractice()
    {
        yield return PlayHall(true, false, practice: true);
        var flow = GameFlowController.Instance;
        var previousRun = Stage1Run.Instance;
        var previousBatch = previousRun.Batch;
        Assert.IsTrue(flow.RetryCurrentStage());
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage5_Delivery_Practice" &&
            Stage1Run.Instance != null && Stage1Run.Instance != previousRun &&
            Stage1Run.Instance.Batch?.Delivery.BagCount == 3 && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.AreNotSame(previousBatch, Stage1Run.Instance.Batch);
        Assert.AreEqual(0, flow.Session.StudioRace.CompletedRooms);
        Assert.IsTrue(flow.IsDeliveryPractice);
        // Until은 나타난 안내를 자동 확인하므로 버튼 재등장이 아니라 복도 준비 완료를 기다린다.
        yield return Until(() => Object.FindFirstObjectByType<StudioDeliveryHall>() != null &&
            flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsFalse(flow.IsDeliveryPractice);
    }

    [UnityTest]
    public IEnumerator DeliveryOrderBoardRestoresTheExistingKitchenBoardOnReturn()
    {
        if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        foreach (var frame in StudioTestSteps.Frames(CheckOrderBoards())) yield return frame;
        yield return new ExitPlayMode();
    }

    static IEnumerator CheckOrderBoards()
    {
        yield return SceneManager.LoadSceneAsync("Stage5_Kitchen");
        yield return Until(() => Stage1Run.Instance?.Batch?.OrderIds.Length == 3 &&
            GameFlowController.Instance.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        var run = Stage1Run.Instance;
        var batch = run.Batch;
        var panel = run.hud.ordersPanel;
        var kitchen = panel.GetComponent<SchoolOrderBoard>();
        Assert.NotNull(kitchen);
        Assert.IsNull(panel.GetComponent<StudioOrderBoard>());
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var kitchenTitle = (Text)typeof(SchoolOrderBoard).GetField("title", flags).GetValue(kitchen);
        Assert.IsTrue(kitchenTitle.gameObject.activeSelf);

        yield return SceneManager.LoadSceneAsync(run.DeliveryScene);
        yield return Until(() => GameObject.Find("StudioRulesUnderstood") != null);
        ClickStudioBriefing();
        yield return Until(() => GameFlowController.Instance.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        run.hud.OpenOrders();
        yield return null;
        var delivery = panel.GetComponent<StudioOrderBoard>();
        Assert.NotNull(delivery, "유지되는 HUD에서도 배달 전용 주문서로 전환해야 한다.");
        var deliveryTitle = (Text)typeof(StudioOrderBoard).GetField("title", flags).GetValue(delivery);
        Assert.IsTrue(deliveryTitle.gameObject.activeSelf);
        Assert.IsFalse(kitchenTitle.gameObject.activeSelf);
        yield return CheckOrderBoardTabInput(run);

        yield return SceneManager.LoadSceneAsync("Stage5_Kitchen");
        yield return Until(() => GameFlowController.Instance.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        run.hud.OpenOrders();
        yield return null;
        Assert.AreSame(batch, run.Batch);
        Assert.AreSame(kitchen, panel.GetComponent<SchoolOrderBoard>());
        Assert.IsTrue(kitchenTitle.gameObject.activeSelf, "주방으로 돌아오면 Test의 기존 주문서를 복원해야 한다.");
        Assert.IsFalse(deliveryTitle.gameObject.activeSelf);
    }

    static IEnumerator CheckOrderBoardTabInput(Stage1Run run)
    {
        var original = InputSystem.settings;
        var settings = Object.Instantiate(original);
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = settings;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();
        try
        {
            int deliveryOrder = run.SelectedOrder;
            yield return Tap(run.hud, keyboard, Key.Q);
            Assert.AreEqual(2, run.ViewedOrderIndex);
            yield return Tap(run.hud, keyboard, Key.E);
            Assert.AreEqual(0, run.ViewedOrderIndex);
            yield return Tap(run.hud, keyboard, Key.E);
            Assert.AreEqual(1, run.ViewedOrderIndex);
            yield return Tap(run.hud, keyboard, Key.E);
            Assert.AreEqual(2, run.ViewedOrderIndex);
            yield return Tap(run.hud, keyboard, Key.E);
            Assert.AreEqual(0, run.ViewedOrderIndex);
            Assert.AreEqual(deliveryOrder, run.SelectedOrder);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = original;
            Object.DestroyImmediate(settings);
        }
    }

    static IEnumerator PlayHall(bool loseBag, bool mistimeAndMispay = false, bool failKick = false, bool practice = false, bool wrongChoiBag = false)
    {

        GameSession originalSession = null;
        bool originallyCleared = false;
        if (practice)
        {
            var originalFlow = GameplayLoadingBridge.BusinessFlow;
            originalSession = originalFlow.Session;
            originallyCleared = originalFlow.IsStageCleared(5);
            yield return SceneManager.LoadSceneAsync("Stage5_Delivery_Practice");
            yield return Until(() => Stage1Run.Instance?.Batch?.Delivery.BagCount == 3 && originalFlow.IsDeliveryPractice);
            Assert.AreEqual("Stage5_Delivery_Practice", Stage1Run.Instance.DeliveryScene);
            Assert.IsFalse(originalFlow.IsStage5OpeningPending);
            Assert.IsFalse(originalFlow.IsStage3OpeningPending);
            Assert.IsFalse(originalFlow.StartStudioDeliveryPractice(), "중복 시작은 봉투나 회차를 초기화하지 않는다.");
        }
        else
        {
            yield return SceneManager.LoadSceneAsync("Stage5_Kitchen");
            yield return Until(() => GameplayLoadingBridge.IsStage5KitchenScene(SceneManager.GetActiveScene().name) &&
                Stage1Run.Instance?.IsStudio == true && Stage1Run.Instance.Batch?.OrderIds.Length == 3 &&
                GameFlowController.Instance.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
            var cookingRun = Stage1Run.Instance;
            // ID 정렬과 포장 순서가 다른 상태로도 주방에서 확인한 봉투 번호를 그대로 사용한다.
            foreach (var id in cookingRun.Batch.OrderIds.Reverse())
            {
                var order = cookingRun.Batch.Delivery.ReadOrder(id);
                Assert.IsTrue(cookingRun.TryReceiveCookedBag(new Bag { id = id, contents = order.expected }, cookingRun.AttemptToken));
                cookingRun.SetBagNote(id, order.destinationId);
            }
            yield return SceneManager.LoadSceneAsync(cookingRun.DeliveryScene);
        }
        var run = Stage1Run.Instance;
        var flow = GameFlowController.Instance;
        yield return Until(() => GameObject.Find("StudioRulesUnderstood") != null);
        ClickStudioBriefing();
        yield return Until(() => flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        var hall = Object.FindFirstObjectByType<StudioDeliveryHall>();
        Assert.NotNull(hall);
        var scene = hall.GetComponent<Stage1DeliveryController>();
        Assert.AreEqual(practice ? "Stage5_Delivery_Practice" : "Stage5_Delivery", scene.gameObject.scene.name);
        Assert.AreEqual(3, scene.doors.Length);
        Assert.AreEqual("StudioHall", Camera.main.GetComponent<Stage1CameraFollow>().map.sprite.texture.name);
        Assert.Greater(scene.doors[0].position.x - scene.player.position.x, 11f);
        Assert.IsFalse(run.hud.TimerRect.gameObject.activeInHierarchy);
        for (int i = 1; i < scene.doors.Length; i++)
            Assert.Greater(scene.doors[i].position.x - scene.doors[i-1].position.x, 19f);
        var race = flow.Session.StudioRace;
        var cast = StudioCast.Load();
        var secretary = hall.transform.Find("경쟁사 비서").GetComponent<SpriteRenderer>();
        var originalSettings = InputSystem.settings;
        var playSettings = Object.Instantiate(originalSettings);
        playSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        playSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = playSettings;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        InputSystem.EnableDevice(keyboard);
        keyboard.MakeCurrent();
        try
        {
            for (int room = 1; room <= 3; room++)
            {
                int slot = room - 1;
                if (room == 1)
                {
                    Assert.IsTrue(run.hud.ToggleOrders());
                    Assert.IsTrue(run.hud.ordersPanel.activeSelf);
                }
                if (room == 1)
                {
                    var back = room == 1 ? cast.secretaryTripBack : cast.secretaryKickBack;
                    Assert.NotNull(back);
                    yield return Until(() => secretary.enabled && (room == 1 ? secretary.sprite.name.StartsWith("TripAndCrawl") : secretary.sprite == back));
                    Assert.Greater(secretary.transform.position.x, scene.player.position.x);
                    if (room == 1)
                    {
                        Assert.AreEqual(3, hall.GetComponentsInChildren<SpriteRenderer>().Count(s => s.name.StartsWith("휘파람 음표")));
                        foreach (var note in hall.GetComponentsInChildren<SpriteRenderer>().Where(s => s.name.StartsWith("휘파람 음표")))
                        {
                            Assert.IsTrue(note.enabled);
                            Assert.AreEqual(0, note.color.r);
                            Assert.AreEqual(0, note.color.g);
                            Assert.AreEqual(0, note.color.b);
                        }
                        CaptureWorld("Whistling");
                    }
                }
                if (room == 2)
                {
                    yield return Until(() => secretary.enabled && secretary.sprite.name.StartsWith("IdolParcelV1_"));
                    var map = Camera.main.GetComponent<Stage1CameraFollow>().map.bounds;
                    float ambushX = map.min.x + map.size.x * 2005f / 4344;
                    // 비서는 복도 초기화 때의 서 있는 키로 배치된다. 현재 걷기 프레임의 높이와 비교하지 않는다.
                    float height = (float)typeof(StudioDeliveryHall).GetField("worldHeight",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(hall);
                    float plantX = ambushX - height * 3.25f;
                    Assert.That(secretary.transform.position.x, Is.EqualTo(plantX).Within(.01f));
                    Assert.Less(secretary.transform.position.x, scene.doors[1].position.x - 5);
                    var danceFrame = secretary.sprite;
                    yield return Until(() => secretary.sprite != danceFrame);
                    scene.playerBody.position = new Vector2(plantX - 2.5f, scene.playerBody.position.y);
                    scene.player.position = new Vector3(plantX - 2.5f, scene.player.position.y, scene.player.position.z);
                    yield return Until(() => Camera.main.WorldToViewportPoint(secretary.bounds.center).x < .85f);
                    CaptureWorld("IdolDance");
                    scene.playerBody.position = new Vector2(plantX + height * .6f, scene.playerBody.position.y);
                    scene.player.position = new Vector3(plantX + height * .6f, scene.player.position.y, scene.player.position.z);
                    yield return null;
                    Assert.AreEqual(Stage5RacePhase.AwaitingEncounter, race.Phase, "춤추는 직원을 지나쳐도 방해를 시작하지 않는다.");
                    Assert.IsFalse(hall.IsParcelApproaching);
                    Assert.That(secretary.transform.position.x, Is.EqualTo(plantX).Within(.01f));
                }
                // 실제 바닥과 양끝 경계를 통과해 방해 구역까지 이동한다.
                float approachDeadline = Time.realtimeSinceStartup + 20;
                int chaseFrames = 0;
                float mapAmbushX() { var map = Camera.main.GetComponent<Stage1CameraFollow>().map.bounds; return map.min.x + map.size.x * 2005f / 4344; }
                float chasePlayerX = 0, chaseGap = 0;
                while (race.Phase == Stage5RacePhase.AwaitingEncounter && Time.realtimeSinceStartup < approachDeadline)
                {
                    if (room == 2 && hall.IsParcelApproaching)
                    {
                        chaseFrames++;
                        Assert.IsTrue(scene.playerMovement.enabled, "봉투 급습 중에도 실제 이동을 유지한다.");
                        Assert.GreaterOrEqual(scene.player.position.x, mapAmbushX());
                        Assert.Less(secretary.transform.position.x, scene.player.position.x);
                        Assert.That(secretary.sprite.name, Does.StartWith("StaffFleeV1_2_"));
                        Assert.IsFalse(race.ParcelTug.Encountered, "손이 닿기 전에는 쟁탈 입력을 처리하지 않는다.");
                        if (chaseFrames == 2) CaptureWorld("ParcelAmbushRun");
                    }
                    if (room == 3 && hall.IsKickApproaching)
                    {
                        if (chaseFrames == 0) { chasePlayerX = scene.player.position.x; chaseGap = scene.player.position.x - secretary.transform.position.x; }
                        chaseFrames++;
                        Assert.IsTrue(scene.playerMovement.enabled, "직원이 달려오는 동안 플레이어 이동 컴포넌트를 끄지 않는다.");
                        Assert.IsTrue(flow.CanAcceptActions, "직원이 접근하는 동안 기존 걷기/달리기 흐름을 유지한다.");
                        Assert.That(Camera.main.orthographicSize, Is.EqualTo(4.9f / Camera.main.aspect).Within(.03f));
                        Assert.That(secretary.sprite.name, Does.StartWith("StaffFleeV1_3_"));
                    }
                    var position = scene.playerBody.position;
                    position.x = Mathf.MoveTowards(position.x, scene.doors[slot].position.x, 5 * Time.fixedDeltaTime);
                    scene.playerBody.MovePosition(position);
                    yield return new WaitForFixedUpdate();
                }
                Assert.AreEqual(Stage5RacePhase.Encounter, race.Phase, $"제{room}대기실 접근");
                if (room == 2)
                {
                    Assert.Greater(chaseFrames, 2, "왼쪽에서 달려오는 실제 프레임이 있어야 한다.");
                    Assert.IsFalse(hall.IsParcelApproaching);
                    Assert.Less(secretary.transform.position.x, scene.player.position.x);
                }
                if (room == 3)
                {
                    Assert.Greater(chaseFrames, 2, "달려오는 동안 실제 이동 프레임을 보장한다.");
                    Assert.Greater(scene.player.position.x, chasePlayerX + .1f, "주인공이 추격 중에도 앞으로 이동했다.");
                    Assert.Less(scene.player.position.x - secretary.transform.position.x, chaseGap, "이동 중인 주인공과의 실제 거리가 줄어들어야 연출을 시작한다.");
                    Assert.IsFalse(hall.IsKickApproaching);
                    CaptureWorld("MovingKickApproach");
                }
                Assert.IsFalse(scene.playerMovement.enabled);
                Assert.IsFalse(run.hud.ordersPanel.activeSelf, "강제 방해가 시작되면 펼쳐 둔 주문창을 닫는다.");
                Assert.IsFalse(run.hud.ToggleOrders());
                var canvas = scene.view.GetComponentInParent<Canvas>().rootCanvas.transform;
                var cue = canvas.Find("StudioDoorCue");
                var prompt = cue.Find("현관 상호작용").GetComponent<Image>();
                Assert.IsFalse(prompt.gameObject.activeInHierarchy);
                Assert.IsFalse(cue.GetComponent<DeliveryPixelButton>().raycastTarget);
                var idle = room == 1 ? cast.secretaryTripIdle : room == 2 ? cast.secretaryIdol : cast.secretaryKickIdle;
                Assert.NotNull(idle);
                var presentation = scene.player.GetComponent<DeliveryCharacterPresentation>();
                var courier = presentation != null && presentation.display != null ?
                    presentation.display : scene.player.GetComponent<SpriteRenderer>();
                float sizeRatio = secretary.bounds.size.y / (courier.bounds.size.y * .83f);
                if (room != 3) Assert.That(sizeRatio, Is.InRange(room != 1 ? .93f : .99f, 1.05f), "투명 여백을 제외한 비서의 실제 서 있는 키");
                float shoe = secretary.bounds.min.y;
                float floor = courier.bounds.min.y + courier.bounds.size.y * .12f;
                if (room != 3) Assert.That(shoe, Is.EqualTo(floor).Within(.04f), "비서와 배달원 신발이 같은 복도 바닥에 놓여야 한다.");
                else
                {
                    Assert.That(secretary.sprite.name, Does.StartWith("KickCounterV1_"));
                    Assert.Less(secretary.transform.position.x, scene.player.position.x, "세 번째 직원은 뒤쪽 왼편에서 달려온다.");
                    Assert.That(scene.playerBody.position.x - secretary.transform.position.x,
                        Is.InRange(courier.bounds.size.y * .83f * 1.5f, courier.bounds.size.y * .83f * 2), "따라잡은 가까운 거리에서 날아차기를 시작한다.");
                }
                var inputCue = cue.Find("F 키캡");
                yield return Until(() => room == 2 ? race.ParcelTug.Encountered && cue.gameObject.activeInHierarchy : inputCue.gameObject.activeInHierarchy);
                var marker = (RectTransform)cue.Find("조작 게이지/현재 위치");
                var label = cue.Find("동작").GetComponent<Text>();
                float Pointer() => marker.anchoredPosition.x / 410f + .5f;
                if (room != 2) Assert.IsTrue(canvas.Find("StudioActionKey").gameObject.activeInHierarchy);
                if (room == 1 && loseBag)
                {
                    yield return Until(() => label.text.Contains("3 / 3") && Pointer() >= .57f && Pointer() <= .67f);
                    yield return Tap(hall,keyboard,Key.F);
                    Assert.AreEqual(Stage5RacePhase.Encounter,race.Phase);
                    yield return Until(() => hall.CourierLift > .18f);
                    var suit = scene.player.Find("Stage5 Costume");
                    Assert.That(suit.GetComponent<SpriteRenderer>().sprite.name, Does.StartWith("ProtagonistRun"));
                    yield return Until(() => race.Phase == Stage5RacePhase.AwaitingDelivery);
                }
                else if (room == 1)
                {
                    yield return Until(() => secretary.sprite.name == "TripAndCrawl11");
                    if (mistimeAndMispay)
                    {
                        Assert.Less(Pointer(), .48f);
                        yield return Tap(hall, keyboard, Key.F);
                        Assert.IsFalse(hall.ShowingFaceplant, "일찍 실패해도 직원의 발에 닿기 전에는 넘어지지 않는다.");
                    }
                    else yield return Until(() => label.text.Contains("3 / 3"));
                    yield return Until(() => hall.ShowingFaceplant);
                    var groundArt = hall.transform.Find("얼굴부터 착지").GetComponent<SpriteRenderer>();
                    AssertNormalCourierColor(groundArt, courier);
                    Assert.AreEqual("CourierGroundV8_0", groundArt.sprite.name, "발 접촉 순간 낙법을 처음부터 시작한다.");
                    Assert.That(groundArt.bounds.max.x - secretary.bounds.min.x,
                        Is.InRange(-secretary.bounds.size.x * .1f, secretary.bounds.size.x * .2f),
                        "직원의 뻗은 신발 앞에서 주인공의 앞발이 겹친 뒤에만 넘어져야 한다.");
                    CaptureWorld("TripContact");
                    yield return Until(() => groundArt.sprite.name == "CourierGroundV8_3" || groundArt.sprite.name == "CourierGroundV8_4" || groundArt.sprite.name == "CourierGroundV8_5");
                    CaptureWorld("Falling");
                    yield return Until(() => race.Phase == Stage5RacePhase.Recovering);
                    Assert.That(secretary.sprite.name, Does.StartWith("StaffFleeV1_1_"), "넘어진 뒤 같은 의상의 실제 달리기 프레임으로 도망간다.");
                    double recoveryStarted = flow.Session.ElapsedSeconds;
                    double rivalAtFall = flow.Session.RivalProgress01;
                    hall.OpenDoor();
                    Assert.IsNull(Object.FindFirstObjectByType<StudioFirstPersonHandOff>());
                    yield return Until(() => hall.ShowingFaceplant);
                    Assert.IsTrue(hall.ShowingFaceplant);
                    Assert.AreEqual("CourierGroundV8_5", groundArt.sprite.name, "회복 진입 때 낙법 앞부분으로 되감지 않는다.");
                    Assert.IsNull(hall.transform.Find("앞니 1"));
                    Assert.IsFalse(hall.transform.Find("배달 음식 봉투").GetComponent<SpriteRenderer>().enabled);
                    float splatHeight = groundArt.bounds.size.y;
                    CaptureWorld("Splat");
                    AssertNormalCourierColor(groundArt, courier);
                    var exitFrames = new System.Collections.Generic.HashSet<string>();
                    float previousExitX = secretary.transform.position.x;
                    float exitDeadline = Time.realtimeSinceStartup + 3;
                    bool capturedRise = false, checkedExit = false;
                    while ((secretary.enabled || race.Phase == Stage5RacePhase.Recovering) && Time.realtimeSinceStartup < exitDeadline)
                    {
                        if (flow.Session.ElapsedSeconds - recoveryStarted < .95)
                            Assert.AreEqual("CourierGroundV8_5", groundArt.sprite.name, "착지 후 약 1초 동안 엎드린 자세를 유지한다.");
                        if (secretary.enabled)
                        {
                            Assert.IsFalse(secretary.flipX, "오른쪽 도주 원화를 뒤집지 않는다.");
                            Assert.GreaterOrEqual(secretary.transform.position.x, previousExitX);
                            previousExitX = secretary.transform.position.x;
                            if (exitFrames.Add(secretary.sprite.name) && exitFrames.Count == 2) CaptureWorld("FleeRight");
                        }
                        else if (!checkedExit)
                        {
                            Assert.Greater(secretary.bounds.min.x, Camera.main.transform.position.x + Camera.main.orthographicSize * Camera.main.aspect,
                                "몸 전체가 카메라 밖에 나간 뒤에만 숨겨야 한다.");
                            checkedExit = true;
                        }
                        if (!capturedRise && (groundArt.sprite.name.EndsWith("_8") || groundArt.sprite.name.EndsWith("_9")))
                        { CaptureWorld("PushUp"); capturedRise = true; }
                        yield return null;
                    }
                    Assert.IsFalse(secretary.enabled, "화면 오른쪽으로 완전히 빠져나가야 한다.");
                    Assert.GreaterOrEqual(exitFrames.Count, 2, "정지 원화를 미끄러뜨리지 않고 달리기 동작을 재생한다.");
                    Assert.IsTrue(capturedRise, "단축된 회복에도 몸을 일으키는 중간 동작을 거쳐야 한다.");
                    yield return Until(() => race.Phase == Stage5RacePhase.AwaitingDelivery);
                    Assert.That(flow.Session.ElapsedSeconds - recoveryStarted, Is.InRange(1.75, 2.3), "엎드림 1초 이후 몸을 일으키고 이동으로 전환한다.");
                    Assert.That(flow.Session.RivalProgress01, Is.GreaterThan(rivalAtFall));
                    yield return null;
                    Assert.IsTrue(race.IsCrawling);
                    Assert.IsTrue(hall.ShowingFaceplant, "회복 시간이 끝나도 전용 네 발 자세를 유지한다.");
                    Assert.IsTrue(scene.playerMovement.enabled, "문까지 이동 입력을 받는다.");
                    var prone = hall.transform.Find("얼굴부터 착지").GetComponent<SpriteRenderer>();
                    Assert.That(prone.sprite.name, Does.StartWith("CourierGroundV8_1"));
                    Assert.Greater(prone.bounds.size.y, splatHeight * 1.08f, "납작한 포복 대신 손·무릎으로 몸을 들어야 한다.");
                    Assert.Less(prone.bounds.size.y, courier.bounds.size.y * .95f,
                        "기는 프레임에 다음 행의 모자 조각이 섞이면 안 된다.");
                    CaptureWorld("Crawling");
                    AssertNormalCourierColor(prone, courier);
                    var movement = scene.playerMovement;
                    var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                    movement.GetType().GetField("moveX", flags).SetValue(movement, 1f);
                    float walk = (float)movement.GetType().GetField("walkSpeed").GetValue(movement);
                    float runSpeed = (float)movement.GetType().GetField("runSpeed").GetValue(movement);
                    movement.GetType().GetField("currentSpeed", flags).SetValue(movement, runSpeed);
                    movement.GetType().GetMethod("FixedUpdate", flags).Invoke(movement, null);
                    float scale = (float)movement.GetType().GetProperty("MovementSpeedScale").GetValue(movement);
                    Assert.That(scene.playerBody.linearVelocity.x, Is.EqualTo(walk * .30f * scale).Within(.0001f),
                        "달리기 입력이어도 기어가는 속도를 유지한다.");
                    movement.GetType().GetField("moveX", flags).SetValue(movement, 0f);
                    scene.playerBody.linearVelocity = Vector2.zero;
                    for (int step = 0; step < 3; step++)
                    { scene.playerBody.position += Vector2.right * prone.bounds.size.y * .08f; yield return null; }
                    scene.playerBody.linearVelocity = Vector2.right * .1f;
                    typeof(StudioDeliveryHall).GetMethod("UpdateCrawl", flags).Invoke(hall, null);
                    var sweat = hall.transform.Find("튜토리얼 달리기 땀").GetComponent<SpriteRenderer>();
                    Assert.IsTrue(sweat.enabled);
                    Assert.AreSame(StudioCast.Load().tutorialRunSweatSource, sweat.sprite.texture, "생성한 물방울 대신 튜토리얼 원본을 직접 사용한다.");
                    Assert.AreEqual("Player_Sprite_run0", sweat.sprite.texture.name);
                    Assert.IsNull(hall.transform.Find("기어가기 땀 0"), "종전의 분사형 물방울은 만들지 않는다.");
                    CaptureWorld("SweatingCrawl");
                    scene.playerBody.linearVelocity = Vector2.zero;
                }
                else if (room == 2)
                {
                    var pullCourier = hall.transform.Find("얼굴부터 착지").GetComponent<SpriteRenderer>();
                    Assert.That(secretary.sprite.name, Does.StartWith("IdolParcelV1_"));
                    Assert.That(pullCourier.sprite.name, Does.StartWith("IdolParcelV1_"));
                    Assert.IsTrue(pullCourier.enabled);
                    Assert.IsTrue(secretary.flipX);
                    Assert.IsTrue(pullCourier.flipX);
                    Assert.Less(secretary.bounds.center.x, pullCourier.bounds.center.x, "쟁탈 중 직원은 왼쪽, 주인공은 오른쪽이다.");
                    Assert.AreEqual(Color.white, pullCourier.color);
                    var parcel = hall.transform.Find("배달 음식 봉투").GetComponent<SpriteRenderer>();
                    Assert.AreSame(scene.view.art.Food("bag"), parcel.sprite, "배달 가방 전체 대신 기존 음식 종이 봉투 한 개를 쟁탈한다.");
                    Assert.Greater(parcel.bounds.min.y, floor - .02f, "봉투는 손 높이에 들며 바닥에 파묻히지 않는다.");
                    Assert.That(cue.Find("동작").GetComponent<Text>().text, Does.Contain("봉투"));
                    var gaugeTrack = (RectTransform)cue.Find("조작 게이지");
                    var gaugeFill = (RectTransform)gaugeTrack.Find("목표 구간");
                    Assert.AreEqual(new Vector2(480, 24), gaugeTrack.sizeDelta);
                    Assert.IsFalse(marker.gameObject.activeSelf, "3번과 같은 충전 막대에는 남은 시간 포인터가 없다.");
                    Assert.AreEqual(new Vector2(.5f, 1), ((RectTransform)cue).anchorMax);
                    Assert.That(gaugeFill.sizeDelta.x / 480, Is.EqualTo(race.ParcelTug.Gauge / 100).Within(.001));
                    CaptureWorld("ParcelTug");
                    if (loseBag)
                    {
                        yield return Until(() => race.Phase == Stage5RacePhase.BagLost);
                        Assert.IsTrue(run.Ended);
                        Assert.IsFalse(flow.Session.LastResult.Passed);
                        Assert.AreEqual("배달 봉투를 빼앗겼어요!", flow.Session.LastResult.FailureReason);
                        Assert.AreEqual(1, race.CompletedRooms);
                        yield break;
                    }
                    for (int i = 0; i < 7; i++) yield return TapParcel(keyboard);
                    Assert.AreEqual(Stage5RacePhase.Encounter,race.Phase);
                    Assert.That(race.ParcelTug.Gauge, Is.GreaterThan(50).And.LessThan(100));
                    for (int i = 0; i < 30 && race.ParcelTug.Active; i++) yield return TapParcel(keyboard);
                    Assert.IsTrue(race.ParcelTug.Won);
                    yield return Until(() => race.Phase == Stage5RacePhase.AwaitingDelivery);
                }
                else
                {
                    Assert.That(secretary.sprite.name, Does.StartWith("KickCounterV1_"), "날아차기 시작부터 게이지가 보인다.");
                    float playerX = Camera.main.WorldToViewportPoint(scene.player.position).x;
                    Assert.That(playerX, Is.InRange(.1f, .85f), "회피 타이밍에 주인공이 사장 게이지에 가려지면 안 된다.");
                    if (failKick)
                    {
                        yield return Tap(hall, keyboard, Key.F);
                        Assert.IsFalse(hall.ShowingFaceplant, "일찍 실패해도 신발이 닿기 전에는 넘어지지 않는다.");
                        yield return Until(() => hall.ShowingFaceplant);
                        var ground = hall.transform.Find("얼굴부터 착지").GetComponent<SpriteRenderer>();
                        Assert.That(ground.sprite.name, Does.StartWith("CourierGroundV8_"));
                        CaptureWorld("ThirdKickImpact");
                        yield return Until(() => race.Phase == Stage5RacePhase.Recovering);
                        Assert.IsTrue(race.IsCrawling);
                        Assert.AreEqual("CourierGroundV8_5", ground.sprite.name);
                        CaptureWorld("ThirdKickSplat");
                        double holdStart = flow.Session.ElapsedSeconds;
                        while (flow.Session.ElapsedSeconds - holdStart < .94)
                        {
                            Assert.AreEqual("CourierGroundV8_5", ground.sprite.name, "1초 엎드림을 유지한다.");
                            yield return null;
                        }
                        yield return Until(() => race.Phase == Stage5RacePhase.AwaitingDelivery);
                        Assert.IsTrue(race.IsCrawling);
                        yield return Until(() => scene.playerMovement.enabled && ground.sprite.name.StartsWith("CourierGroundV8_1"));
                        Assert.That(ground.sprite.name, Does.StartWith("CourierGroundV8_1"));
                        CaptureWorld("ThirdKickCrawl");
                    }
                    else
                    {
                        yield return Tap(hall, keyboard, Key.Space);
                        Assert.IsFalse(hall.ShowingFaceplant, "Space는 회피·반격 입력으로 사용하지 않는다.");
                        Assert.AreEqual(Stage5RacePhase.Encounter, race.Phase);
                        yield return Until(() => Pointer() >= .66f && Pointer() <= .75f);
                        Assert.Less(Camera.main.orthographicSize, 4.9f / Camera.main.aspect);
                        Assert.IsFalse(cue.Find("Space 키캡").gameObject.activeSelf);
                        Assert.AreEqual("F", canvas.Find("StudioActionKey/키 바탕/조작 키").GetComponent<Text>().text);
                        CaptureWorld("ThirdKickGauge");
                        double counterStarted = flow.Session.ElapsedSeconds;
                        yield return Tap(hall, keyboard, Key.F);
                        var counterBubble = canvas.Find("StudioCounterSpeech").GetComponent<Image>();
                        var counterLine = counterBubble.GetComponentInChildren<Text>(true);
                        yield return Until(() => counterBubble.gameObject.activeInHierarchy);
                        Assert.AreEqual("이제 적당히 해!", counterLine.text);
                        Assert.AreSame(StudioCast.Load().counterSpeechBubble, counterBubble.sprite.texture, "꼬리 있는 기존 말풍선 원본을 사용한다.");
                        Assert.LessOrEqual(counterLine.preferredWidth, counterLine.rectTransform.rect.width);
                        Assert.IsFalse(cue.gameObject.activeInHierarchy, "일반 안내 패널 대신 별도 말풍선을 표시한다.");
                        yield return Until(() => hall.CourierLift > .04f);
                        yield return Until(() => flow.Session.ElapsedSeconds - counterStarted >= .9);
                        Assert.Less(Camera.main.orthographicSize, 4.9f / Camera.main.aspect * .75f, "슬로우 반격 동작을 줌인 상태에서 충분히 보여준다.");
                        Assert.IsTrue(counterBubble.gameObject.activeInHierarchy);
                        Assert.That(secretary.transform.localRotation, Is.EqualTo(Quaternion.identity), "명중 전에 직원을 날려 보내지 않는다.");
                        CaptureWorld("CounterKick");
                        CaptureWithUi(canvas.GetComponent<Canvas>(), "SlowCounterSpeech");
                        yield return Until(() => secretary.sprite.name.StartsWith("KickCounterV1_1") &&
                            Quaternion.Angle(secretary.transform.localRotation, Quaternion.identity) > 5);
                        Assert.That(Camera.main.orthographicSize, Is.EqualTo(4.9f / Camera.main.aspect).Within(.02f), "명중 순간 기존 배달 카메라로 복귀한다.");
                        Assert.GreaterOrEqual(flow.Session.ElapsedSeconds - counterStarted, 1.15, "느린 반격 준비 뒤 실제 발차기 명중에 줌아웃한다.");
                        Assert.IsTrue(counterBubble.gameObject.activeInHierarchy, "명중 뒤에도 대사가 유지된다.");
                        CaptureWorld("CounterSpin");
                        float previousX = secretary.transform.position.x;
                        float spinningDeadline = Time.realtimeSinceStartup + 5;
                        while (secretary.enabled && Time.realtimeSinceStartup < spinningDeadline)
                        {
                            Assert.LessOrEqual(secretary.transform.position.x, previousX + .001f);
                            previousX = secretary.transform.position.x;
                            yield return null;
                        }
                        Assert.IsFalse(secretary.enabled, "몸 전체가 왼쪽 밖으로 날아가야 끝난다.");
                        Assert.Less(secretary.bounds.max.x, Camera.main.transform.position.x - Camera.main.orthographicSize * Camera.main.aspect);
                        yield return Until(() => race.Phase == Stage5RacePhase.AwaitingDelivery);
                        Assert.GreaterOrEqual(flow.Session.ElapsedSeconds - counterStarted, 1.6, "슬로우 준비와 정상 착지까지 이어진다.");
                    }
                }
                if (room != 3 || failKick) Assert.That(secretary.sprite.name, Does.StartWith("StaffFleeV1_" + room + "_"), $"제{room}대기실 의상별 달리기 도주");
                if (room == 2)
                {
                    Assert.IsTrue(secretary.flipX, "아이돌 직원은 왼쪽을 보고 도망간다.");
                    float exitX = secretary.transform.position.x;
                    int exitFrame = Time.frameCount;
                    yield return Until(() => Time.frameCount > exitFrame + 2);
                    Assert.Less(secretary.transform.position.x, exitX, "2대기실 도주는 왼쪽이다.");
                    CaptureWorld("IdolFleeLeft");
                }
                Assert.AreEqual(Stage5RacePhase.AwaitingDelivery, race.Phase,
                    $"제{room}대기실 방해 통과, 현재 안내 {GameObject.Find("StudioDoorCue/동작")?.GetComponent<Text>().text}");
                // QTE는 문보다 앞에서 시작한다. 통과 후 문까지 걸어가서 F를 누른다.
                scene.playerBody.position = scene.doors[slot].position;
                scene.player.position = new Vector3(scene.doors[slot].position.x, scene.player.position.y, scene.player.position.z);
                int approachFrame = Time.frameCount;
                yield return Until(() => Time.frameCount > approachFrame && flow.CanAcceptActions);
                yield return Until(() => prompt.gameObject.activeInHierarchy);
                Assert.AreSame(scene.view.assetPack.prompt.normal, prompt.sprite);
                Assert.AreEqual(new Vector2(340, 64), prompt.rectTransform.sizeDelta);
                Assert.IsFalse(prompt.raycastTarget);
                yield return Tap(hall, keyboard, Key.F);
                var guest = Object.FindFirstObjectByType<StudioFirstPersonHandOff>();
                Assert.NotNull(guest, $"제{room}대기실 F 응대: 플레이어 {scene.player.position.x:F2}, 문 {scene.doors[slot].position.x:F2}, " +
                    $"안내 {GameObject.Find("StudioDoorCue/동작")?.GetComponent<Text>().text}, " +
                    $"주문창 {run.hud.ordersPanel.activeSelf}, 단계 {race.Phase}, 행동 가능 {flow.CanAcceptActions}");
                var order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[room - 1]);
                bool wrongBag = wrongChoiBag && room == 2;
                var delivery = run.Batch.Delivery;
                var chosenId = wrongBag ? delivery.PackedBagIds.First(id =>
                    DeliveryJudge.CompareFood(order, delivery.ReadBag(id).contents).Count > 0) : order.orderId;
                var contents = delivery.ReadBag(chosenId).contents;
                int bagIndex = Array.IndexOf(delivery.PackedBagIds, chosenId) + 1;
                Assert.Greater(bagIndex, 0);
                yield return Until(() => !run.hud.travel.gameObject.activeInHierarchy);
                Assert.IsNull(run.hud.HeaderRect);
                Assert.IsFalse(run.hud.ToggleOrders());
                if (room == 2)
                {
                    var swinging = guest.transform.Find("Desk/StudioScene/Doorway/DoorLeaf").GetComponent<RawImage>();
                    yield return Until(() => swinging.uvRect.x > 0);
                    CaptureWithUi(canvas.GetComponent<Canvas>(), "ChoiDoorOpening");
                }
                yield return Until(() => guest.transform.Find("Desk/DeliveryBags").gameObject.activeInHierarchy);
                Assert.IsTrue(guest.transform.Find("Desk/Receipt").gameObject.activeInHierarchy);
                var speech = guest.transform.Find("Desk/StudioScene/Reaction").GetComponentInChildren<Text>();
                CheckGuestTextBounds(guest, speech);
                Assert.That(speech.text, Does.Contain(room == 1 ? "기자 회견" : room == 2 ? "손을 내릴게요" : "저 잘 보이시죠?"));
                var leaf=guest.transform.Find("Desk/StudioScene/Doorway/DoorLeaf");
                Assert.AreEqual(Vector3.one, leaf.localScale, "문을 가로로 찌그러뜨리지 않는다.");
                var doorImage = leaf.GetComponent<RawImage>();
                Assert.AreEqual(room == 2 ? "ChoiDoorHinge" : "StudioDoorsV4", doorImage.texture.name, "얇은 옆면과 작은 경첩을 그린 열림 원화를 사용한다.");
                Assert.That(doorImage.uvRect.x, Is.EqualTo(room == 2 ? 7f / 8 : 940f / 1254).Within(.001f), "최종 열림 컷을 표시한다.");
                Assert.IsNull(leaf.GetComponent<BaseMeshEffect>(), "한 장의 문을 메시로 납작하게 투영하지 않는다.");
                Assert.IsFalse(leaf.GetComponent<RawImage>().maskable, "바깥으로 열린 문을 출입구 마스크로 자르지 않는다.");
                var resident = guest.transform.Find("Desk/StudioScene/Doorway/Resident").GetComponent<RawImage>();
                if (room == 2)
                {
                    Assert.AreEqual("ChoiDeliveryPoses", resident.texture.name);
                    Assert.AreEqual(0, ChoiFrame(resident));
                    var opening = (RectTransform)resident.transform.parent;
                    Assert.NotNull(opening.GetComponent<RectMask2D>());
                    Assert.AreEqual(opening.rect.size, resident.rectTransform.rect.size);
                    CaptureWithUi(canvas.GetComponent<Canvas>(), "ChoiStanding");
                }
                CheckGaugeClearance((RectTransform)guest.transform.Find("Desk/DeliveryBags"));
                if (room == 1)
                {
                    // 먼저 잘못 고른 뒤 되돌아가거나 응대를 취소해도 봉투/정산이 변하지 않는다.
                    int originalBags = run.Batch.Delivery.BagCount;
                    Assert.IsTrue(guest.transform.Find("Desk/Contents").gameObject.activeInHierarchy);
                    Assert.IsTrue(guest.transform.Find("Desk/DeliveryBags/Bag1/SelectedCheck").gameObject.activeSelf);
                    Assert.IsFalse(guest.GetComponentInChildren<StudioPaymentView>(true).IsOpen);
                    yield return Tap(guest, keyboard, Key.RightArrow);
                    var secondBag = guest.transform.Find("Desk/DeliveryBags/Bag2");
                    Assert.IsTrue(secondBag.Find("Selection").gameObject.activeSelf);
                    Assert.IsTrue(secondBag.Find("SelectedCheck").gameObject.activeSelf);
                    Assert.IsNull(secondBag.Find("DeliveryKeyboardFocus"));
                    Assert.IsTrue(guest.transform.Find("Desk/Contents").gameObject.activeInHierarchy);
                    yield return Tap(guest, keyboard, Key.LeftArrow);
                    Assert.IsFalse(secondBag.Find("SelectedCheck").gameObject.activeSelf);
                    Assert.IsTrue(guest.transform.Find("Desk/DeliveryBags/Bag1/SelectedCheck").gameObject.activeSelf);
                    Click(guest, "Bag" + bagIndex);
                    Click(guest, "Review");
                    Click(guest, "Cash");
                    Click(guest, "Back");
                    Click(guest, "Close");
                    yield return Until(() => run.hud.travel.gameObject.activeInHierarchy);
                Assert.IsNull(run.hud.HeaderRect);
                    Assert.AreEqual(originalBags, run.Batch.Delivery.BagCount);
                    Assert.IsFalse(run.Batch.Delivery.IsCompleted(order.orderId));
                    yield return Tap(hall, keyboard, Key.F);
                    guest = Object.FindFirstObjectByType<StudioFirstPersonHandOff>();
                    Assert.NotNull(guest);
                    yield return Until(() => guest.transform.Find("Desk/DeliveryBags").gameObject.activeInHierarchy);
                }
                Click(guest, "Bag" + bagIndex);
                yield return null;
                Assert.IsTrue(guest.transform.Find("Desk/Contents").gameObject.activeInHierarchy);
                var rows=guest.transform.Find("Desk/Contents");
                var selectionDesk=(RectTransform)rows.parent;
                var bagBounds=DeliveryUiLayout.Bounds((RectTransform)selectionDesk.Find("DeliveryBags"),selectionDesk);
                var contentsBounds=DeliveryUiLayout.Bounds((RectTransform)rows,selectionDesk);
                Assert.That(bagBounds.xMin-selectionDesk.rect.xMin,Is.EqualTo(16).Within(.5f));
                Assert.That(bagBounds.yMin-selectionDesk.rect.yMin,Is.EqualTo(16).Within(.5f));
                Assert.Greater(contentsBounds.xMin,bagBounds.xMax);
                Assert.Greater(contentsBounds.width,250);
                var requestsBounds=DeliveryUiLayout.Bounds((RectTransform)selectionDesk.Find("Receipt"),selectionDesk);
                Assert.Greater(bagBounds.height / selectionDesk.rect.height,.30f);
                Assert.Less(bagBounds.yMax,requestsBounds.yMin);
                if(room!=3) Assert.IsFalse(contentsBounds.Overlaps(
                    DeliveryUiLayout.Bounds((RectTransform)selectionDesk.Find("StudioScene/Doorway"),selectionDesk)));
                Assert.AreSame(scene.view.assetPack.contentsPanel, rows.GetComponent<Image>().sprite);
                Assert.AreSame(scene.view.assetPack.bagPanel, guest.transform.Find("Desk/DeliveryBags").GetComponent<Image>().sprite);
                Assert.AreEqual("CookAndRun/Stage5 Delivery Panel", rows.GetComponent<Image>().material.shader.name);
                var bagSlot=guest.transform.Find("Desk/DeliveryBags/Bag"+bagIndex);
                Assert.IsTrue(bagSlot.Find("SelectedCheck").gameObject.activeSelf);
                Assert.AreEqual(practice ? "봉투 "+bagIndex : run.ReadBagNote(chosenId), bagSlot.Find("BagTag").GetComponentInChildren<Text>().text);
                if(!practice) Assert.That(rows.GetComponentsInChildren<Text>().Select(text=>text.text),
                    Does.Contain("봉투 "+bagIndex+" · "+run.ReadBagNote(chosenId)), "주방 메모는 슬롯과 내용 제목에 함께 표시한다.");
                CaptureWithUi(((RectTransform)guest.transform).GetComponentInParent<Canvas>(), "SharedBagContentsRoom"+room);
                int icons=rows.GetComponentsInChildren<Image>().Count(image=>image.name=="Icon" && image.sprite!=null);
                Assert.AreEqual(contents.foods.Count+contents.burgers.Sum(b=>b.ingredients.Count),icons,
                    string.Join(", ", rows.GetComponentsInChildren<Image>(true).Where(image=>image.name=="Icon" && image.sprite==null)
                        .Select(image=>image.transform.parent.GetComponentInChildren<Text>().text)));
                bool cash = order.payment == DeliveryPayment.Cash;
                if (mistimeAndMispay)
                {
                    Click(guest, "Review");
                    Click(guest, cash ? "Prepaid" : "Cash");
                    yield return null;
                    Click(guest, "Prepaid");
                    yield return Until(() => guest != null && guest.transform.Find("Desk/StudioScene/Reaction").gameObject.activeInHierarchy);
                    Assert.That(guest.transform.Find("Desk/StudioScene/Reaction").GetComponentInChildren<Text>().text, Does.Contain("계산이 안 맞는데"));
                    Assert.AreEqual(Stage5RacePhase.WrongDelivery, race.Phase);
                    yield break;
                }
                var deliveryHands = guest.transform.Find("Desk/StudioScene/CourierHands").GetComponent<Image>();
                var sharedHands = scene.firstPerson.stage1Art.playerHands;
                var handFrames = new System.Collections.Generic.HashSet<Sprite>();
                bool capturedHandoff = false;
                void SampleDeliveryHands()
                {
                    if (!deliveryHands.gameObject.activeInHierarchy) return;
                    handFrames.Add(deliveryHands.sprite);
                    CollectionAssert.Contains(sharedHands.handoff, deliveryHands.sprite, "3스테이지와 같은 공용 8프레임 원화를 사용한다.");
                    Assert.That(deliveryHands.rectTransform.rect.width / deliveryHands.sprite.rect.width,
                        Is.EqualTo(sharedHands.handoffScale).Within(.001f), "3번과 같은 픽셀 배율로 손을 등록한다.");
                    if (!capturedHandoff && handFrames.Count >= 4)
                    {
                        capturedHandoff = true;
                        CaptureWithUi(canvas.GetComponent<Canvas>(), "HandoffHandsRoom" + room);
                    }
                }
                int beforeBags = delivery.BagCount, beforeRevision = delivery.Revision;
                int beforeOrders = flow.Session.CompletedOrders;
                Click(guest, "Review");
                if (room == 2)
                {
                    var methods = guest.transform.Find("Desk/DeliveryMethods").gameObject;
                    var bodyFrames = new System.Collections.Generic.HashSet<int>();
                    bool capturedBow = false;
                    yield return Until(() => {
                        SampleDeliveryHands();
                        int frame = ChoiFrame(resident);
                        if (frame > 0 && frame < 73) bodyFrames.Add(frame);
                        if (!capturedBow && frame >= 40 && frame < 73)
                        {
                            CaptureWithUi(canvas.GetComponent<Canvas>(), "ChoiBowing");
                            capturedBow = true;
                        }
                        Assert.AreEqual(Vector3.one, resident.rectTransform.localScale);
                        Assert.AreEqual(Vector2.zero, resident.rectTransform.anchoredPosition);
                        return methods.activeInHierarchy;
                    });
                    Assert.Greater(bodyFrames.Count, 10);
                    Assert.AreEqual(74, ChoiFrame(resident));
                    Assert.IsFalse(deliveryHands.gameObject.activeSelf);
                    Assert.IsFalse(guest.transform.Find("Desk/StudioScene/CarriedBag").gameObject.activeSelf);
                    CaptureWithUi(canvas.GetComponent<Canvas>(), "ChoiHolding");
                    yield return new WaitForSecondsRealtime(.35f);
                    Assert.AreEqual(74, ChoiFrame(resident));
                    Assert.AreEqual(beforeBags, delivery.BagCount);
                    Assert.AreEqual(beforeRevision, delivery.Revision);
                    Assert.IsFalse(delivery.IsCompleted(order.orderId));
                }
                Click(guest, cash ? "Cash" : "Prepaid");
                yield return null;
                CheckGaugeClearance((RectTransform)guest.transform.Find("Desk/Payment"));
                if (cash)
                {
                    int change = order.cashReceived - order.displayPrice;
                    foreach (var note in new[] { 10000, 5000, 1000 })
                        while (change >= note) { Click(guest, "Add" + note); change -= note; }
                }
                var confirm = guest.GetComponentsInChildren<Button>().Single(b => b.name == (cash ? "Confirm" : "Prepaid") && b.interactable);
                confirm.onClick.Invoke();
                if (room == 2)
                {
                    Assert.IsTrue(delivery.IsCompleted(order.orderId));
                    Assert.AreEqual(chosenId, delivery.GetResult(order.orderId).BagId);
                    Assert.AreEqual(beforeOrders + 1, flow.Session.CompletedOrders);
                    int settledRevision = delivery.Revision;
                    long settledWallet = flow.Session.Wallet;
                    confirm.onClick.Invoke();
                    // 오배달로 영업이 끝나면 남아 있던 다른 봉투도 정상적으로 정리된다.
                    Assert.AreEqual(wrongBag ? 0 : beforeBags - 1, delivery.BagCount);
                    Assert.AreEqual(settledRevision, delivery.Revision);
                    Assert.AreEqual(settledWallet, flow.Session.Wallet);
                    Assert.AreEqual(beforeOrders + 1, flow.Session.CompletedOrders);
                }
                Assert.IsTrue(StudioFirstPersonHandOff.ShowingHandoff);
                yield return Until(() => {
                    SampleDeliveryHands();
                    return guest.transform.Find("Desk/StudioScene/Reaction").gameObject.activeInHierarchy;
                });
                Assert.GreaterOrEqual(handFrames.Count, 6, "한 장 고정 대신 내밀기·놓기·회수 프레임을 이어 재생한다.");
                speech = guest.transform.Find("Desk/StudioScene/Reaction").GetComponentInChildren<Text>();
                CheckGuestTextBounds(guest, speech);
                CaptureWithUi(((RectTransform)guest.transform).GetComponentInParent<Canvas>(), "ResponseRoom"+room);
                if (room == 2)
                {
                    Assert.AreEqual(wrongBag ? 76 : 75, ChoiFrame(resident));
                    Assert.That(speech.text, Does.Contain(wrongBag ? "제 봉투 맞아요?" : "춤추게"));
                    var desk = (RectTransform)guest.transform.Find("Desk");
                    Assert.Greater(DeliveryUiLayout.Bounds((RectTransform)speech.transform.parent, desk).yMin,
                        DeliveryUiLayout.Bounds((RectTransform)resident.transform.parent, desk).yMax);
                    CaptureWithUi(canvas.GetComponent<Canvas>(), wrongBag ? "ChoiFailure" : "ChoiSuccess");
                    long walletAfterReaction = flow.Session.Wallet;
                    int revisionAfterReaction = delivery.Revision;
                    yield return CheckChoiDeparture(resident, doorImage, canvas.GetComponent<Canvas>(), wrongBag);
                    Assert.AreEqual(walletAfterReaction, flow.Session.Wallet);
                    Assert.AreEqual(revisionAfterReaction, delivery.Revision);
                    Assert.AreEqual(beforeOrders + 1, flow.Session.CompletedOrders);
                    if (wrongBag)
                    {
                        Assert.AreEqual(Stage5RacePhase.WrongDelivery, race.Phase);
                        yield return Until(() => guest == null || !guest.IsOpen);
                        yield break;
                    }
                }
                else Assert.That(speech.text, Does.Contain(room == 1 ? "재주문 버튼" : "딱 제 거네요! 감독님,\n한입만 먹고 갈게요!"));
                if(room<3)
                {
                    yield return Until(() => guest.transform.Find("Desk/DeliveryResult")!=null);
                    var shortcut = guest.transform.Find("Desk/DeliveryResult/Next/NextDeliveryShortcut").GetComponent<Text>();
                    Assert.AreEqual("스페이스바", shortcut.text);
                    yield return Tap(guest, keyboard, Key.Space);
                }
                yield return Until(() => race.CompletedRooms == room && (guest == null || !guest.IsOpen));
                if (room < 3)
                {
                    var direction = cue.Find("동작").GetComponent<Text>();
                    yield return Until(() => direction.isActiveAndEnabled && direction.text.Contains($"제{room+1}대기실") && direction.text.Contains("▶"));
                    Assert.That(scene.player.position.x, Is.EqualTo(scene.doors[slot].position.x).Within(.8f));
                }
            }
            Assert.AreEqual(Stage5RacePhase.Won, race.Phase);
            Assert.IsTrue(flow.Session.LastResult.Passed);

            if (practice)
            {
                Assert.IsFalse(flow.IsStage5EndingPending, "연습 성공은 본편 엔딩을 시작하지 않는다.");
                Assert.AreEqual(originallyCleared, flow.IsStageCleared(5));
                Assert.IsTrue(flow.ReturnToStageSelection());
                yield return Until(() => SceneManager.GetActiveScene().name == "Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
                Assert.AreSame(originalSession, flow.Session, "연습 전 재화·구매·진행 상태를 복원한다.");
                Assert.IsFalse(flow.IsDeliveryPractice);
            }
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = originalSettings;
            Object.Destroy(playSettings);
        }
    }

    static int ChoiFrame(RawImage resident) =>
        (9 - Mathf.RoundToInt(resident.uvRect.y * 10)) * 8 + Mathf.RoundToInt(resident.uvRect.x * 8);

    static IEnumerator CheckChoiDeparture(RawImage resident, RawImage door, Canvas canvas, bool wrongBag)
    {
        var parcel = resident.transform.Find("HeldParcel").GetComponent<RawImage>();
        var hand = resident.transform.Find("DoorHand");
        Assert.IsFalse(parcel.gameObject.activeSelf);
        yield return Until(() => parcel.gameObject.activeInHierarchy);
        Assert.AreEqual("ChoiCarriedParcel", parcel.texture.name);
        Assert.Less(resident.transform.GetSiblingIndex(), door.transform.GetSiblingIndex());
        int previousPose = 73, previousAngle = 31;
        bool sawRise = false, sawStanding = false, sawGrip = false, sawClosing = false;
        bool capture = Environment.GetEnvironmentVariable("COOKANDRUN_CAPTURE_CHOI_EXIT") == "1";
        string outcome = wrongBag ? "Wrong" : "Correct";
        float start = Time.unscaledTime, nextCapture = start;
        while (resident && Time.unscaledTime - start < 6)
        {
            int pose = ChoiFrame(resident);
            int angle = (3 - Mathf.RoundToInt(door.uvRect.y * 4)) * 8 + Mathf.RoundToInt(door.uvRect.x * 8);
            Assert.IsTrue(parcel.gameObject.activeInHierarchy);
            Assert.AreEqual(resident.uvRect, parcel.uvRect, "봉투와 손가락은 같은 자세 프레임을 표시한다.");
            Assert.AreEqual(Vector2.zero, resident.rectTransform.anchoredPosition);
            Assert.AreEqual(Vector3.one, resident.rectTransform.localScale);
            Assert.That(pose, Is.InRange(0, previousPose));
            Assert.That(angle, Is.InRange(0, previousAngle));
            if (pose > 0)
            {
                Assert.AreEqual(31, angle, "일어서는 동안 문은 완전히 열려 있어야 한다.");
                Assert.IsFalse(hand.gameObject.activeSelf);
            }
            if (pose > 0 && pose < 73) sawRise = true;
            if (pose == 0 && angle == 31) sawStanding = true;
            if (sawStanding && angle == 31 && hand.gameObject.activeSelf && hand.localEulerAngles.z > 10) sawGrip = true;
            if (angle > 0 && angle < 31)
            {
                Assert.IsTrue(sawGrip, "정자세에서 빈손을 손잡이로 내민 뒤 문이 움직여야 한다.");
                sawClosing = true;
            }
            if (capture && (Time.unscaledTime >= nextCapture || angle == 0))
            {
                int ms = Mathf.RoundToInt((Time.unscaledTime - start) * 1000);
                CaptureWithUi(canvas, $"ChoiDoorPull{outcome}_{ms:D5}");
                nextCapture = Time.unscaledTime + .05f;
            }
            if (angle == 0) break;
            previousPose = pose;
            previousAngle = angle;
            yield return null;
        }
        Assert.IsTrue(sawRise && sawStanding && sawClosing);
        Assert.IsTrue(door && door.gameObject.activeInHierarchy);
        Assert.AreEqual(new Rect(0, .75f, .125f, .25f), door.uvRect, "결과 화면 전에 마지막 닫힌 컷을 표시한다.");
    }

    static IEnumerator VerifyActivePose(SpriteRenderer actor, Sprite pose)
    {
        Assert.NotNull(pose);
        yield return Until(() => actor.enabled && actor.sprite == pose);
        int firstFrame = Time.frameCount;
        yield return Until(() => Time.frameCount > firstFrame);
        Assert.IsTrue(actor.enabled);
        Assert.AreSame(pose, actor.sprite, "방해 동작이 한 프레임도 그려지기 전에 사라졌다.");
        var bounds = Camera.main.WorldToViewportPoint(actor.bounds.center);
        Assert.That(bounds.z, Is.GreaterThan(0));
        Assert.That(bounds.x, Is.InRange(0f, 1f));
        Assert.That(bounds.y, Is.InRange(0f, 1f));
    }

    static void CheckGuestTextBounds(StudioFirstPersonHandOff guest, Text speech)
    {
        Canvas.ForceUpdateCanvases();
        var desk=(RectTransform)guest.transform.Find("Desk");
        var bubble=(RectTransform)speech.transform.parent;
        var speechBounds=DeliveryUiLayout.Bounds(bubble,desk);
        Assert.GreaterOrEqual(speechBounds.xMin,desk.rect.xMin);
        Assert.LessOrEqual(speechBounds.xMax,desk.rect.xMax);
        Assert.LessOrEqual(speechBounds.yMax,desk.rect.yMax);
        var opening=(RectTransform)guest.transform.Find("Desk/StudioScene/Doorway");
        // 세 번째 방은 문을 지나 인물에 가까워지므로 대사는 인물을 기준으로 확인한다.
        var resident=opening.Find("Resident") as RectTransform;
        bool miniature=opening.Find("DoorSill")!=null;
        var doorBounds=DeliveryUiLayout.Bounds(miniature ? resident : opening,desk);
        if(miniature) Assert.That(doorBounds.center.x,Is.EqualTo(desk.rect.center.x).Within(1));
        Assert.That(speechBounds.center.x,Is.EqualTo(doorBounds.center.x).Within(1),"두 번째 문도 다른 문처럼 인물 위 중앙에 대사를 표시한다.");
        // 제3대기실 수령 스프라이트의 머리는 384px 셀의 아래에서 224px 지점에 있다.
        float headTop = miniature ? doorBounds.yMin + doorBounds.height * (224f/384f) : doorBounds.center.y+doorBounds.height*.25f;
        Assert.Greater(speechBounds.yMin,headTop);

        var bags=guest.transform.Find("Desk/DeliveryBags");
        var instruction=bags.Find("Instruction").GetComponent<Text>();
        var slot=DeliveryAssetLayout.Area(bags.GetComponent<Image>(),new Rect(144,1045,866,65));
        var instructionBounds=DeliveryUiLayout.Bounds(instruction.rectTransform,(RectTransform)bags);
        Assert.IsTrue(slot.Contains(instructionBounds.min) && slot.Contains(instructionBounds.max),"안내 글상자는 원화의 안내 칸 안에 있어야 한다.");
        instruction.cachedTextGenerator.Populate(instruction.text,instruction.GetGenerationSettings(instruction.rectTransform.rect.size));
        foreach(var vertex in instruction.cachedTextGenerator.verts)
        {
            var point=(Vector2)vertex.position/instruction.pixelsPerUnit;
            var area=instruction.rectTransform.rect;
            Assert.That(point.x,Is.InRange(area.xMin-1,area.xMax+1));
            Assert.That(point.y,Is.InRange(area.yMin-1,area.yMax+1));
        }
    }

    static void CheckGaugeClearance(RectTransform selectionPanel)
    {
        Canvas.ForceUpdateCanvases();
        var gauge = Object.FindFirstObjectByType<CookAndRun.Stage5.Stage5RivalGauge>();
        Assert.NotNull(gauge);
        var track = (RectTransform)gauge.transform.Find("Rival Progress Canvas/사장 진행도/게이지 배경");
        Assert.NotNull(track);
        Assert.Less(EdgeX(selectionPanel, 2), EdgeX(track, 0),
            "봉투와 결제창 우측 가장자리가 실시간 사장 게이지를 가려서는 안 된다.");
    }

    static float EdgeX(RectTransform rect, int corner)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        return RectTransformUtility.WorldToScreenPoint(camera, corners[corner]).x;
    }

    static IEnumerator TapParcel(Keyboard keyboard)
    {
        // 3번과 같은 유지/해제 모델은 실제 서로 다른 플레이 프레임에서 키를 읽는다.
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
        InputSystem.Update();
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.Update();
        yield return null;
    }

    static IEnumerator Tap(Component receiver, Keyboard keyboard, Key key)
    {
        // 배치 에디터에서도 창 포커스와 무관하게 키 이벤트와 실제 Update를 같은 프레임에 처리한다.
        // 방해 등장 프레임의 F는 문 진입 키와 겹쳐 제외하므로 실제 다음 플레이어 프레임까지 기다린다.
        int previousFrame = Time.frameCount;
        yield return Until(() => Time.frameCount > previousFrame);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        InputSystem.Update();
        Assert.IsTrue(keyboard[key].wasPressedThisFrame);
        receiver.SendMessage("Update");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.Update();
        yield return null;
    }

    static void Click(StudioFirstPersonHandOff guest, string name)
    {
        var target = guest.GetComponentsInChildren<Button>().Single(b => b.name == name && b.interactable);
        target.onClick.Invoke();
    }

    static void ClickStudioBriefing() => GameObject.Find("StudioRulesUnderstood")?.GetComponent<Button>().onClick.Invoke();

    static void AssertNormalCourierColor(SpriteRenderer ground, SpriteRenderer normal)
    {
        Assert.AreEqual(Color.white, ground.color, "낙법/일어나기/기어가기에서 붉은 Renderer 틴트를 적용하지 않는다.");
        Assert.AreEqual(Color.white, ground.sharedMaterial.color, "모자와 조리복에 공유 Material 색상이 섞이지 않는다.");
        Assert.AreEqual("Sprites/Default", ground.sharedMaterial.shader.name, "평상시 코스튬과 동일한 비조명 색상 표시를 사용한다.");
        Assert.AreNotSame(normal.sharedMaterial, ground.sharedMaterial, "원본 공유 재질 변경을 낙법 표시로 전파하지 않는다.");
    }

    static void CaptureWithUi(Canvas canvas, string label)
    {
        var mode = canvas.renderMode;
        var previousCamera = canvas.worldCamera;
        float distance = canvas.planeDistance;
        try
        {
            // 기존 Canvas를 캡처할 때만 카메라에 연결한다. 별도 검증용 UI/씬은 생성하지 않는다.
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = Camera.main.nearClipPlane + 1;
            Canvas.ForceUpdateCanvases();
            CaptureWorld(label);
        }
        finally
        {
            canvas.renderMode = mode;
            canvas.worldCamera = previousCamera;
            canvas.planeDistance = distance;
            Canvas.ForceUpdateCanvases();
        }
    }

    static void CaptureWorld(string label)
    {
        // 기존 복도 카메라의 월드 연출만 기록한다. 테스트용 화면/씬은 만들지 않는다.
        var camera = Camera.main;
        var previous = camera.targetTexture;
        var active = RenderTexture.active;
        var target = RenderTexture.GetTemporary(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();
            System.IO.Directory.CreateDirectory("Logs/Stage5DeliveryPort/HallCaptures");
            System.IO.File.WriteAllBytes("Logs/Stage5DeliveryPort/HallCaptures/" + label + ".png", image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = previous;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(image);
        }
    }

    static IEnumerator Until(Func<bool> ready, [System.Runtime.CompilerServices.CallerLineNumber] int callerLine = 0)
    {
        float deadline = Time.realtimeSinceStartup + 35;
        while (!ready() && Time.realtimeSinceStartup < deadline)
        {
            TutorialTestActions.ClickBriefingIfVisible();
            ClickStudioBriefing();
            yield return null;
        }
        Assert.IsTrue(ready(), "결승 배달 화면 상태 전환 대기 시간 초과, 호출 행 " + callerLine +
            ", 상태 " + GameFlowController.Instance?.Session.StudioRace?.Phase +
            ", 방 " + GameFlowController.Instance?.Session.StudioRace?.RoomNumber);
    }
}
