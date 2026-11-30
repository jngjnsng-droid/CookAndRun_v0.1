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

    static IEnumerator PlayHall(bool loseBag, bool mistimeAndMispay = false)
    {
        yield return SceneManager.LoadSceneAsync("Stage5_Kitchen");
        yield return Until(() => GameplayLoadingBridge.IsStage5KitchenScene(SceneManager.GetActiveScene().name) &&
            Stage1Run.Instance?.IsStudio == true && Stage1Run.Instance.Batch?.OrderIds.Length == 3 &&
            GameFlowController.Instance.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        var run = Stage1Run.Instance;
        var flow = GameFlowController.Instance;
        // ID 정렬과 포장 순서가 다른 상태로도 주방에서 확인한 봉투 번호를 그대로 사용한다.
        foreach (var id in run.Batch.OrderIds.Reverse())
        {
            var order = run.Batch.Delivery.ReadOrder(id);
            Assert.IsTrue(run.TryReceiveCookedBag(new Bag { id = id, contents = order.expected }, run.AttemptToken));
        }
        yield return SceneManager.LoadSceneAsync(run.DeliveryScene);
        yield return Until(() => GameObject.Find("StudioRulesUnderstood") != null);
        ClickStudioBriefing();
        yield return Until(() => flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        var hall = Object.FindFirstObjectByType<StudioDeliveryHall>();
        Assert.NotNull(hall);
        var scene = hall.GetComponent<Stage1DeliveryController>();
        Assert.AreEqual("Stage5_Delivery", scene.gameObject.scene.name);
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
                if (room != 2)
                {
                    var back = room == 1 ? cast.secretaryTripBack : cast.secretaryKickBack;
                    Assert.NotNull(back);
                    yield return Until(() => secretary.enabled && secretary.sprite == back);
                    Assert.Greater(secretary.transform.position.x, scene.player.position.x);
                }
                // 실제 바닥과 양끝 경계를 통과해 방해 구역까지 이동한다.
                float approachDeadline = Time.realtimeSinceStartup + 20;
                while (race.Phase == Stage5RacePhase.AwaitingEncounter && Time.realtimeSinceStartup < approachDeadline)
                {
                    var position = scene.playerBody.position;
                    position.x = Mathf.MoveTowards(position.x, scene.doors[slot].position.x, 5 * Time.fixedDeltaTime);
                    scene.playerBody.MovePosition(position);
                    yield return new WaitForFixedUpdate();
                }
                Assert.AreEqual(Stage5RacePhase.Encounter, race.Phase, $"제{room}대기실 접근");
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
                float sizeRatio = (secretary.bounds.size.y * 248 / 384) / (courier.bounds.size.y * .83f);
                Assert.That(sizeRatio, Is.InRange(.90f, .95f), "투명 여백을 제외한 비서의 실제 서 있는 키");
                float shoe = secretary.bounds.min.y + secretary.bounds.size.y * 4 / 384;
                float floor = courier.bounds.min.y + courier.bounds.size.y * .12f;
                Assert.That(shoe, Is.EqualTo(floor).Within(.04f), "비서와 배달원 신발이 같은 복도 바닥에 놓여야 한다.");
                var inputCue = cue.Find(room == 3 ? "Space 키캡" : "F 키캡");
                yield return Until(() => inputCue.gameObject.activeInHierarchy);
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
                    yield return VerifyActivePose(secretary, cast.secretaryTrip);
                    if (mistimeAndMispay)
                    {
                        Assert.Less(Pointer(), .48f);
                        yield return Tap(hall, keyboard, Key.F);
                    }
                    else yield return Until(() => label.text.Contains("3 / 3"));
                    yield return Until(() => race.Phase == Stage5RacePhase.Recovering);
                    Assert.AreSame(idle, secretary.sprite, "넘어진 뒤에도 같은 복장으로 도망간다.");
                    double recoveryStarted = flow.Session.ElapsedSeconds;
                    double rivalAtFall = flow.Session.RivalProgress01;
                    hall.OpenDoor();
                    Assert.IsNull(Object.FindFirstObjectByType<StudioFirstPersonHandOff>());
                    yield return Until(() => hall.CourierSquash > .5f && hall.transform.Find("앞니 2") != null);
                    Assert.IsTrue(hall.ShowingFaceplant);
                    Assert.AreSame(cast.courierFaceplant, hall.transform.Find("얼굴부터 착지").GetComponent<SpriteRenderer>().sprite);
                    Assert.IsTrue(hall.transform.Find("앞니 1").GetComponent<SpriteRenderer>().enabled);
                    Assert.IsTrue(hall.transform.Find("앞니 2").GetComponent<SpriteRenderer>().enabled);
                    yield return Until(() => race.Phase == Stage5RacePhase.AwaitingDelivery);
                    Assert.That(flow.Session.ElapsedSeconds - recoveryStarted, Is.GreaterThan(2.8));
                    Assert.That(flow.Session.RivalProgress01, Is.GreaterThan(rivalAtFall));
                }
                else if (room == 2)
                {
                    if (loseBag)
                    {
                        yield return Until(() => race.Phase == Stage5RacePhase.BagLost);
                        Assert.IsTrue(run.Ended);
                        Assert.IsFalse(flow.Session.LastResult.Passed);
                        Assert.AreEqual(1, race.CompletedRooms);
                        yield break;
                    }
                    for (int i = 0; i < 7; i++) yield return Tap(hall, keyboard, Key.F);
                    Assert.AreEqual(Stage5RacePhase.Encounter,race.Phase);
                    yield return Tap(hall, keyboard, Key.F);
                }
                else
                {
                    yield return VerifyActivePose(secretary, cast.secretaryKick);
                    float playerX = Camera.main.WorldToViewportPoint(scene.player.position).x;
                    Assert.That(playerX, Is.InRange(.1f, .85f), "회피 타이밍에 주인공이 사장 게이지에 가려지면 안 된다.");
                    yield return Until(() => Pointer() >= .66f && Pointer() <= .75f);
                    yield return Tap(hall, keyboard, Key.Space);
                    yield return Until(() => hall.CourierLift > .07f);
                    yield return Until(() => race.Phase == Stage5RacePhase.AwaitingDelivery);
                }
                Assert.AreSame(idle, secretary.sprite, $"제{room}대기실 퇴장 복장");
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
                int bagIndex = Array.IndexOf(run.Batch.Delivery.PackedBagIds, order.orderId) + 1;
                Assert.Greater(bagIndex, 0);
                yield return Until(() => !run.hud.travel.gameObject.activeInHierarchy);
                Assert.IsFalse(run.hud.ToggleOrders());
                yield return Until(() => guest.transform.Find("Desk/DeliveryBags").gameObject.activeInHierarchy);
                Assert.IsTrue(guest.transform.Find("Desk/Receipt").gameObject.activeInHierarchy);
                var speech = guest.transform.Find("Desk/Reaction").GetComponentInChildren<Text>();
                Assert.That(speech.text, Does.Contain(room == 1 ? "기자 회견" : room == 2 ? "손을 내릴게요" : "사장님"));
                var leaf=guest.transform.Find("Desk/Doorway/DoorLeaf");
                Assert.AreEqual(Vector3.one, leaf.localScale, "문을 가로로 찌그러뜨리지 않는다.");
                var doorImage = leaf.GetComponent<RawImage>();
                Assert.AreEqual("StudioDoorsV4", doorImage.texture.name, "얇은 옆면과 작은 경첩을 그린 열림 원화를 사용한다.");
                Assert.That(doorImage.uvRect.x, Is.EqualTo(940f / 1254).Within(.001f), "최종 열림 컷을 표시한다.");
                Assert.IsNull(leaf.GetComponent<BaseMeshEffect>(), "한 장의 문을 메시로 납작하게 투영하지 않는다.");
                Assert.IsFalse(leaf.GetComponent<RawImage>().maskable, "바깥으로 열린 문을 출입구 마스크로 자르지 않는다.");
                var resident=guest.transform.Find("Desk/Doorway/Resident").GetComponent<Image>();
                if (room == 2)
                {
                    var opening = (RectTransform)resident.transform.parent;
                    Assert.NotNull(opening.GetComponent<RectMask2D>());
                    Assert.IsNull(opening.Find("Feet"), "최홍만은 한 장의 전신으로 움직인다.");
                    Assert.AreSame(StudioCast.Load().Guest(2, StudioGuestPose.Reach), resident.sprite);
                    var body = resident.rectTransform;
                    float lowerLip = body.anchoredPosition.y + body.rect.height * body.localScale.y * (1 - 195 / 400f);
                    Assert.Greater(lowerLip, opening.rect.height, "등장할 때 입술 아래까지 문틀 위에 있어 눈·코·입이 가려진다.");
                }
                CheckGaugeClearance((RectTransform)guest.transform.Find("Desk/DeliveryBags"));
                if (room == 1)
                {
                    // 먼저 잘못 고른 뒤 되돌아가거나 응대를 취소해도 봉투/정산이 변하지 않는다.
                    int originalBags = run.Batch.Delivery.BagCount;
                    Assert.IsFalse(guest.transform.Find("Desk/Contents").gameObject.activeInHierarchy);
                    Assert.IsFalse(guest.GetComponentInChildren<SchoolPaymentView>(true).IsOpen);
                    Click(guest, "Bag" + bagIndex);
                    Click(guest, "Cash");
                    Click(guest, "Back");
                    Click(guest, "Close");
                    yield return Until(() => run.hud.travel.gameObject.activeInHierarchy);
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
                var rows=guest.transform.Find("Desk/Contents/Scroll/Items");
                int icons=rows.GetComponentsInChildren<Image>().Count(image=>image.name=="Icon" && image.sprite!=null);
                Assert.AreEqual(order.expected.foods.Count+order.expected.burgers.Sum(b=>b.ingredients.Count),icons,
                    string.Join(", ", rows.GetComponentsInChildren<Image>(true).Where(image=>image.name=="Icon" && image.sprite==null)
                        .Select(image=>image.transform.parent.GetComponentInChildren<Text>().text)));
                bool cash = order.payment == DeliveryPayment.Cash;
                if (mistimeAndMispay)
                {
                    Click(guest, cash ? "Prepaid" : "Cash");
                    yield return null;
                    Click(guest, "Prepaid");
                    yield return Until(() => guest != null && guest.transform.Find("Desk/Reaction").gameObject.activeInHierarchy);
                    Assert.That(guest.transform.Find("Desk/Reaction").GetComponentInChildren<Text>().text, Does.Contain("계산이 안 맞는데"));
                    Assert.AreEqual(Stage5RacePhase.WrongDelivery, race.Phase);
                    yield break;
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
                Click(guest, cash ? "Confirm" : "Prepaid");
                Assert.IsTrue(StudioFirstPersonHandOff.ShowingHandoff);
                if (room == 2)
                {
                    var body = resident.rectTransform;
                    Assert.IsNull(resident.GetComponent<BaseMeshEffect>(), "전신 원화 내부를 휘게 하는 변형이 없어야 한다.");
                    float previous = body.localScale.y;
                    Assert.Greater(previous, 1.6f);
                    int movingFrames = 0;
                    float deadline = Time.realtimeSinceStartup + 12;
                    while (body.localScale.y > 1 && Time.realtimeSinceStartup < deadline)
                    {
                        yield return null;
                        float zoom = body.localScale.y;
                        Assert.AreSame(cast.Guest(2, StudioGuestPose.Reach), resident.sprite, "숙이는 동안 같은 전신을 사용한다.");
                        Assert.AreEqual(1f, resident.color.a);
                        Assert.AreEqual(zoom, body.localScale.x, "전신의 가로·세로 배율이 같다.");
                        AssertNaturalProportions(resident);
                        Assert.That(previous - zoom, Is.InRange(0f, .08f), "한 프레임에 자세가 튀지 않는다.");
                        float soleY = body.anchoredPosition.y + body.rect.height * zoom * (9f / 400);
                        Assert.That(soleY, Is.EqualTo(0).Within(.01f), "발이 바닥에 닿아 있다.");
                        if (previous > zoom) movingFrames++;
                        previous = zoom;
                    }
                    Assert.AreEqual(1f, body.localScale.y);
                    Assert.Greater(movingFrames, 10);
                    float handTop = body.anchoredPosition.y + body.rect.height * (1 - 12/400f);
                    float eyeY = body.anchoredPosition.y + body.rect.height * (1 - 148/400f);
                    var opening = (RectTransform)body.parent;
                    var clip = opening.GetComponent<RectMask2D>().padding;
                    Assert.AreEqual(Vector4.zero, clip, "몸의 바깥 윤곽은 실제 문설주에서 가려져야 한다.");
                    float screenX(float artX) => body.anchoredPosition.x + body.rect.width * (artX / 320f - .5f);
                    Assert.That(screenX(82), Is.InRange(opening.rect.xMin, opening.rect.xMax), "위에 올린 손마디가 문 안에 보인다.");
                    Assert.That(screenX(239), Is.InRange(opening.rect.xMin, opening.rect.xMax), "오른쪽으로 기울인 얼굴의 눈이 보인다.");
                    Assert.That(screenX(174), Is.InRange(opening.rect.xMin, opening.rect.xMax), "빈 손바닥까지 봉투를 내밀 수 있다.");
                    float knuckle = body.anchoredPosition.y + body.rect.height * (1 - 32/400f);
                    Assert.Less(knuckle, opening.rect.height, "손마디는 문틀 안에 보인다.");
                    Assert.GreaterOrEqual(handTop, opening.rect.height, "손끝은 윗문틀까지 올라간다.");
                    Assert.That(eyeY, Is.InRange(0f, opening.rect.height), "봉투를 받을 때 숙인 얼굴이 보인다.");
                }
                yield return Until(() => guest.transform.Find("Desk/Reaction").gameObject.activeInHierarchy);
                speech = guest.transform.Find("Desk/Reaction").GetComponentInChildren<Text>();
                Assert.That(speech.text, Does.Contain(room == 1 ? "재주문 버튼" : room == 2 ? "춤추게" : "패티 즙"));
                if (room == 2)
                {
                    Assert.AreSame(StudioCast.Load().Guest(2, StudioGuestPose.Happy), resident.sprite);
                    AssertNaturalProportions(resident);
                }
                if(room<3)
                {
                    yield return Until(() => guest.transform.Find("Desk/DeliveryResult")!=null);
                    Click(guest,"Next");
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
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = originalSettings;
            Object.Destroy(playSettings);
        }
    }

    static void AssertNaturalProportions(Image image)
    {
        var rect = image.rectTransform;
        var pixels = image.sprite.rect.size;
        float pixelWidth = rect.TransformVector(Vector3.right * rect.rect.width).magnitude / pixels.x;
        float pixelHeight = rect.TransformVector(Vector3.up * rect.rect.height).magnitude / pixels.y;
        Assert.That(pixelWidth / pixelHeight, Is.EqualTo(1f).Within(.001f),
            "수령·반응 전신 원화의 한 픽셀은 화면에서도 정사각형이어야 한다.");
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

    static IEnumerator Tap(StudioDeliveryHall hall, Keyboard keyboard, Key key)
    {
        // 배치 에디터에서도 창 포커스와 무관하게 키 이벤트와 실제 Update를 같은 프레임에 처리한다.
        // 방해 등장 프레임의 F는 문 진입 키와 겹쳐 제외하므로 실제 다음 플레이어 프레임까지 기다린다.
        int previousFrame = Time.frameCount;
        yield return Until(() => Time.frameCount > previousFrame);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        InputSystem.Update();
        Assert.IsTrue(keyboard[key].wasPressedThisFrame);
        hall.SendMessage("Update");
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

    static IEnumerator Until(Func<bool> ready)
    {
        float deadline = Time.realtimeSinceStartup + 35;
        while (!ready() && Time.realtimeSinceStartup < deadline)
        {
            TutorialTestActions.ClickBriefingIfVisible();
            ClickStudioBriefing();
            yield return null;
        }
        Assert.IsTrue(ready(), "결승 배달 화면 상태 전환 대기 시간 초과");
    }
}
