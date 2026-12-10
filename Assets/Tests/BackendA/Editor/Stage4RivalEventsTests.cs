using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class Stage4RivalEventsTests
{
    const string Scope = nameof(Stage4RivalEventsTests);
    const float RivalApproachSeconds = 10f;
    [SetUp] public void Save() => TutorialTestActions.BeginSavedProfile(Scope, 15);
    [TearDown] public void Restore() => TutorialTestActions.EndSavedProfile(Scope);
    [UnityTearDown] public IEnumerator StopPlay() { if (Application.isPlaying) yield return new ExitPlayMode(); }

    [UnityTest] public IEnumerator EarlyClearStillRequiresCatchingTheParkRival()
    {
        yield return new EnterPlayMode();
        GameplayLoadingBridge.SceneLoader = Direct;
        try
        {
            yield return Direct("Stage_Select");
            var flow = GameFlowController.Instance;
            Assert.IsTrue(flow.TrySelectStage(4));
            yield return Ready("Kitchen");
            var run = Stage1Run.Instance;
            yield return Until(() => run?.Batch?.OrderIds.Length == 3 && flow.CanAcceptActions);
            Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
            yield return Ready("Stage4_Delivery");
            int token = run.AttemptToken;
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(flow.TrySettleStage1Order(new OrderOutcome(token, 4, run.Batch.OrderIds[i], 8000)));
                flow.PublishStage1Settlement();
            }
            Assert.IsTrue(flow.TryFinishAfterMinimumOrders(token));
            Assert.IsTrue(flow.Session.Stage4AwaitingCourierCapture);
            Assert.IsNull(flow.Session.LastResult);

            var delivery = Object.FindFirstObjectByType<Stage1DeliveryController>();
            var rival = Find("CookAndRun.Delivery.RivalDeliveryPursuit");
            yield return CaptureParkRival(delivery, rival);
            Assert.IsTrue(flow.Session.LastResult.Passed);
            Assert.AreEqual(2, flow.Session.LastResult.CompletedOrders);
            Assert.IsTrue(flow.IsStage4EndingPending);
        }
        finally { GameplayLoadingBridge.SceneLoader = null; }
        yield return new ExitPlayMode();
    }

    [UnityTest] public IEnumerator DraftsRecoverFromSabotageAndDeliverWhileRivalCanBeCaught()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return Journey();
        yield return new ExitPlayMode();
    }

    static IEnumerator Journey()
    {
        Application.runInBackground = true;
        GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select");
        var flow = GameFlowController.Instance;
        Assert.IsTrue(flow.TrySelectStage(4));
        yield return Ready("Kitchen");
        var run = Stage1Run.Instance;
        Assert.IsNotNull(run);
        Assert.AreEqual(4, run.StageNumber);
        yield return Until(() => run.Batch?.OrderIds.Length == 3 && flow.CanAcceptActions);
        Assert.AreEqual("Stage4_Delivery", run.DeliveryScene);
        int orderIndex = Array.FindIndex(run.Batch.OrderIds, id =>
            RecipeGroup(run.Batch.Delivery.ReadOrder(id)) == 1);
        Assert.GreaterOrEqual(orderIndex, 0);
        var orderSnapshot = OrderSnapshot(run.Batch);
        var order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[orderIndex]);
        Assert.IsTrue(flow.LoadGameplayScene("Making_Burger"));
        yield return Ready("Making_Burger");
        var assembly = Find("CookAndRun.Cooking.BurgerAssemblyController");
        var stock = Runtime("CookAndRun.Cooking.PattyTrayStock").GetProperty("Instance").GetValue(null);
        var expectedBurger = order.expected.burgers.Single();
        var recipe = BuildOrderRecipe(expectedBurger).ToArray();
        var inventoryModel = new KitchenInventoryState(8);
        for (int i = 0; i < recipe.Count(item => item == BurgerIngredient.Patty); i++)
            Assert.IsTrue(inventoryModel.TryAdd(FoodItem.CookedPatty));
        Call(stock, "Deposit", inventoryModel);
        Call(stock, "NotifyChanged");
        // 대체된 층을 제거한 뒤 주문서 순서대로 다시 쌓는다.
        BurgerDraftWorkspace.PlanSabotage(0, 2);
        Place(assembly, recipe[0]);
        Place(assembly, recipe[1]);
        Assert.IsTrue(BurgerRecipe.IsSabotage(BurgerDraftWorkspace.Read(0).Last()));
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        foreach (var item in recipe.Skip(1)) Place(assembly, item);
        Assert.AreEqual(1, BurgerDraftWorkspace.SabotageCount(0));
        CollectionAssert.AreEqual(recipe, BurgerDraftWorkspace.Read(0));
        Assert.AreEqual(recipe.Length, Read(assembly, "LayerCount"));
        Assert.IsTrue((bool)Read(assembly, "CanCompleteBurger"));
        ((Button)Read(assembly, "TutorialFinishButton")).onClick.Invoke();
        Assert.AreEqual(0, BurgerDraftWorkspace.Read(0).Count);
        BurgerDraftWorkspace.PlanSabotage(0, 4, 5);
        Place(assembly, BurgerIngredient.BottomBun);
        Place(assembly, BurgerIngredient.TopBun);
        Assert.AreEqual(0, BurgerDraftWorkspace.SabotageCount(0));
        Assert.IsTrue((bool)Read(assembly, "CanCompleteBurger"));
        var finish = (Button)Read(assembly, "TutorialFinishButton");
        var inventory = Find("CookAndRun.Cooking.KitchenPattyInventory");
        finish.onClick.Invoke();
        var shown = BurgerDraftWorkspace.Read(0);
        Assert.AreEqual(3, shown.Count, "완성 시 처음 발동하면 방해 재료를 도마에 남긴다.");
        Assert.IsTrue(BurgerRecipe.IsSabotage(shown[1]));
        Assert.AreEqual(BurgerIngredient.TopBun, shown[2]);
        Assert.IsNull(Call(inventory, "GetBurger", 1), "방해 층이 나타난 첫 클릭에서 인벤토리에 저장하지 않는다.");
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        Place(assembly, BurgerIngredient.TopBun);
        finish.onClick.Invoke();
        Assert.AreEqual(2, BurgerDraftWorkspace.SabotageCount(0));
        Assert.IsNull(Call(inventory, "GetBurger", 1));
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        Place(assembly, BurgerIngredient.TopBun);
        finish.onClick.Invoke();
        yield return Until(() => (int)Read(assembly, "LayerCount") == 0, 5);
        BurgerDraftWorkspace.PlanSabotage(0, 2);
        Place(assembly, BurgerIngredient.BottomBun);
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        Assert.AreEqual(0, BurgerDraftWorkspace.Read(0).Count);
        Assert.IsFalse(BurgerDraftWorkspace.NeedsSabotagePlan(0));
        Assert.AreEqual(0, BurgerDraftWorkspace.SabotageCount(0));
        Place(assembly, BurgerIngredient.BottomBun);
        Assert.IsTrue((bool)Read(assembly, "CanCompleteBurger"));
        ((Button)Read(assembly, "TutorialFinishButton")).onClick.Invoke();
        Assert.AreEqual(0, BurgerDraftWorkspace.Read(0).Count);

        Assert.IsTrue(flow.LoadGameplayScene("Kitchen"));
        yield return Ready("Kitchen");
        Assert.AreEqual(orderSnapshot, OrderSnapshot(Stage1Run.Instance.Batch), "씬을 오가도 같은 주문을 유지한다.");
        CollectionAssert.AreEqual(recipe, ((BurgerRecipe)Call(inventory, "GetBurger", 0)).Layers);
        CollectionAssert.AreEqual(new[] { BurgerIngredient.BottomBun, BurgerIngredient.TopBun },
            ((BurgerRecipe)Call(inventory, "GetBurger", 1)).Layers);
        Assert.IsTrue(BurgerRecipe.IsSabotage(((BurgerRecipe)Call(inventory, "GetBurger", 2)).Layers.Single()));
        foreach (var food in order.expected.foods.Where(food => food.id != "burger"))
        {
            var item = food.id == "fries" ? FoodItem.FrenchFries : ColaItem(food.id);
            for (int i = 0; i < food.count; i++) Assert.IsTrue((bool)Call(inventory, "TryAddItem", item));
        }
        var packing = Find("CookAndRun.Cooking.PackingController");
        var player = Find("PlayerMovement");
        var table = (Vector3)Read(packing, "table");
        player.transform.position = new Vector3(table.x, player.transform.position.y, 0);
        yield return null;
        Assert.Greater((int)Call(packing, "TryDeposit"), 0);
        Assert.IsTrue((bool)Call(packing, "SetOpen", true));
        Assert.IsTrue((bool)Call(packing, "ToggleSelection", 0));
        for (int i = 3; i < ((PackingState)Read(packing, "State")).Count; i++) Assert.IsTrue((bool)Call(packing, "ToggleSelection", i));
        Assert.IsTrue((bool)Call(packing, "TryPackSelected"));
        Assert.IsTrue((bool)Call(packing, "SetOpen", false));
        Assert.IsTrue(run.Travel(run.DeliveryScene));
        yield return Ready(run.DeliveryScene);
        var delivery = Object.FindFirstObjectByType<Stage1DeliveryController>();
        var chase = Find("CookAndRun.Delivery.RivalDeliveryPursuit");
        Camera.main.aspect = 16f / 9;
        yield return Until(() => (bool)Read(chase, "spawned"));
        var actor = (SpriteRenderer)Read(chase, "actor");
        var map = (SpriteRenderer)Read(chase, "map");
        Assert.That(actor.bounds.center.x, Is.InRange(map.bounds.min.x, map.bounds.max.x));

        // 직선 이동 경로에 실제 충돌체를 놓고 다음 프레임에 통과하지 않는지 검사한다.
        float x = actor.transform.position.x;
        float height = (float)Read(chase, "height");
        float ground = (float)Read(chase, "ground");
        float sign = x < delivery.Player.position.x ? -1 : 1;
        var wall = new GameObject("TestWall").AddComponent<BoxCollider2D>();
        wall.size = new Vector2(.15f, height);
        wall.transform.position = new Vector3(x + sign * (height * .2f + .1f), ground + height * .5f);
        delivery.Player.position = new Vector3(x - sign * .6f, delivery.Player.position.y, 0);
        Physics2D.SyncTransforms();
        yield return new WaitForSeconds(.2f);
        Assert.Less(sign * (actor.transform.position.x - x), .14f);
        Object.Destroy(wall.gameObject);
        yield return null;

        // 현관에서 떨어진 곳에서 실제 F 입력이 기존 배달 컨트롤러를 통과하는지 확인한다.
        yield return FollowUntilCatchable(chase, delivery, awayFromDoors: true);
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var previous = InputSystem.settings;
        var input = Object.Instantiate(previous);
        input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = input;
        InputSystem.EnableDevice(keyboard);
        keyboard.MakeCurrent();
        try
        {
            yield return Until(() => (bool)Call(chase, "CanCapture"), 4);
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            InputSystem.Update();
            Assert.AreSame(keyboard, Keyboard.current);
            Assert.IsTrue(Keyboard.current.fKey.wasPressedThisFrame, "테스트 키보드의 F 입력");
            Assert.IsTrue((bool)Call(chase, "CanCapture"), "입력 직전 직원이 잡기 범위 안에 있다");
            Call(delivery, "Update");
            Assert.IsTrue((bool)Read(chase, "IsBound"));
            Assert.IsFalse((bool)Call(chase, "TryCapture"));
            Vector3 caughtAt = actor.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
            flow.SetPaused(true);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.IsTrue((bool)Read(chase, "IsBound"));
            Assert.AreEqual(caughtAt, actor.transform.position);
            flow.SetPaused(false);
        }
        finally { InputSystem.RemoveDevice(keyboard); InputSystem.settings = previous; Object.Destroy(input); }

        string bagId = run.Batch.Delivery.BagIds.Single();
        var bag = run.Batch.Delivery.ReadBag(bagId);
        Assert.AreEqual(recipe.Length, bag.contents.burgers[0].layers.Count);
        Assert.IsEmpty(DeliveryJudge.CompareFood(order, bag.contents));
        run.Batch.Delivery.TryDeliverAccepted(order.orderId, bagId, order.required,
            run.Batch.Delivery.Revision, true, result => run.Settle(result, run.Batch.Rooms[orderIndex], run.AttemptToken),
            null, out var delivered, out var reason,
            order.payment == DeliveryPayment.Cash ? order.cashReceived - order.displayPrice : (int?)null);
        Assert.IsNotNull(delivered, reason);
        Assert.IsTrue(delivered.Success, reason);
        flow.PublishStage1Settlement();
        Assert.AreEqual(1, flow.Session.AccurateOrders);
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Ready("Stage_Select");
        Assert.IsTrue(chase == null);
    }

    [UnityTest] public IEnumerator RivalDeliversAt12AndRestartsAfterEachTwelveSecondCapture()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        float previousDelta = Time.captureDeltaTime;
        RivalPursuitSettings settings = null;
        float originalSeparationDistance = 0;
        try
        {
            Application.runInBackground = true;
            Time.captureDeltaTime = .05f;
            GameplayLoadingBridge.SceneLoader = Direct;
            yield return Direct("Stage_Select");
            var flow = GameFlowController.Instance;
            Assert.IsTrue(flow.TrySelectStage(4));
            yield return Ready("Kitchen");
            var run = Stage1Run.Instance;
            yield return Until(() => run.Batch != null && flow.CanAcceptActions);
            var orders = OrderSnapshot(run.Batch);
            var order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
            Assert.IsTrue(run.TryReceiveCookedBag(new Bag { id = "untouched-by-rival", contents = order.expected }, run.AttemptToken));
            int revision = run.Batch.Delivery.Revision;
            int selected = run.SelectedOrder;

            Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
            yield return Ready(run.DeliveryScene);
            Camera.main.aspect = 16f / 9;
            var delivery = Object.FindFirstObjectByType<Stage1DeliveryController>();
            var chase = Find("CookAndRun.Delivery.RivalDeliveryPursuit");
            Assert.IsNotNull(chase, "Stage 4 경쟁사 직원 스프라이트 연결");
            yield return Until(() => (bool)Read(chase, "spawned"));
            var actor = (SpriteRenderer)Read(chase, "actor");
            var bag = (SpriteRenderer)Read(chase, "doorstepBag");
            int stop = Array.IndexOf(run.stageData.addresses, "12");
            Assert.AreEqual("Park Stop 12", delivery.doors[stop].name);
            Assert.That(delivery.customers[stop].transform.position.x - actor.transform.position.x, Is.InRange(.55f, 1.4f));
            Assert.IsTrue(actor.enabled);
            Assert.IsTrue((bool)Call(chase, "ActorOnScreen"));
            Assert.AreEqual("Stage4_Rival_Courier_Doorstep_0", actor.sprite.name);
            Assert.IsFalse(bag.enabled);
            Assert.IsFalse((bool)Read(chase, "IsChasing"));
            Assert.IsFalse((bool)Call(chase, "TryCapture"));
            var openingHint = (RectTransform)Read(chase, "chaseHint");
            Assert.IsTrue(DeliveryUiLayout.Visible(openingHint));
            Assert.AreEqual("사칭하는 배달원에게 접근하세요!", openingHint.GetComponentInChildren<Text>().text);
            Stage3TugPlayTests.Capture("Stage4Rival12Holding");
            Vector3 planted = actor.transform.position;
            var resident = delivery.customers[stop];
            var residentType = Runtime("CookAndRun.Delivery.Stage4ParkResident");
            var target = resident.GetComponent(residentType);
            var bystander = delivery.customers.First(body => body != resident).GetComponent(residentType);
            yield return Until(() => (bool)Read(run, "RivalDeliveryAttemptStarted"));
            var position = resident.transform.position;
            var scale = resident.transform.localScale;
            var pose = resident.sprite;
            var facing = resident.flipX;
            float breathAge = (float)Read(target, "breathAge");
            float otherAge = (float)Read(bystander, "breathAge");
            void AssertStill()
            {
                Assert.IsTrue((bool)Read(target, "HandoffFrozen"));
                Assert.AreEqual(position, resident.transform.position);
                Assert.AreEqual(scale, resident.transform.localScale);
                Assert.AreSame(pose, resident.sprite);
                Assert.AreEqual(facing, resident.flipX);
                Assert.AreEqual(actor.transform.position.x < position.x, resident.flipX);
                Assert.AreEqual(breathAge, Read(target, "breathAge"));
                Assert.IsFalse((bool)Read(bystander, "HandoffFrozen"));
            }
            AssertStill();
            yield return Until(() => actor.sprite.name == "Stage4_Courier_Parcel_Handoff_0");
            Assert.That(Vector3.Distance(planted, actor.transform.position), Is.LessThan(.015f));
            AssertStill();
            Assert.IsTrue(bag.enabled);
            Assert.AreSame(actor.transform, bag.transform.parent);
            Assert.IsFalse((bool)Read(run, "RivalBagHandedOff"));
            Stage3TugPlayTests.Capture("Stage4Rival12OfferingParcel");

            yield return Until(() => ReferenceEquals(bag.transform.parent, resident.transform));
            Assert.IsTrue((bool)Read(run, "RivalBagHandedOff"));
            Assert.AreEqual("Stage4_Courier_Parcel_Handoff_1", actor.sprite.name);
            AssertStill();
            Assert.IsTrue(bag.enabled, "고정된 손님 자세 위에 기존 연출용 봉투를 표시한다.");
            Assert.That(Vector3.Distance((Vector3)Read(chase, "residentHand"), bag.transform.position), Is.LessThan(.18f));
            Stage3TugPlayTests.Capture("Stage4Rival12ParcelReceived");
            yield return Until(() =>
            {
                AssertStill();
                return (float)Read(run, "RivalApproachElapsed") >= 2;
            });
            Assert.AreSame(resident.transform, bag.transform.parent);
            Assert.IsFalse(bag.enabled);
            Assert.AreEqual("접근", ((Text)Read(chase, "label")).text);
            Assert.IsTrue(((RectTransform)Read(chase, "prompt")).gameObject.activeInHierarchy);
            Assert.Greater((float)Read(bystander, "breathAge"), otherAge);
            Stage3TugPlayTests.Capture("Stage4Rival12RecipientWaitsWithGauge");
            Assert.IsFalse(delivery.doorBags[stop].enabled);
            Assert.IsFalse(run.Batch.LeftBags[stop]);
            Assert.AreSame(delivery.doorBags[stop].sprite, bag.sprite);
            Assert.AreEqual(revision, run.Batch.Delivery.Revision);
            Assert.AreEqual(selected, run.SelectedOrder);
            Assert.AreEqual(orders, OrderSnapshot(run.Batch));
            Assert.IsNotNull(run.Batch.Delivery.ReadBag("untouched-by-rival"));
            Assert.IsTrue((bool)Read(run, "RivalBagHandedOff"));

            float startX = actor.transform.position.x;
            float playerY = delivery.Player.position.y;
            settings = (RivalPursuitSettings)Read(chase, "settings");
            originalSeparationDistance = settings.loseChaseDistance;
            // 장거리 달리기와 포박 해제 검증에서는 별도의 거리 이탈을 제외한다.
            settings.loseChaseDistance = ((SpriteRenderer)Read(chase, "map")).bounds.size.x + 1f;
            delivery.Player.position = new Vector3(startX - settings.approachDistance - .25f, playerY);
            yield return null;
            Assert.IsFalse((bool)Read(chase, "IsChasing"));
            delivery.Player.position = new Vector3(startX - settings.approachDistance + .25f, playerY);
            yield return Until(() => (bool)Read(chase, "IsChasing"));
            Assert.Less((float)Read(run, "RivalApproachElapsed"), RivalApproachSeconds);
            StringAssert.StartsWith("Stage4_Rival_Courier_Run_", actor.sprite.name);
            var movement = flow.Session.Stage4CourierChase;
            Assert.That(movement.ThiefX, Is.EqualTo(startX).Within(.01));
            Assert.AreEqual(ThiefEncounterPhase.Chasing, movement.Phase);
            Assert.IsFalse(flow.Session.Stage3Tug.Encountered);
            Assert.IsFalse(IsFrozenRecipient(resident));
            yield return Until(() => (float)Read(target, "breathAge") > breathAge);
            Assert.AreSame(Call(target, "ConversationSprite", Read(target, "breathAge")), resident.sprite);
            yield return Until(() => actor.transform.position.x > startX + .05f);
            Assert.IsFalse((bool)Call(chase, "CanCapture"));
            var hint = (RectTransform)Read(chase, "chaseHint");
            Assert.AreSame(openingHint, hint);
            Assert.IsTrue(DeliveryUiLayout.Visible(hint), "잡기 범위 밖에서도 추격 안내가 보인다.");
            Assert.AreEqual("사칭하는 배달원을 잡으세요!", hint.GetComponentInChildren<Text>().text);
            var hudRoot = (RectTransform)run.hud.transform;
            var hintBounds = DeliveryUiLayout.Bounds(hint, hudRoot);
            var timerBounds = DeliveryUiLayout.Bounds(run.hud.TimerRect, hudRoot);
            Assert.That(hintBounds.center.x, Is.EqualTo(timerBounds.center.x).Within(.01f));
            Assert.Less(hintBounds.yMax, timerBounds.yMin);
            Assert.IsFalse(hint.GetComponentsInChildren<Graphic>().Any(graphic => graphic.raycastTarget));
            Stage3TugPlayTests.Capture("Stage4Rival12Chase");

            delivery.Player.position = new Vector3(startX - 4, playerY);
            double elapsedAtChase = flow.Session.ElapsedSeconds;
            float distance = 0, peakSpeed = 0;
            bool jumped = false;
            var runFrames = new System.Collections.Generic.HashSet<string>();
            var directions = new System.Collections.Generic.HashSet<bool>();
            while (flow.Session.ElapsedSeconds - elapsedAtChase <= 8)
            {
                float previous = actor.transform.position.x;
                yield return null;
                float step = Mathf.Abs(actor.transform.position.x - previous);
                distance += step;
                peakSpeed = Mathf.Max(peakSpeed, step / Time.deltaTime);
                jumped |= movement.IsJumping;
                runFrames.Add(actor.sprite.name);
                directions.Add(actor.flipX);
            }
            Assert.IsFalse(run.Ended);
            Assert.IsTrue((bool)Read(chase, "IsChasing"));
            Assert.Greater(distance, 28f);
            Assert.That(peakSpeed, Is.InRange(6.78f, 8.62f));
            Assert.IsTrue(jumped);
            Assert.AreEqual(ThiefEncounterPhase.Chasing, movement.Phase);
            Assert.AreEqual(2, directions.Count, "맵 끝에서 방향을 바꾸고 달리기를 이어 간다.");
            Assert.Greater(runFrames.Count, 2);
            Assert.IsTrue(runFrames.All(name => name.StartsWith("Stage4_Rival_Courier_Run_")));

            var map = (SpriteRenderer)Read(chase, "map");
            yield return Until(() => !movement.IsJumping && actor.transform.position.x > map.bounds.min.x + 6 &&
                actor.transform.position.x < map.bounds.max.x - 6, 10);
            float routeX = actor.transform.position.x;
            bool wasLeft = actor.flipX;
            float direction = wasLeft ? -1 : 1;
            float ground = (float)Read(chase, "ground");
            delivery.Player.position = new Vector3(routeX - direction * (settings.approachDistance + 1), playerY);
            var obstacle = new GameObject("RivalTestObstacle");
            var collider = obstacle.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(.2f, 8);
            obstacle.transform.position = new Vector3(routeX + direction * .65f, ground + 1);
            Physics2D.SyncTransforms();
            try
            {
                yield return Until(() => actor.flipX != wasLeft, 5);
                Assert.Less(direction * (actor.transform.position.x - routeX), .55f);
                float turnX = actor.transform.position.x;
                yield return null;
                Assert.Less(direction * (actor.transform.position.x - turnX), 0);
            }
            finally { Object.Destroy(obstacle); }

            float chaseX = actor.transform.position.x;
            Assert.IsTrue(flow.LoadGameplayScene("Kitchen"));
            yield return Ready("Kitchen");
            Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
            yield return Ready(run.DeliveryScene);
            chase = Find("CookAndRun.Delivery.RivalDeliveryPursuit");
            yield return Until(() => (bool)Read(chase, "spawned"));
            actor = (SpriteRenderer)Read(chase, "actor");
            Assert.IsTrue((bool)Read(chase, "IsChasing"));
            Assert.That(actor.transform.position.x, Is.EqualTo(chaseX).Within(.25f));

            delivery = Object.FindFirstObjectByType<Stage1DeliveryController>();
            Camera.main.aspect = 16f / 9;
            yield return PressParkInteract(delivery, chase);
            Assert.IsTrue((bool)Read(chase, "IsBound"));
            StringAssert.StartsWith("Stage4_Rival_Courier_Rope_Struggle_", actor.sprite.name);
            Assert.IsFalse((bool)Call(chase, "TryCapture"));
            Vector3 caughtAt = actor.transform.position;
            var boundGauge = (Image)Read(chase, "countdownFill");
            Assert.That(boundGauge.rectTransform.anchorMax.x, Is.EqualTo(.97f).Within(.001f));
            yield return null;
            var boundTrack = (Image)Read(chase, "countdownTrack");
            Assert.IsTrue(boundGauge.gameObject.activeInHierarchy);
            var boundLabel = (Text)Read(chase, "label");
            var boundPrompt = (RectTransform)Read(chase, "prompt");
            var chaseHint = (RectTransform)Read(chase, "chaseHint");
            Assert.AreEqual("포획됨", boundLabel.text);
            Assert.IsTrue(DeliveryUiLayout.Visible(boundPrompt));
            Assert.IsFalse(DeliveryUiLayout.Bounds(boundLabel.rectTransform, boundPrompt)
                .Overlaps(DeliveryUiLayout.Bounds(boundTrack.rectTransform, boundPrompt)));
            Assert.IsFalse(boundTrack.raycastTarget || boundGauge.raycastTarget);
            Assert.AreEqual(chaseHint.sizeDelta.y, boundPrompt.sizeDelta.y);
            Assert.AreEqual(chaseHint.GetComponentInChildren<Text>().fontSize, boundLabel.fontSize);
            Assert.IsFalse(DeliveryUiLayout.Visible(chaseHint));
            Stage3TugPlayTests.Capture("Stage4Rival12Bound");

            Assert.AreEqual(12f, settings.boundSeconds);
            string firstBoundFrame = actor.sprite.name;
            var ropeFrames = new System.Collections.Generic.HashSet<string>();
            int loops = 0;
            while ((float)Read(run, "RivalBoundElapsed") < 4f)
            {
                string previous = actor.sprite.name;
                yield return null;
                ropeFrames.Add(actor.sprite.name);
                if (actor.sprite.name == firstBoundFrame && previous != firstBoundFrame) loops++;
                Assert.IsTrue((bool)Read(chase, "IsBound"));
                Assert.AreEqual(caughtAt, actor.transform.position);
            }
            Assert.AreEqual(6, ropeFrames.Count);
            Assert.GreaterOrEqual(loops, 2);
            Assert.IsTrue(ropeFrames.All(name => name.StartsWith("Stage4_Rival_Courier_Rope_Struggle_")));
            float boundElapsed = (float)Read(run, "RivalBoundElapsed");
            float boundFill = boundGauge.rectTransform.anchorMax.x;
            Assert.That(boundFill, Is.EqualTo(Mathf.Lerp(.03f, .97f, 1 - boundElapsed / 12f)).Within(.01f));
            Stage3TugPlayTests.Capture("Stage4RivalBoundCountdown");
            flow.SetPaused(true);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(boundElapsed, Read(run, "RivalBoundElapsed"));
            Assert.AreEqual(boundFill, boundGauge.rectTransform.anchorMax.x);
            flow.SetPaused(false);
            int loading = flow.BeginLoading();
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(boundElapsed, Read(run, "RivalBoundElapsed"));
            Assert.AreEqual(boundFill, boundGauge.rectTransform.anchorMax.x);
            flow.EndLoading(loading);

            Assert.IsTrue(flow.LoadGameplayScene("Kitchen"));
            yield return Ready("Kitchen");
            Assert.AreEqual(boundElapsed, Read(run, "RivalBoundElapsed"));
            Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
            yield return Ready(run.DeliveryScene);
            chase = Find("CookAndRun.Delivery.RivalDeliveryPursuit");
            yield return Until(() => (bool)Read(chase, "spawned"));
            actor = (SpriteRenderer)Read(chase, "actor");
            delivery = Object.FindFirstObjectByType<Stage1DeliveryController>();
            Assert.IsTrue((bool)Read(chase, "IsBound"));
            Assert.AreEqual(caughtAt, actor.transform.position);
            Assert.That((float)Read(run, "RivalBoundElapsed"), Is.InRange(boundElapsed, boundElapsed + .1f));
            StringAssert.StartsWith("Stage4_Rival_Courier_Rope_Struggle_", actor.sprite.name);

            var gauge = (Image)Read(chase, "countdownFill");
            yield return Until(() => gauge.gameObject.activeInHierarchy);
            Assert.That(gauge.rectTransform.anchorMax.x, Is.EqualTo(boundFill).Within(.02f));
            map = (SpriteRenderer)Read(chase, "map");
            var residents = delivery.customers;
            for (int release = 0; release < 2; release++)
            {
                var nearest = residents.Select((sprite, index) => (sprite, index))
                    .OrderBy(entry => ((Vector2)entry.sprite.transform.position - (Vector2)caughtAt).sqrMagnitude)
                    .First();
                float safeX = nearest.sprite.transform.position.x < map.bounds.center.x
                    ? map.bounds.max.x - .65f : map.bounds.min.x + .65f;
                delivery.Player.position = new Vector3(safeX, playerY);
                if (release == 0)
                {
                    var other = residents.OrderByDescending(sprite =>
                        Mathf.Abs(sprite.transform.position.x - nearest.sprite.transform.position.x)).First();
                    delivery.Player.position = new Vector3(other.transform.position.x, playerY);
                    Physics2D.SyncTransforms();
                    delivery.OpenInteraction();
                    Assert.IsTrue(delivery.firstPerson.IsOpen);
                    yield return null;
                    Assert.IsTrue(delivery.ActivateInteractionSlot(1));
                    yield return null;
                    AssertFirstPersonRivalGauge(delivery, run, chase, "포획됨");
                    float before = gauge.rectTransform.anchorMax.x;
                    float elapsedWhenOpened = (float)Read(run, "RivalBoundElapsed");
                    yield return Until(() => (float)Read(run, "RivalBoundElapsed") >= elapsedWhenOpened + .25f);
                    Assert.Less(gauge.rectTransform.anchorMax.x, before);
                    delivery.SelectBag("untouched-by-rival");
                    delivery.OpenConfirmation();
                    yield return null;
                    Assert.IsTrue(delivery.view.confirmationDestination.gameObject.activeInHierarchy);
                    AssertFirstPersonRivalGauge(delivery, run, chase, "포획됨");
                    Stage3TugPlayTests.Capture("Stage4FirstPersonBoundGauge", Screen.width, Screen.height);

                    run.hud.CloseOrders();
                    yield return null;
                    Assert.IsFalse(run.hud.ordersPanel.activeInHierarchy);
                    AssertFirstPersonRivalGauge(delivery, run, chase, "포획됨");
                }
                float lastBound = 0;
                yield return Until(() =>
                {
                    if (!(bool)Read(chase, "IsBound")) return true;
                    lastBound = (float)Read(run, "RivalBoundElapsed");
                    return false;
                });
                Assert.That(lastBound, Is.InRange(11.94f, 12f));
                Assert.AreEqual(12f, Read(run, "RivalBoundElapsed"));
                Assert.IsFalse((bool)Read(chase, "IsChasing"));
                int stopAtRelease = (int)Read(run, "RivalDeliveryStop");
                float DistanceFromCapture(SpriteRenderer body) =>
                    Vector2.Distance(body.transform.position, caughtAt);
                // 포박 중에도 주민이 이동하므로 해제 프레임의 위치와 비교한다.
                Assert.LessOrEqual(DistanceFromCapture(residents[stopAtRelease]),
                    residents.Min(DistanceFromCapture) + .2f);
                nearest = (residents[stopAtRelease], stopAtRelease);
                float restartX = (float)Read(chase, "doorstepX");
                if (release == 0)
                    Assert.IsTrue(delivery.firstPerson.IsOpen, "포박 해제는 봉투 전달 확인 중에도 진행된다.");
                if (Mathf.Abs(caughtAt.x - restartX) > .2f)
                {
                    Assert.IsTrue((bool)Read(chase, "IsReturning"));
                    Assert.IsFalse((bool)Read(run, "RivalDeliveryAttemptStarted"));
                    Assert.That(actor.transform.position.x, Is.EqualTo(caughtAt.x).Within(.001f));
                    StringAssert.StartsWith("Stage4_Rival_Courier_Run_", actor.sprite.name);
                    yield return null;
                    Assert.That(Mathf.Abs(actor.transform.position.x - restartX), Is.LessThan(Mathf.Abs(caughtAt.x - restartX)));
                    if ((bool)Read(chase, "IsReturning")) Assert.IsFalse(gauge.gameObject.activeInHierarchy);
                }
                yield return Until(() => (bool)Read(run, "RivalDeliveryAttemptStarted"));
                Assert.That(actor.transform.position.x, Is.EqualTo(restartX).Within(.001f));
                Assert.AreEqual(0f, Read(run, "RivalApproachElapsed"));
                var assertStill = CheckStillRecipient(residents, nearest.sprite, actor);
                assertStill();
                Assert.That(gauge.rectTransform.anchorMax.x, Is.EqualTo(.97f).Within(.001f));
                Assert.IsFalse((bool)Read(run, "RivalBagHandedOff"));
                if (release == 0)
                {
                    run.hud.OpenOrders();
                    yield return null;
                    AssertFirstPersonRivalGauge(delivery, run, chase, "접근");
                    Stage3TugPlayTests.Capture("Stage4FirstPersonApproachGauge", Screen.width, Screen.height);
                }
                else Stage3TugPlayTests.Capture("Stage4RivalDeliveryRestart" + release);
                yield return Until(() => (float)Read(run, "RivalApproachElapsed") >= .5f);
                float approachAge = (float)Read(run, "RivalApproachElapsed");
                Assert.That(gauge.rectTransform.anchorMax.x,
                    Is.EqualTo(Mathf.Lerp(.03f, .97f, 1f - approachAge / RivalApproachSeconds)).Within(.01f));
                if (release == 0)
                {
                    AssertFirstPersonRivalGauge(delivery, run, chase, "접근");
                    delivery.Close();
                    delivery.Player.position = new Vector3(safeX, playerY);
                    yield return Until(() => gauge.gameObject.activeInHierarchy && ((RectTransform)Read(chase, "prompt")).pivot != Vector2.one);
                    Assert.That((float)Read(run, "RivalApproachElapsed"), Is.GreaterThanOrEqualTo(approachAge));
                }

                yield return Until(() => (bool)Read(run, "RivalBagHandedOff"));
                Assert.AreSame(nearest.sprite.transform, ((SpriteRenderer)Read(chase, "doorstepBag")).transform.parent);
                assertStill();
                Assert.AreEqual(revision, run.Batch.Delivery.Revision);
                Assert.IsNotNull(run.Batch.Delivery.ReadBag("untouched-by-rival"));

                if (release == 1)
                {
                    yield return Until(() =>
                    {
                        assertStill();
                        return (float)Read(run, "RivalApproachElapsed") >= 2;
                    });
                    Assert.AreEqual("접근", ((Text)Read(chase, "label")).text);
                    break;
                }
                float approachX = restartX + Mathf.Sign(safeX - restartX) * (settings.approachDistance - .25f);
                delivery.Player.position = new Vector3(approachX, playerY);
                yield return Until(() => (bool)Read(chase, "IsChasing"));
                Assert.AreEqual(0, residents.Count(body => IsFrozenRecipient(body)));
                yield return PressParkInteract(delivery, chase);
                Assert.IsTrue((bool)Read(chase, "IsBound"));
                Assert.AreEqual(0, residents.Count(body => IsFrozenRecipient(body)));
                Assert.That((float)Read(run, "RivalBoundElapsed"), Is.LessThan(.1f));
                caughtAt = actor.transform.position;
            }

            yield return Until(() => run.Ended && !actor.enabled);
            StringAssert.Contains("10초 안에", flow.Session.LastResult.FailureReason);
        }
        finally
        {
            if (settings != null) settings.loseChaseDistance = originalSeparationDistance;
            Time.captureDeltaTime = previousDelta;
        }
        yield return new ExitPlayMode();
    }

    [UnityTest] public IEnumerator RivalResumesDeliveryAfterLosingThePlayer()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        float previousDelta = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = .05f;
            Application.runInBackground = true;
            GameplayLoadingBridge.SceneLoader = Direct;
            yield return Direct("Stage_Select");
            var flow = GameFlowController.Instance;
            Assert.IsTrue(flow.TrySelectStage(4));
            yield return Ready("Kitchen");
            var run = Stage1Run.Instance;
            yield return Until(() => run.Batch != null && flow.CanAcceptActions);
            int revision = run.Batch.Delivery.Revision;
            Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
            yield return Ready("Stage4_Delivery");
            var delivery = Object.FindFirstObjectByType<Stage1DeliveryController>();
            var rival = Find("CookAndRun.Delivery.RivalDeliveryPursuit");
            yield return Until(() => (bool)Read(run, "RivalDeliveryAttemptStarted"));
            var residents = delivery.customers;
            int previousStop = (int)Read(run, "RivalDeliveryStop");
            var actor = (SpriteRenderer)Read(rival, "actor");
            CheckStillRecipient(residents, residents[previousStop], actor)();
            yield return StartParkChase(delivery, rival);
            Assert.AreEqual(0, residents.Count(body => IsFrozenRecipient(body)));

            var settings = (RivalPursuitSettings)Read(rival, "settings");
            Assert.AreEqual(8f, settings.loseChaseDistance);
            Assert.AreEqual(1f, settings.loseChaseSeconds);
            var map = ((SpriteRenderer)Read(rival, "map")).bounds;
            float playerY = delivery.Player.position.y;
            float left = map.min.x + .7f, right = map.max.x - .7f;

            void MovePlayer(float x)
            {
                delivery.Player.position = new Vector3(Mathf.Clamp(x, left, right), playerY);
                delivery.playerBody.linearVelocity = Vector2.zero;
                Physics2D.SyncTransforms();
            }

            float FarSide() => actor.transform.position.x < map.center.x ? right : left;
            float Separation() => (float)Read(run, "RivalSeparationElapsed");

            var chase = flow.Session.Stage4CourierChase;
            MovePlayer(FarSide());
            yield return Until(() => Separation() >= .25f);
            Assert.AreSame(chase, flow.Session.Stage4CourierChase);
            Assert.IsTrue((bool)Read(rival, "RequiresCapture"));
            MovePlayer(actor.transform.position.x + (actor.transform.position.x < map.center.x ? 4f : -4f));
            yield return Until(() => Separation() == 0);
            Assert.IsTrue((bool)Read(rival, "IsChasing"));

            MovePlayer(FarSide());
            yield return Until(() => Separation() >= .3f);
            float separated = Separation();
            flow.SetPaused(true);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(separated, Separation());
            Assert.AreSame(chase, flow.Session.Stage4CourierChase);
            flow.SetPaused(false);

            for (int repeat = 0; repeat < 2; repeat++)
            {
                // 이전 손님을 도주 반대쪽에 두어 매번 다른 주민이 선택되는 경우를 검증한다.
                var former = residents[previousStop].transform;
                former.position = new Vector3(delivery.Player.position.x, former.position.y, former.position.z);
                var nearby = residents[(previousStop + 1) % residents.Length].transform;
                nearby.position = new Vector3(actor.transform.position.x, nearby.position.y, nearby.position.z);
                yield return Until(() => !(bool)Read(rival, "IsChasing"));
                Assert.IsFalse(flow.Session.Stage4CourierBound);
                Assert.IsFalse((bool)Read(rival, "RequiresCapture"));
                Assert.AreEqual(0f, Separation());

                int stop = (int)Read(run, "RivalDeliveryStop");
                var lostAt = new Vector2((float)chase.ThiefX, (float)Read(rival, "ground"));
                float DistanceToStop(SpriteRenderer body) => Vector2.Distance(body.transform.position, lostAt);
                Assert.LessOrEqual(DistanceToStop(residents[stop]), residents.Min(DistanceToStop) + .2f);
                Assert.AreNotEqual(previousStop, stop);
                Assert.IsFalse(IsFrozenRecipient(residents[previousStop]));
                if ((bool)Read(rival, "IsReturning"))
                {
                    Assert.IsFalse((bool)Read(run, "RivalDeliveryAttemptStarted"));
                    Assert.AreEqual(0, residents.Count(body => IsFrozenRecipient(body)));
                    StringAssert.StartsWith("Stage4_Rival_Courier_Run_", actor.sprite.name);
                }

                yield return Until(() => (bool)Read(run, "RivalDeliveryAttemptStarted"));
                var recipientBody = residents[stop];
                var assertStill = CheckStillRecipient(residents, recipientBody, actor);
                assertStill();
                float doorstepX = (float)Read(rival, "doorstepX");
                Assert.That(actor.transform.position.x, Is.EqualTo(doorstepX).Within(.01f));
                Assert.AreEqual(0f, Read(run, "RivalApproachElapsed"));
                var fill = (Image)Read(rival, "countdownFill");
                Assert.That(fill.rectTransform.anchorMax.x, Is.EqualTo(.97f).Within(.001f));
                float viewSide = doorstepX < map.center.x ? 1f : -1f;
                MovePlayer(doorstepX + viewSide * (settings.approachDistance + .6f));
                yield return Until(() =>
                {
                    assertStill();
                    return (bool)Read(run, "RivalBagHandedOff");
                });
                var parcel = (SpriteRenderer)Read(rival, "doorstepBag");
                Assert.AreSame(recipientBody.transform, parcel.transform.parent);
                var recipient = recipientBody.GetComponent(Runtime("CookAndRun.Delivery.Stage4ParkResident"));
                float frozenAge = (float)Read(recipient, "breathAge");
                Assert.AreEqual(revision, run.Batch.Delivery.Revision);
                Assert.AreEqual(0, flow.Session.CompletedOrders);
                Stage3TugPlayTests.Capture("Stage4RivalRedeliveryAfterEscape" + (repeat + 1));

                if (repeat == 0)
                {
                    yield return Until(() =>
                    {
                        assertStill();
                        return (float)Read(run, "RivalApproachElapsed") >= 2;
                    });
                    Assert.IsFalse(parcel.enabled);
                    Assert.AreEqual("접근", ((Text)Read(rival, "label")).text);
                }
                MovePlayer(doorstepX + viewSide * .65f);
                yield return Until(() => (bool)Read(rival, "IsChasing"));
                Assert.AreEqual(0, residents.Count(body => IsFrozenRecipient(body)));
                Assert.IsFalse(parcel.enabled);
                yield return Until(() => (float)Read(recipient, "breathAge") > frozenAge);
                Assert.AreNotSame(chase, flow.Session.Stage4CourierChase);
                Assert.IsTrue((bool)Read(rival, "RequiresCapture"));

                previousStop = stop;
                chase = flow.Session.Stage4CourierChase;
                if (repeat == 0)
                {
                    MovePlayer(FarSide());
                    yield return Until(() => Separation() >= .3f);
                }
            }
        }
        finally { Time.captureDeltaTime = previousDelta; }
        yield return new ExitPlayMode();
    }

    static bool IsFrozenRecipient(SpriteRenderer body) =>
        (bool)Read(body.GetComponent(Runtime("CookAndRun.Delivery.Stage4ParkResident")), "HandoffFrozen");

    static Action CheckStillRecipient(SpriteRenderer[] residents, SpriteRenderer recipient, SpriteRenderer rival)
    {
        var position = recipient.transform.position;
        var scale = recipient.transform.localScale;
        var sprite = recipient.sprite;
        bool facing = recipient.flipX;
        return () =>
        {
            CollectionAssert.AreEqual(new[] { recipient }, residents.Where(IsFrozenRecipient).ToArray());
            Assert.AreEqual(position, recipient.transform.position);
            Assert.AreEqual(scale, recipient.transform.localScale);
            Assert.AreSame(sprite, recipient.sprite);
            Assert.AreEqual(facing, recipient.flipX);
            Assert.AreEqual(rival.transform.position.x < position.x, recipient.flipX);
        };
    }

    [UnityTest] public IEnumerator RivalOwnsFOnlyWhenCatchableAndResidentsRemainAvailable()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        float previousDelta = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = .05f;
            Application.runInBackground = true;
            GameplayLoadingBridge.SceneLoader = Direct;
            yield return Direct("Stage_Select");
            var flow = GameFlowController.Instance;
            Assert.IsTrue(flow.TrySelectStage(4));
            yield return Ready("Kitchen");
            var run = Stage1Run.Instance;
            yield return Until(() => run.Batch != null && flow.CanAcceptActions);
            Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
            yield return Ready("Stage4_Delivery");
            var delivery = Object.FindFirstObjectByType<Stage1DeliveryController>();
            var rival = Find("CookAndRun.Delivery.RivalDeliveryPursuit");
            yield return StartParkChase(delivery, rival);

            var actor = (SpriteRenderer)Read(rival, "actor");
            var catchPrompt = (RectTransform)Read(rival, "prompt");
            var resident = delivery.customers.OrderByDescending(customer =>
                Vector2.Distance(customer.transform.position, actor.transform.position)).First();
            float playerY = delivery.Player.position.y;
            delivery.Player.position = new Vector3(resident.transform.position.x, playerY);
            delivery.playerBody.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            yield return null;
            Assert.AreSame(resident.transform, delivery.InteractionTarget);
            Assert.Less(Vector2.Distance(delivery.Player.position, resident.transform.position), delivery.doorInteractionRadius);
            Assert.IsFalse((bool)Call(rival, "CanCapture"));
            Assert.IsTrue(delivery.view.prompt.activeInHierarchy);
            Assert.IsFalse(catchPrompt.gameObject.activeInHierarchy);
            Assert.IsTrue(delivery.CanStartInteraction);
            yield return PressParkInteract(delivery);
            Assert.IsTrue(delivery.firstPerson.IsOpen, "포획 전에도 F로 주민과 대화할 수 있어야 합니다.");
            Assert.IsFalse(flow.Session.Stage4CourierBound);
            delivery.Close();
            Assert.IsNull(delivery.ActiveDestinationId);

            run.hud.OpenOrders();
            yield return null;
            Assert.IsTrue(run.hud.ordersPanel.activeInHierarchy);
            Assert.IsTrue(delivery.playerMovement.isActiveAndEnabled);
            int viewedOrder = run.ViewedOrderIndex;
            int selectedOrder = run.SelectedOrder;
            var route = flow.Session.Stage4CourierChase;
            var map = ((SpriteRenderer)Read(rival, "map")).bounds;
            bool jumped = false;
            yield return Until(() =>
            {
                float rivalX = actor.transform.position.x;
                float side = rivalX < map.center.x ? -.25f : .25f;
                delivery.Player.position = new Vector3(rivalX + side, playerY);
                Physics2D.SyncTransforms();
                jumped |= route.IsJumping;
                return jumped && rivalX > map.min.x + 1.5f && rivalX < map.max.x - 1.5f &&
                    (bool)Call(rival, "CanCapture");
            }, 15);
            Time.captureDeltaTime = .005f;
            // 도주 동선이 어느 쪽이든 실제 주민과 잡기 반경이 같은 위치를 차지하도록 만든다.
            var overlappingResident = delivery.customers.OrderBy(customer =>
                Vector2.Distance(customer.transform.position, delivery.Player.position)).First();
            Vector3 originalPosition = overlappingResident.transform.position;
            overlappingResident.transform.position = new Vector3(delivery.Player.position.x, originalPosition.y, originalPosition.z);
            try
            {
                Physics2D.SyncTransforms();
                yield return null;
                yield return null;
                Assert.AreSame(overlappingResident.transform, delivery.InteractionTarget);
                Assert.Less(Vector2.Distance(delivery.Player.position, overlappingResident.transform.position), delivery.doorInteractionRadius);
                Assert.IsTrue((bool)Call(rival, "CanCapture"));
                Assert.IsFalse(delivery.view.prompt.activeInHierarchy);
                Assert.IsTrue(catchPrompt.gameObject.activeInHierarchy);
                Assert.AreEqual("F로 도둑 잡기", catchPrompt.GetComponentInChildren<Text>().text);
                Assert.IsFalse(DeliveryUiLayout.Visible((RectTransform)Read(rival, "chaseHint")));
                var canvas = (RectTransform)catchPrompt.parent;
                Assert.IsFalse(DeliveryUiLayout.Bounds(catchPrompt, canvas)
                    .Overlaps(DeliveryUiLayout.Bounds((RectTransform)run.hud.ordersPanel.transform, canvas)));
                Stage3TugPlayTests.Capture("Stage4CatchWhileOrdersOpen", Screen.width, Screen.height);

                yield return PressParkInteract(delivery);
                Assert.IsTrue(flow.Session.Stage4CourierBound);
                Assert.IsTrue(run.hud.ordersPanel.activeInHierarchy);
                Assert.AreEqual(viewedOrder, run.ViewedOrderIndex);
                Assert.AreEqual(selectedOrder, run.SelectedOrder);
                Assert.IsNull(delivery.ActiveDestinationId);
                Assert.IsFalse(delivery.firstPerson.IsOpen);
                Assert.IsTrue(delivery.playerMovement.isActiveAndEnabled);

                run.hud.CloseOrders();
                yield return Until(() => delivery.CanStartInteraction && delivery.view.prompt.activeInHierarchy);
                yield return PressParkInteract(delivery);
                Assert.IsTrue(delivery.firstPerson.IsOpen);
            }
            finally { overlappingResident.transform.position = originalPosition; }
        }
        finally { Time.captureDeltaTime = previousDelta; }
        yield return new ExitPlayMode();
    }

    [UnityTest] public IEnumerator RivalTimeoutUsesTenActiveSecondsAndRetryResetsTheEncounter()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        float previousDelta = Time.captureDeltaTime;
        try
        {
            Application.runInBackground = true;
            Time.captureDeltaTime = .05f;
            GameplayLoadingBridge.SceneLoader = Direct;
            yield return Direct("Stage_Select");
            var flow = GameFlowController.Instance;
            Assert.IsTrue(flow.TrySelectStage(4));
            yield return Ready("Kitchen");
            var run = Stage1Run.Instance;
            yield return Until(() => run.Batch != null && flow.CanAcceptActions);
            int attempt = run.AttemptToken;
            Assert.IsFalse(flow.ReportStage4RivalTimeout(attempt), "다른 씬에서는 실패 요청을 수락하지 않는다.");
            Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
            yield return Ready(run.DeliveryScene);
            Camera.main.aspect = 4f / 3;
            var chase = Find("CookAndRun.Delivery.RivalDeliveryPursuit");
            yield return Until(() => (bool)Read(run, "RivalDeliveryAttemptStarted"));
            Assert.AreEqual(0f, Read(run, "RivalApproachElapsed"));
            Assert.That(((Image)Read(chase, "countdownFill")).rectTransform.anchorMax.x, Is.EqualTo(.97f).Within(.001f));
            yield return Until(() => (float)Read(run, "RivalApproachElapsed") >= 2);
            Assert.IsFalse((bool)Read(chase, "IsChasing"));
            float elapsed = (float)Read(run, "RivalApproachElapsed");
            var gauge = (Image)Read(chase, "countdownFill");
            Assert.IsTrue(gauge.gameObject.activeInHierarchy);
            var approachLabel = (Text)Read(chase, "label");
            var approachPrompt = (RectTransform)Read(chase, "prompt");
            var gaugeTrack = (Image)Read(chase, "countdownTrack");
            Assert.AreEqual("접근", approachLabel.text);
            Assert.AreEqual(23, approachLabel.fontSize);
            Assert.IsFalse(DeliveryUiLayout.Bounds(approachLabel.rectTransform, approachPrompt)
                .Overlaps(DeliveryUiLayout.Bounds(gaugeTrack.rectTransform, approachPrompt)));
            float filled = gauge.rectTransform.anchorMax.x;
            Assert.That(filled, Is.EqualTo(Mathf.Lerp(.03f, .97f, 1 - elapsed / RivalApproachSeconds)).Within(.01f));
            Stage3TugPlayTests.Capture("Stage4ApproachGauge", 1024, 768);

            flow.SetPaused(true);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.AreEqual(elapsed, Read(run, "RivalApproachElapsed"));
            Assert.AreEqual(filled, gauge.rectTransform.anchorMax.x);
            Assert.IsFalse(flow.ReportStage4RivalTimeout(attempt));
            flow.SetPaused(false);
            int loading = flow.BeginLoading();
            yield return new WaitForSecondsRealtime(.25f);
            Assert.AreEqual(elapsed, Read(run, "RivalApproachElapsed"));
            Assert.IsFalse(flow.ReportStage4RivalTimeout(attempt));
            flow.EndLoading(loading);

            Assert.IsTrue(flow.LoadGameplayScene("Kitchen"));
            yield return Ready("Kitchen");
            yield return new WaitForSecondsRealtime(.15f);
            Assert.AreEqual(elapsed, Read(run, "RivalApproachElapsed"));
            Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
            yield return Ready(run.DeliveryScene);
            Camera.main.aspect = 16f / 9;
            Assert.That((float)Read(run, "RivalApproachElapsed"), Is.InRange(elapsed, elapsed + .10f));

            chase = Find("CookAndRun.Delivery.RivalDeliveryPursuit");
            yield return Until(() => (bool)Read(chase, "spawned"));
            gauge = (Image)Read(chase, "countdownFill");
            var residents = Object.FindFirstObjectByType<Stage1DeliveryController>().customers;
            var recipient = residents[(int)Read(run, "RivalDeliveryStop")];
            var assertStill = CheckStillRecipient(residents, recipient, (SpriteRenderer)Read(chase, "actor"));
            yield return Until(() =>
            {
                assertStill();
                return (float)Read(run, "RivalApproachElapsed") >= RivalApproachSeconds - .2f;
            });
            Assert.That(gauge.rectTransform.anchorMax.x, Is.InRange(.03f, .07f));
            Assert.IsFalse(run.Ended);
            float lastActiveTime = 0;
            yield return Until(() =>
            {
                if (run.Ended) return true;
                lastActiveTime = (float)Read(run, "RivalApproachElapsed");
                return false;
            });
            Assert.That(lastActiveTime, Is.InRange(RivalApproachSeconds - .06f, RivalApproachSeconds));
            Assert.IsFalse(IsFrozenRecipient(recipient));
            Assert.IsTrue(GameplayLoadingBridge.IsStageFailure);
            Assert.AreEqual(4, flow.Session.LastResult.ChapterNumber);
            StringAssert.Contains("10초 안에", flow.Session.LastResult.FailureReason);
            Assert.IsFalse(flow.ReportStage4RivalTimeout(attempt));

            yield return Until(() => GameObject.Find("FailureCanvas") != null);
            var failure = GameObject.Find("FailureCanvas");
            Stage3TugPlayTests.Capture("Stage4Rival12Timeout");
            var retry = failure.GetComponentsInChildren<Button>().Single(button => button.name == "Retry");
            Assert.IsTrue(retry.interactable);
            retry.onClick.Invoke();
            yield return Ready("Kitchen");
            Assert.AreNotEqual(attempt, run.AttemptToken);
            Assert.IsFalse(GameplayLoadingBridge.IsStageFailure);
            Assert.AreEqual(0f, Read(run, "RivalApproachElapsed"));
            Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
            yield return Ready(run.DeliveryScene);
            Camera.main.aspect = 16f / 9;
            chase = Find("CookAndRun.Delivery.RivalDeliveryPursuit");
            yield return Until(() => (bool)Read(chase, "spawned"));
            Assert.That((float)Read(run, "RivalApproachElapsed"), Is.LessThan(.2f));
            Assert.IsFalse((bool)Read(chase, "IsChasing"));
            Assert.IsFalse((bool)Read(chase, "IsBound"));
        }
        finally { Time.captureDeltaTime = previousDelta; }
        yield return new ExitPlayMode();
    }

    [UnityTest] public IEnumerator Stage4DeliveryUsesStage3HudAndDeliveryWindowGeometry()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        float previousDelta = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 60;
            Application.runInBackground = true;
            GameplayLoadingBridge.SceneLoader = Direct;
            var reference = new System.Collections.Generic.Dictionary<string, Vector2>();
            DeliveryAssetPack art = null;
            Font font = null;

            foreach (int stage in new[] { 3, 4 })
            {
                void Match(string name, Vector2 actual)
                {
                    if (stage == 3) reference.Add(name, actual);
                    else Assert.That(Vector2.Distance(reference[name], actual), Is.LessThan(.25f), name);
                }

                yield return Direct("Stage_Select");
                yield return TutorialTestActions.AcceptStageIntroduction();
                var flow = GameFlowController.Instance;
                Assert.IsTrue(flow.TrySelectStage(stage));
                yield return Until(() => SceneManager.GetActiveScene().name == "Kitchen");
                yield return Until(() =>
                {
                    if (stage == 3) TutorialTestActions.ClickBriefingIfVisible();
                    return flow.CanAcceptActions && Stage1Run.Instance?.Batch?.OrderIds.Length == 3;
                });
                var run = Stage1Run.Instance;
                var order = run.Batch.OrderIds.Select(run.Batch.Delivery.ReadOrder)
                    .OrderBy(value => Array.IndexOf(run.stageData.addresses, value.destinationId)).First();
                Assert.IsTrue(run.TryReceiveCookedBag(new Bag { id = "ui-comparison", contents = order.expected }, run.AttemptToken));
                Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
                yield return Ready("Stage" + stage + "_Delivery");
                yield return null;

                Camera.main.aspect = 16f / 9;
                var delivery = Object.FindFirstObjectByType<Stage1DeliveryController>();
                var view = delivery.view;
                var hud = run.hud;
                int stop = Array.IndexOf(run.stageData.addresses, order.destinationId);
                if (stage == 4)
                {
                    run.SelectedOrder = Array.IndexOf(run.Batch.OrderIds, order.orderId);
                    yield return CaptureParkRival(delivery, Find("CookAndRun.Delivery.RivalDeliveryPursuit"));
                }
                var interaction = stage == 4 ? delivery.customers[stop].transform : delivery.doors[stop];
                delivery.player.position = new Vector3(interaction.position.x, delivery.player.position.y);
                delivery.playerBody.linearVelocity = Vector2.zero;
                yield return Until(() => delivery.CanStartInteraction && view.prompt.activeInHierarchy);
                yield return null;

                if (stage == 3) { art = view.assetPack; font = hud.travelLabel.font; }
                else { Assert.AreSame(art, view.assetPack); Assert.AreSame(font, hud.travelLabel.font); }
                Assert.IsTrue(DeliveryUiLayout.Visible(hud.TimerRect));
                Match("Timer position", hud.TimerRect.anchoredPosition);
                Match("Timer size", hud.TimerRect.rect.size);
                Match("Order tab position", ((RectTransform)hud.orders.transform).anchoredPosition);
                Match("Order tab size", ((RectTransform)hud.orders.transform).rect.size);
                Match("Interaction prompt size", ((RectTransform)view.prompt.transform).rect.size);
                Stage3TugPlayTests.Capture("DeliveryUiStage" + stage + "_Travel");

                hud.orders.onClick.Invoke();
                yield return null;
                Assert.IsTrue(hud.ordersPanel.activeInHierarchy);
                var board = (RectTransform)hud.ordersPanel.transform;
                Match("Order board position", board.anchoredPosition);
                Match("Order board width", new Vector2(board.rect.width, hud.ordersClose.GetComponent<RectTransform>().rect.width));
                Stage3TugPlayTests.Capture("DeliveryUiStage" + stage + "_Orders");
                hud.CloseOrders();
                yield return Until(() => !hud.ordersPanel.activeInHierarchy && hud.orders.gameObject.activeInHierarchy);

                yield return PressParkInteract(delivery);
                yield return null;
                Assert.AreEqual(order.destinationId, delivery.ActiveDestinationId);
                Assert.IsTrue(hud.ordersPanel.activeInHierarchy);
                Assert.IsNull(Object.FindFirstObjectByType<DeliveryMinimap>());
                Assert.IsFalse(DeliveryUiLayout.Visible(hud.TimerRect));
                var actions = (RectTransform)view.actionArea.transform;
                Assert.IsTrue(actions.gameObject.activeInHierarchy);
                if (stage == 3)
                {
                    Match("Delivery action position", actions.anchoredPosition);
                    Match("Delivery action size", actions.rect.size);
                }
                else
                {
                    Assert.IsTrue(view.actionButtons[3].gameObject.activeInHierarchy);
                    Assert.IsFalse(view.actionButtons[0].gameObject.activeSelf);
                }
                Match("Door order position", board.anchoredPosition);
                Stage3TugPlayTests.Capture("DeliveryUiStage" + stage + "_Interaction");

                view.menuClose.onClick.Invoke();
                yield return Until(() => delivery.CanStartInteraction && !actions.gameObject.activeInHierarchy && DeliveryUiLayout.Visible(hud.TimerRect));
                yield return PressParkInteract(delivery);
                yield return null;
                Assert.IsTrue(delivery.ActivateInteractionSlot(stage == 4 ? 1 : 3));
                yield return DeliveryInteractionLayoutTests.HoverAndClickBag(view, "ui-comparison");
                delivery.OpenConfirmation();
                yield return null;
                var window = (RectTransform)view.window.transform;
                Assert.IsTrue(view.confirmationDestination.gameObject.activeInHierarchy);
                if (stage == 4)
                {
                    StringAssert.Contains("인상착의", view.confirmationDestination.text);
                    StringAssert.DoesNotContain("번지", view.confirmationDestination.text);
                }
                else StringAssert.Contains(run.DestinationLabel(order.destinationId), view.confirmationDestination.text);
                Assert.AreSame(art.confirmPanel, view.window.GetComponent<Image>().sprite);
                Match("Confirmation width and height", window.rect.size);
                Match("Confirmation button position", ((RectTransform)view.primary.transform).anchoredPosition);
                var canvas=(RectTransform)view.transform;
                var windowBounds=DeliveryUiLayout.Bounds(window,canvas);
                var orderCard=(RectTransform)hud.ordersPanel.transform;
                if(DeliveryUiLayout.Visible(orderCard))
                    Assert.IsFalse(windowBounds.Overlaps(DeliveryUiLayout.Bounds(orderCard,canvas)));
                if(delivery.firstPerson.npc.gameObject.activeInHierarchy)
                {
                    var portrait=stage==4?(Rect)Call(delivery.firstPerson,"ParkBodyBounds",canvas):delivery.firstPerson.Stage3FaceBounds(canvas);
                    Assert.IsFalse(windowBounds.Overlaps(portrait));
                }
                Assert.That(((RectTransform)view.primary.transform).anchoredPosition.x,Is.GreaterThan(0));
                Assert.That(((RectTransform)view.secondary.transform).anchoredPosition.x,Is.LessThan(0));
                Stage3TugPlayTests.Capture("DeliveryUiStage" + stage + "_Confirmation");
                view.primary.onClick.Invoke();

                yield return Until(() => delivery.ReactionFinished);
                yield return null;
                Assert.IsNotNull(delivery.LastResult);
                Assert.AreEqual(1, flow.Session.CompletedOrders);
                Assert.AreSame(art.resultPanel, view.window.GetComponent<Image>().sprite);
                Assert.IsTrue(view.resultDetails.gameObject.activeInHierarchy);
                Match("Result width and height", window.rect.size);
                Match("Result details position", ((RectTransform)view.resultDetails.transform).anchoredPosition);
                Assert.Less(window.anchoredPosition.x, 0);
                Stage3TugPlayTests.Capture("DeliveryUiStage" + stage + "_Result");
                view.resultDetails.onClick.Invoke();
                Assert.AreEqual("요약 보기", view.resultDetails.GetComponentInChildren<Text>(false).text);
                view.primary.onClick.Invoke();
                yield return Until(() => !delivery.IsModalOpen);
                Assert.IsTrue(flow.ReturnToStageSelection());
                yield return Ready("Stage_Select");
            }
        }
        finally { Time.captureDeltaTime = previousDelta; }
        yield return new ExitPlayMode();
    }

    [UnityTest] public IEnumerator Stage4ParkUsesSharedDeliveryUiAndConfirmsActualResults()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        float previousDelta = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 60;
            yield return ParkDeliveryJourney(false);
            yield return ParkDeliveryJourney(true);
            yield return ParkDeliveryJourney(true, bindBeforeFinal: true);
        }
        finally { Time.captureDeltaTime = previousDelta; }
        yield return new ExitPlayMode();
    }

    static IEnumerator ParkDeliveryJourney(bool clearStage, bool bindBeforeFinal = false)
    {
        Application.runInBackground = true;
        GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select");
        var flow = GameFlowController.Instance;
        Assert.IsTrue(flow.TrySelectStage(4));
        yield return Ready("Kitchen");
        var run = Stage1Run.Instance;
        yield return Until(() => run.Batch?.OrderIds.Length == 3 && flow.CanAcceptActions);
        var orders = run.Batch.OrderIds.Select(run.Batch.Delivery.ReadOrder).OrderBy(order => order.destinationId).ToArray();
        var shownRecipes = OrderSnapshot(run.Batch);
        foreach (var order in clearStage ? orders : orders.Take(1))
        {
            var layers = BuildOrderRecipe(order.expected.burgers.Single()).ToArray();
            var burger = new BurgerRecipe(clearStage ? layers.Reverse() : layers.Prepend(BurgerIngredient.Tofu));
            var bag = PackForOrder(burger, order);
            bag.id = "park-" + order.destinationId;
            Assert.IsTrue(run.TryReceiveCookedBag(bag, run.AttemptToken));
        }

        run.hud.travel.onClick.Invoke();
        yield return Ready("Stage4_Delivery");
        yield return Until(() => flow.CanAcceptActions);
        Assert.AreSame(run, Stage1Run.Instance);
        Assert.AreEqual(shownRecipes, OrderSnapshot(run.Batch));
        var delivery = Object.FindFirstObjectByType<Stage1DeliveryController>();
        Camera.main.aspect = 16f / 9;
        var follow = Camera.main.GetComponent<Stage1CameraFollow>();
        Assert.AreEqual("park_delivery", follow.map.sprite.name);
        Assert.AreEqual(new Vector2(2172, 724), follow.map.sprite.rect.size);
        Assert.AreEqual(follow.map.transform.localScale.x, follow.map.transform.localScale.y);
        var floor = GameObject.Find("Floor").GetComponent<BoxCollider2D>();
        var image = follow.map.sprite;
        float pathY = follow.map.transform.TransformPoint(new Vector3(0, (image.rect.height - 576 - image.pivot.y) / image.pixelsPerUnit, 0)).y;
        Assert.AreEqual(pathY, floor.bounds.max.y, .001f);
        Assert.IsNull(Object.FindFirstObjectByType<DeliveryMinimap>());
        Assert.IsNotNull(delivery.firstPerson);
        Assert.IsFalse(delivery.firstPerson.IsOpen);

        // 씬의 이동 컴포넌트가 준비된 뒤 실제 물리 위치로 접근을 확인한다.
        yield return null;
        Physics2D.SyncTransforms();
        float startX = delivery.playerBody.position.x;
        var simulation = Physics2D.simulationMode;
        var movementInput = delivery.playerMovement.GetType().GetField("moveX", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(movementInput);
        try
        {
            Physics2D.simulationMode = SimulationMode2D.Script;
            for (int i = 0; i < 40 && delivery.playerBody.position.x < delivery.customers[0].transform.position.x - .2f; i++)
            {
                movementInput.SetValue(delivery.playerMovement, 1f);
                Call(delivery.playerMovement, "FixedUpdate");
                Physics2D.Simulate(Time.fixedDeltaTime);
            }
            Assert.Greater(delivery.playerBody.position.x, startX + .5f);
            Assert.LessOrEqual(Vector2.Distance(delivery.playerBody.position, delivery.customers[0].transform.position), delivery.doorInteractionRadius);
        }
        finally
        {
            movementInput.SetValue(delivery.playerMovement, 0f);
            delivery.playerBody.linearVelocity = Vector2.zero;
            Physics2D.simulationMode = simulation;
        }
        yield return Until(() => delivery.CanStartInteraction, 3);
        run.hud.orders.onClick.Invoke();
        yield return null;
        Assert.IsTrue(run.hud.ordersPanel.activeInHierarchy);
        for (int i = 0; i < (clearStage ? run.Batch.OrderIds.Length : 1); i++)
        {
            var tab = run.hud.ordersPanel.GetComponentsInChildren<Button>().Single(button => button.name == "Order" + i);
            tab.onClick.Invoke();
            yield return null;
            var viewedOrder = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);
            yield return VerifyParkOrderBoard(run.hud, viewedOrder, automatic: false, capture: clearStage);
        }
        run.hud.CloseOrders();

        var rival = Find("CookAndRun.Delivery.RivalDeliveryPursuit");
        int delivered = 0;
        foreach (var order in clearStage ? orders : orders.Take(1))
        {
            yield return CaptureParkRival(delivery, rival);
            int stop = Array.IndexOf(run.stageData.addresses, order.destinationId);
            run.SelectedOrder = Array.IndexOf(run.Batch.OrderIds, order.orderId);
            delivery.player.position = new Vector3(delivery.customers[stop].transform.position.x, delivery.player.position.y, 0);
            delivery.playerBody.linearVelocity = Vector2.zero;
            yield return null;
            Assert.IsTrue(delivery.CanStartInteraction);
            if (stop == 0)
                yield return PressParkInteract(delivery);
            else
                delivery.OpenInteraction();
            yield return null;
            Assert.AreEqual(order.destinationId, delivery.ActiveDestinationId);
            Assert.IsTrue(run.hud.ordersPanel.activeInHierarchy);

            if (clearStage)
                yield return VerifyParkOrderBoard(run.hud, order, automatic: true, capture: true);

            Assert.AreEqual(DeliveryCustomerState.Available, delivery.CustomerState);
            Assert.IsTrue(delivery.customers[stop].enabled);
            Assert.AreSame(delivery.customers[stop].transform, delivery.InteractionTarget);
            Stage3TugPlayTests.Capture("Stage4ParkResident");
            Assert.IsTrue(delivery.ActivateInteractionSlot(1));

            delivery.SelectBag("park-" + order.destinationId);
            delivery.OpenConfirmation();
            if (clearStage && delivered == 2 && !bindBeforeFinal)
            {
                // 마지막 확인 창을 연 채 포박이 풀리면 배달을 마쳐도 재포획을 기다린다.
                yield return Until(() => !flow.Session.Stage4CourierBound);
                Assert.IsTrue(delivery.firstPerson.IsOpen);
            }
            delivery.Confirm();
            Assert.IsNotNull(delivery.LastResult);
            Assert.AreEqual(clearStage, delivery.LastResult.Success);
            Assert.AreEqual(++delivered, flow.Session.CompletedOrders);
            if (delivered == 3)
            {
                if (!bindBeforeFinal)
                {
                    Assert.IsFalse(flow.IsStageClearPending);
                    Assert.IsTrue(flow.Session.Stage4AwaitingCourierCapture);
                    Assert.AreEqual(0, run.Batch.Delivery.BagCount);
                    yield return Until(() => delivery.ReactionFinished);
                    delivery.view.primary.onClick.Invoke();
                    yield return Until(() => !delivery.IsModalOpen &&
                        DeliveryUiLayout.Visible((RectTransform)Read(rival, "chaseHint")));
                    var hint = (RectTransform)Read(rival, "chaseHint");
                    Assert.AreEqual("경쟁사 직원을 잡으세요!", hint.GetComponentInChildren<Text>().text);
                    Stage3TugPlayTests.Capture("Stage4ParkWaitingForCapture");
                    yield return CaptureParkRival(delivery, rival);
                }
                Assert.IsTrue(flow.Session.Stage4CourierBound);
                Assert.IsFalse(flow.TryClearStage4(), "결과를 중복 예약할 수 없다.");
                Assert.IsTrue(flow.IsStage4EndingPending);
                Assert.IsFalse(flow.IsStageClearPending);
                yield return Until(() => GameObject.Find("Stage4EndingCanvas") != null);
                var ending = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(c => c.GetType().Name == "Stage4Ending");
                ending.GetType().GetMethod("Skip").Invoke(ending, null);
                yield return Until(() => flow.IsStageClearPending && !GameplayLoadingBridge.IsTransitionActive && run.hud.resultImage.gameObject.activeInHierarchy);
                Stage3TugPlayTests.Capture("Stage4ParkClear");
            }
            else
            {
                yield return Until(() => delivery.ReactionFinished);
                StringAssert.Contains(clearStage ? "음식 — 성공" : "재료 수량", delivery.view.body.text);
                Stage3TugPlayTests.Capture(clearStage ? "Stage4ParkSuccess" : "Stage4ParkMismatch");
                delivery.view.primary.onClick.Invoke();
                yield return null;
                Assert.IsFalse(delivery.IsModalOpen);
            }
        }

        Assert.AreEqual(0, run.Batch.Delivery.BagCount);
        if (clearStage)
        {
            Assert.AreEqual(3, flow.Session.AccurateOrders);
            StringAssert.Contains("스테이지 선택으로 돌아갑니다", run.hud.resultText.text);
            run.hud.menu.onClick.Invoke();
        }
        else Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Ready("Stage_Select");
    }

    static IEnumerator CaptureParkRival(Stage1DeliveryController delivery, Component rival)
    {
        if ((bool)Read(rival, "IsBound")) yield break;
        yield return StartParkChase(delivery, rival);
        yield return PressParkInteract(delivery, rival);
        Assert.IsTrue(GameFlowController.Instance.Session.Stage4CourierBound);
    }

    static IEnumerator StartParkChase(Stage1DeliveryController delivery, Component rival)
    {
        if ((bool)Read(rival, "IsChasing")) yield break;
        yield return Until(() => (bool)Read(rival, "spawned") && !(bool)Read(rival, "IsReturning"));
        var actor = (SpriteRenderer)Read(rival, "actor");
        var map = (SpriteRenderer)Read(rival, "map");
        float x = Mathf.Clamp(actor.transform.position.x - .65f, map.bounds.min.x + .55f, map.bounds.max.x - .55f);
        delivery.Player.position = new Vector3(x, delivery.Player.position.y);
        Physics2D.SyncTransforms();
        yield return Until(() => (bool)Read(rival, "IsChasing"));
    }

    static void AssertFirstPersonRivalGauge(Stage1DeliveryController delivery, Stage1Run run, Component rival, string state)
    {
        Assert.IsTrue(delivery.firstPerson.IsOpen);
        var gauge = (RectTransform)Read(rival, "prompt");
        var root = (RectTransform)gauge.parent;
        Assert.IsTrue(DeliveryUiLayout.Visible(gauge));
        Assert.AreEqual(Vector2.one, gauge.anchorMin);
        Assert.AreEqual(Vector2.one, gauge.anchorMax);
        Assert.AreEqual(new Vector2(-16, -16), gauge.anchoredPosition);
        Assert.AreEqual(state, gauge.GetComponentInChildren<Text>().text);
        Assert.Greater(gauge.localScale.x, 0);
        Assert.IsFalse(gauge.GetComponentsInChildren<Graphic>().Any(graphic => graphic.raycastTarget));
        var bounds = DeliveryUiLayout.Bounds(gauge, root);
        Assert.That(root.rect.xMax - bounds.xMax, Is.EqualTo(16).Within(.5f));
        Assert.That(root.rect.yMax - bounds.yMax, Is.EqualTo(16).Within(.5f));
        var orders = (RectTransform)run.hud.ordersPanel.transform;
        if (DeliveryUiLayout.Visible(orders)) Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds(orders, root)));
        var deliveryWindow = (RectTransform)delivery.view.window.transform;
        if (DeliveryUiLayout.Visible(deliveryWindow))
            Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds(deliveryWindow, root)));
        Assert.IsFalse(bounds.Overlaps(DeliveryUiLayout.Bounds(delivery.firstPerson.npc.rectTransform, root)));
    }

    static IEnumerator VerifyParkOrderBoard(Stage1HUD hud, DeliveryOrder order, bool automatic, bool capture)
    {
        var panel = (RectTransform)hud.ordersPanel.transform;
        var viewport = (RectTransform)panel.Find("OrderViewport");
        var details = viewport.Find("Details");
        var burger = order.expected.burgers.Single();
        var foodSection = panel.Find("FoodSection").GetComponent<Button>();
        var deliverySection = panel.Find("DeliverySection").GetComponent<Button>();
        Assert.AreEqual(!automatic, foodSection.gameObject.activeInHierarchy);
        Assert.AreEqual(!automatic, deliverySection.gameObject.activeInHierarchy);
        if (!automatic)
        {
            foodSection.onClick.Invoke();
            yield return null;
        }
        OrderBoardAssertions.Picture(panel, order);
        Assert.IsNull(details.Find("LayerOrder_0"));
        var request = details.Find("SpecialRequest").GetComponent<Text>();
        Assert.AreEqual(order.requestText, request.text);
        Assert.LessOrEqual(request.preferredHeight, request.rectTransform.rect.height + .25f);
        Assert.IsFalse(panel.GetComponentsInChildren<Text>().Any(text => text.text.Contains("번지")));
        var total = details.Find("TotalIngredients_0").GetComponent<Text>();
        StringAssert.Contains($"전체 재료 총 {burger.ingredients.Sum(item => item.count)}개", total.text);
        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, total.transform);
        Assert.GreaterOrEqual(bounds.min.y + .25f, viewport.rect.yMin);
        Assert.LessOrEqual(bounds.max.y - .25f, viewport.rect.yMax);

        if (!automatic)
        {
            deliverySection.onClick.Invoke();
            yield return null;
        }
        Assert.AreEqual("인상착의", details.Find("RecipientHeading").GetComponent<Text>().text);
        var recipient = details.Find("RecipientAppearance").GetComponent<Text>();
        Assert.AreEqual(ParkClues[order.customerId], recipient.text);
        Assert.LessOrEqual(recipient.preferredHeight, recipient.rectTransform.rect.height + .25f);

        var root = (RectTransform)hud.transform;
        var panelBounds = DeliveryUiLayout.Bounds(panel, root);
        if (automatic)
        {
            Assert.IsFalse(DeliveryUiLayout.Visible(hud.HeaderRect));
            Assert.That(panel.anchoredPosition.y, Is.EqualTo(-16f).Within(.25f));
        }
        else Assert.Less(panelBounds.yMax, DeliveryUiLayout.Bounds(hud.HeaderRect, root).yMin);
        Assert.Greater(panelBounds.yMin, root.rect.yMin);
        Assert.Less(panelBounds.xMax, root.rect.xMax);

        if (capture)
        {
            string kind = RecipeGroup(order) == 0 ? "PattyFree" : RecipeGroup(order) == 2 ? "BurgerAndCola" : "Basic";
            string name = "Stage4OrderBoard_" + (automatic ? "Door_" : "Tabs_") + kind;
            Stage3TugPlayTests.Capture(name + "_16x9");
            Camera.main.aspect = 4f / 3;
            yield return null;
            Stage3TugPlayTests.Capture(name + "_4x3", 1024, 768);
            Camera.main.aspect = 16f / 9;
            yield return null;
        }
        if (!automatic)
        {
            foodSection.onClick.Invoke();
            yield return null;
        }
    }

    static IEnumerator FollowUntilCatchable(Component rival, Stage1DeliveryController delivery, bool awayFromDoors = false)
    {
        var actor = (SpriteRenderer)Read(rival, "actor");
        float footY = delivery.Player.position.y;
        yield return Until(() =>
        {
            float x = actor.transform.position.x;
            delivery.Player.position = new Vector3(x - .25f, footY);
            Physics2D.SyncTransforms();
            return GameFlowController.Instance.Session.Stage4CourierChase.PhaseSeconds > .15 &&
                (!awayFromDoors || delivery.doors.All(door => Mathf.Abs(x - door.position.x) >
                delivery.doorInteractionRadius + .25f)) && (bool)Call(rival, "CanCapture");
        }, 10);
    }

    internal static IEnumerator PressParkInteract(Stage1DeliveryController delivery, Component rival = null)
    {
        var previous = InputSystem.settings;
        var input = Object.Instantiate(previous);
        input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = input;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            InputSystem.EnableDevice(keyboard);
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
            yield return null;
            if (rival != null) yield return FollowUntilCatchable(rival, delivery);

            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            InputSystem.Update();
            Assert.AreSame(keyboard, Keyboard.current);
            Assert.IsTrue(keyboard.fKey.wasPressedThisFrame);
            Call(delivery, "Update");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = previous;
            Object.Destroy(input);
        }
    }

    [UnityTest] public IEnumerator Stage4SharesOneOrTwoSabotagesAcrossIngredientsAndKeepsTheirInventoryArt()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return ReplacementJourney();
        yield return new ExitPlayMode();
    }

    static IEnumerator ReplacementJourney()
    {
        Application.runInBackground = true;
        GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select");
        var flow = GameFlowController.Instance;
        Assert.IsTrue(flow.TrySelectStage(4));
        yield return Ready("Kitchen");
        Assert.IsTrue(flow.LoadGameplayScene("Making_Burger"));
        yield return Ready("Making_Burger");
        yield return null;
        var assembly = Find("CookAndRun.Cooking.BurgerAssemblyController");
        var inventory = Find("CookAndRun.Cooking.KitchenPattyInventory");
        var view = Find("CookAndRun.Cooking.KitchenInventoryView");
        var stock = Runtime("CookAndRun.Cooking.PattyTrayStock").GetProperty("Instance").GetValue(null);
        var finish = (Button)Read(assembly, "TutorialFinishButton");
        var normalInputs = new[] { BurgerIngredient.Patty, BurgerIngredient.Ketchup, BurgerIngredient.Lettuce,
            BurgerIngredient.Mustard, BurgerIngredient.Onion, BurgerIngredient.Mayonnaise, BurgerIngredient.Cheese };
        var replacements = new[] { BurgerIngredient.ToyCar, BurgerIngredient.Kimchi, BurgerIngredient.Tofu, BurgerIngredient.Seaweed };
        Assert.AreEqual(BurgerIngredient.ToyCar, BurgerDraftWorkspace.NextOddIngredient);
        Assert.IsNull(Call(assembly, "IngredientArtwork", BurgerIngredient.GummyBear));
        Assert.IsNull(Call(assembly, "IngredientArtwork", BurgerIngredient.MiniDonut));

        Select(assembly, BurgerIngredient.Patty);
        Assert.IsTrue(BurgerDraftWorkspace.NeedsSabotagePlan(0));
        Assert.IsFalse((bool)Call(assembly, "TryPlaceSelectedIngredient"));
        Assert.IsTrue(BurgerDraftWorkspace.NeedsSabotagePlan(0));
        Assert.AreEqual(BurgerIngredient.ToyCar, BurgerDraftWorkspace.NextOddIngredient);
        var singlePatty = new KitchenInventoryState(8);
        Assert.IsTrue(singlePatty.TryAdd(FoodItem.CookedPatty));
        Assert.AreEqual(1, Call(stock, "Deposit", singlePatty));
        Call(stock, "NotifyChanged");

        var randomState = UnityEngine.Random.state;
        try
        {
            UnityEngine.Random.InitState(261);
            var counts = new System.Collections.Generic.HashSet<int>();
            for (int sample = 0; sample < 12; sample++)
            {
                const int slot = 0;
                Assert.IsTrue((bool)Call(assembly, "SelectDraft", slot));
                for (int input = 0; input < 6; input++)
                {
                    Place(assembly, BurgerIngredient.Lettuce);
                    if (!BurgerRecipe.IsSabotage(BurgerDraftWorkspace.Read(slot).Last())) continue;
                    int count = BurgerDraftWorkspace.SabotageCount(slot);
                    Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
                    Assert.AreEqual(count, BurgerDraftWorkspace.SabotageCount(slot));
                }
                counts.Add(BurgerDraftWorkspace.SabotageCount(slot));
                Assert.IsFalse(BurgerDraftWorkspace.HasPendingSabotage(slot));
                BurgerDraftWorkspace.Clear(slot);
                yield return null;
            }
            CollectionAssert.AreEquivalent(new[] { 1, 2 }, counts);
        }
        finally
        {
            UnityEngine.Random.state = randomState;
            BurgerDraftWorkspace.Reset();
        }

        for (int i = 0; i < normalInputs.Length; i++)
        {
            var replacement = replacements[i % replacements.Length];
            const int slot = 0;
            var next = BurgerDraftWorkspace.NextOddIngredient;
            Assert.IsTrue((bool)Call(assembly, "SelectDraft", slot));
            BurgerDraftWorkspace.PlanSabotage(slot, 2);
            Place(assembly, BurgerIngredient.BottomBun);
            Select(assembly, normalInputs[i]);
            CollectionAssert.AreEqual(new[] { BurgerIngredient.BottomBun }, BurgerDraftWorkspace.Read(slot));
            Assert.AreEqual(next, BurgerDraftWorkspace.NextOddIngredient, "선택과 슬롯 이동은 교대 순서를 소비하지 않는다.");
            // F는 이 공통 추가 경로를 부른다. 같은 위치에 정상 레이어가 더 생기지 않는지 확인한다.
            Call(assembly, "HandleAssemblyInteraction");
            CollectionAssert.AreEqual(new[] { BurgerIngredient.BottomBun, replacement }, BurgerDraftWorkspace.Read(slot));
            Assert.AreEqual(replacements[(i + 1) % replacements.Length], BurgerDraftWorkspace.NextOddIngredient);
            Assert.AreEqual(0, Read(assembly, "PlacedPattyCount"));
            var root = (Transform)Read(assembly, "layerRoot");
            var layer = root.GetComponentsInChildren<SpriteRenderer>().Last();
            Assert.AreEqual("Odd" + replacement, layer.sprite.name);
            Assert.Less(layer.sprite.rect.width, layer.sprite.texture.width);
            var landingFeedback = Runtime("CookAndRun.Cooking.IngredientLandingFeedback");
            yield return Until(() => root.GetComponentInChildren(landingFeedback) == null, 5);
            var bun = root.GetComponentsInChildren<SpriteRenderer>().First();
            Assert.That(layer.bounds.size.x / bun.bounds.size.x, Is.InRange(.80f, .90f));
            Assert.That(layer.bounds.center.x, Is.EqualTo(bun.bounds.center.x).Within(.001f));
            Assert.That(layer.transform.localScale.x, Is.EqualTo(layer.transform.localScale.y).Within(.001f));
            if (i < replacements.Length) Stage3TugPlayTests.Capture("Stage4Alternation_" + replacement, 1024, 576);
            Place(assembly, BurgerIngredient.TopBun);
            if (replacement == BurgerIngredient.Tofu)
            {
                yield return Until(() => root.GetComponentInChildren(landingFeedback) == null, 5);
                var topping = root.GetComponentsInChildren<SpriteRenderer>().Last();
                Assert.That(layer.bounds.min.y, Is.InRange(bun.bounds.min.y, bun.bounds.max.y));
                Assert.That(topping.bounds.min.y, Is.InRange(layer.bounds.min.y, layer.bounds.max.y));
                Stage3TugPlayTests.Capture("Stage4TofuBetweenBuns", 1024, 576);
            }
            finish.onClick.Invoke();
            Assert.AreEqual(1, Read(stock, "Count"));
            var stored = (BurgerRecipe)Call(inventory, "GetBurger", i);
            CollectionAssert.AreEqual(new[] { BurgerIngredient.BottomBun, replacement, BurgerIngredient.TopBun }, stored.Layers);
            Call(view, "SelectSlot", i);
            var details = Find("CookAndRun.Cooking.BurgerDetailsPanel");
            Assert.IsNotNull(details);
            StringAssert.Contains(BurgerRecipe.GetIngredientName(replacement) + " × 1", ((Text)Read(details, "description")).text);
            Call(details, "Close");
        }

        Assert.IsTrue((bool)Call(assembly, "SelectDraft", 0));
        BurgerDraftWorkspace.PlanSabotage(0, 2, 4);
        Place(assembly, BurgerIngredient.BottomBun);
        var nextAfterSauce = BurgerDraftWorkspace.NextOddIngredient;
        Place(assembly, BurgerIngredient.Ketchup);
        CollectionAssert.AreEqual(new[] { BurgerIngredient.BottomBun, nextAfterSauce }, BurgerDraftWorkspace.Read(0));
        Assert.AreEqual(1, BurgerDraftWorkspace.SabotageCount(0));
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        Assert.IsFalse((bool)Call(assembly, "SelectDraft", 1));
        Assert.IsFalse(BurgerDraftWorkspace.NeedsSabotagePlan(0));
        Assert.IsTrue((bool)Call(assembly, "SelectDraft", 0));
        Assert.AreEqual(1, BurgerDraftWorkspace.SabotageCount(0));
        Place(assembly, BurgerIngredient.Ketchup);
        Assert.AreEqual(BurgerIngredient.Ketchup, BurgerDraftWorkspace.Read(0).Last());
        var nextRegular = BurgerDraftWorkspace.NextOddIngredient;
        Place(assembly, BurgerIngredient.Lettuce);
        Assert.AreEqual(nextRegular, BurgerDraftWorkspace.Read(0).Last());
        Assert.AreEqual(2, BurgerDraftWorkspace.SabotageCount(0));
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        Place(assembly, BurgerIngredient.Lettuce);
        Place(assembly, BurgerIngredient.TopBun);
        Assert.AreEqual(2, BurgerDraftWorkspace.SabotageCount(0));
        finish.onClick.Invoke();
        var undone = (BurgerRecipe)Call(inventory, "GetBurger", normalInputs.Length);
        CollectionAssert.AreEqual(new[] { BurgerIngredient.BottomBun, BurgerIngredient.Ketchup, BurgerIngredient.Lettuce, BurgerIngredient.TopBun }, undone.Layers,
            "소스와 다른 재료에 발동한 방해가 한도를 공유하고 두 번 제거한 뒤에도 정상 완성할 수 있다.");
    }

    static readonly System.Collections.Generic.Dictionary<string, string> ParkClues = new()
    {
        { "stage4-floral-vest-grandma", "꽃무늬 조끼" },
        { "stage4-sky-beanie-man", "하늘색 비니" },
        { "stage4-pink-beanie-woman", "분홍색 비니" },
        { "stage4-guitar-singer", "기타를 가지고 있는 남자" },
        { "stage4-yellow-vest-grandpa", "노란색 조끼" },
    };

    static int RecipeGroup(DeliveryOrder order) => order.expected.burgers.Single().layers.Count == 8 ? 0 :
        order.expected.foods.Any(food => food.id == "fries") ? 1 : 2;

    [UnityTest] public IEnumerator Stage4MatchesEachOfTheFiveVisibleResidentsAndPenalizesWrongRecipients()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        float previousDelta = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = .05f;
            Application.runInBackground = true;
            GameplayLoadingBridge.SceneLoader = Direct;
            var ids = ParkClues.Keys.ToArray();
            var locations = new System.Collections.Generic.Dictionary<string, Rect>();
            foreach (bool correct in new[] { true, false })
            for (int first = 0; first < ids.Length; first += 2)
            {
                yield return Direct("Stage_Select");
                var flow = GameFlowController.Instance;
                Assert.IsTrue(flow.TrySelectStage(4));
                yield return Ready("Kitchen");
                var run = Stage1Run.Instance;
                yield return Until(() => run.Batch?.OrderIds.Length == 3 && flow.CanAcceptActions);
                var testIds = ids.Skip(first).Take(2).ToArray();
                var data = run.stageData;
                var batch = Enumerable.Range(0, 48).Select(seed =>
                {
                    var draw = new Stage1Batch(seed, "park-test-" + run.AttemptToken);
                    Assert.IsTrue(draw.InitializeStage4(data.orders, data.addresses, ids));
                    return draw;
                }).First(draw => testIds.All(id => draw.OrderIds.Select(draw.Delivery.ReadOrder).Any(order => order.customerId == id)));
                typeof(Stage1Run).GetProperty(nameof(Stage1Run.Batch)).SetValue(run, batch);
                var orders = batch.OrderIds.Select(batch.Delivery.ReadOrder).ToArray();
                var snapshot = OrderSnapshot(batch);
                foreach (var id in testIds)
                {
                    var order = orders.Single(value => value.customerId == id);
                    var bag = PackForOrder(new BurgerRecipe(BuildOrderRecipe(order.expected.burgers.Single())), order);
                    bag.id = id;
                    Assert.IsTrue(run.TryReceiveCookedBag(bag, run.AttemptToken));
                }

                Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
                yield return Ready(run.DeliveryScene);
                var delivery = Object.FindFirstObjectByType<Stage1DeliveryController>();
                Camera.main.aspect = 16f / 9;
                yield return Until(() => delivery.customers.All(customer => customer.enabled));
                var floor = GameObject.Find("Floor").GetComponent<BoxCollider2D>();
                var idleSprites = delivery.customers.Select(customer => customer.sprite).ToArray();
                for (int slot = 0; slot < ids.Length; slot++)
                {
                    var customer = delivery.customers[slot];
                    Assert.AreEqual(ids[slot], Read(customer.GetComponent(Runtime("CookAndRun.Delivery.Stage4ParkResident")), "RecipientId"));
                    Assert.That(customer.transform.position.y, Is.EqualTo(floor.bounds.max.y).Within(.01f));
                    var parkBounds = Camera.main.GetComponent<Stage1CameraFollow>().map.bounds;
                    Assert.That(customer.transform.position.x, Is.InRange(parkBounds.min.x, parkBounds.max.x));
                    var sprite = (Sprite)Read(customer.GetComponent(Runtime("CookAndRun.Delivery.Stage4ParkResident")), "IdleSprite");
                    Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode);
                    var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(
                        UnityEditor.AssetDatabase.GetAssetPath(sprite));
                    importer.GetSourceTextureWidthAndHeight(out int sourceWidth, out int sourceHeight);
                    Assert.AreEqual(new Vector2(sourceWidth, sourceHeight), new Vector2(sprite.texture.width, sprite.texture.height),
                        "새 원화도 가져오기 과정에서 축소하지 않고 원본 해상도로 표시한다.");
                    Assert.AreEqual(UnityEditor.TextureImporterCompression.Uncompressed, importer.textureCompression);
                    Assert.AreEqual(UnityEditor.TextureImporterCompression.Uncompressed,
                        importer.GetPlatformTextureSettings("Standalone").textureCompression);
                }
                yield return new WaitForSeconds(.65f);
                for (int slot = 0; slot < idleSprites.Length; slot++)
                    Assert.AreSame(idleSprites[slot].texture, delivery.customers[slot].sprite.texture,
                        "보행과 표정도 같은 팔레트의 주민 시트를 사용해야 합니다.");
                Assert.AreEqual(snapshot, OrderSnapshot(run.Batch));

                foreach (var id in testIds)
                {
                    var order = orders.Single(value => value.customerId == id);
                    int index = Array.IndexOf(orders, order);
                    run.hud.OpenOrders();
                    yield return null;
                    run.hud.ordersPanel.GetComponentsInChildren<Button>().Single(button => button.name == "Order" + index).onClick.Invoke();
                    yield return null;
                    Assert.AreEqual(index, run.SelectedOrder);
                    yield return VerifyParkOrderBoard(run.hud, order, automatic: false, capture: false);
                    run.hud.CloseOrders();

                    yield return CaptureParkRival(delivery, Find("CookAndRun.Delivery.RivalDeliveryPursuit"));
                    string actualId = correct ? id : orders.First(value => value.customerId != id).customerId;
                    int stop = Array.IndexOf(ids, actualId);
                    delivery.player.position = new Vector3(delivery.customers[stop].transform.position.x, delivery.player.position.y);
                    delivery.playerBody.linearVelocity = Vector2.zero;
                    yield return null;
                    var at = delivery.Player.position;
                    var cameraAt = Camera.main.transform.position;
                    int revision = batch.Delivery.Revision;
                    var actual = delivery.customers[stop].GetComponent(Runtime("CookAndRun.Delivery.Stage4ParkResident"));
                    var portrait = delivery.firstPerson;
                    yield return PressParkInteract(delivery);
                    yield return null;
                    Assert.IsTrue(portrait.IsOpen);
                    Assert.IsFalse(delivery.playerMovement.enabled);
                    Assert.AreSame(actual, Read(portrait, "parkResident"));
                    Assert.AreSame(((Sprite)Read(actual, "IdleSprite")).texture, portrait.npc.sprite.texture);
                    Assert.AreEqual(index, run.SelectedOrder);
                    Assert.AreSame(delivery.customers[stop].transform, delivery.InteractionTarget);
                    var backdrop = (RawImage)Read(portrait, "parkBackground");
                    Assert.AreSame(Camera.main.GetComponent<Stage1CameraFollow>().map.sprite.texture, backdrop.texture);
                    var uv = backdrop.uvRect;
                    Assert.That(uv.width * backdrop.texture.width / (uv.height * backdrop.texture.height),
                        Is.EqualTo(16f / 9).Within(.001f));
                    if (locations.TryGetValue(actualId, out var used)) Assert.AreEqual(used, uv);
                    else locations.Add(actualId, uv);

                    if (correct)
                    {
                        var ui = (RectTransform)delivery.view.transform;
                        var hand = (RectTransform)delivery.view.actionButtons[3].transform;
                        var close = (RectTransform)delivery.view.menuClose.transform;
                        Assert.IsFalse(DeliveryUiLayout.Bounds(hand, ui).Overlaps(DeliveryUiLayout.Bounds(close, ui)));
                        Stage3TugPlayTests.Capture("Stage4FirstPerson_" + actualId);
                        Camera.main.aspect = 4f / 3;
                        yield return null;
                        Stage3TugPlayTests.Capture("Stage4FirstPerson_" + actualId + "_4x3", 1024, 768);
                        Camera.main.aspect = 16f / 9;
                        yield return null;
                        delivery.view.menuClose.onClick.Invoke();
                        Assert.IsFalse(portrait.IsOpen);
                        Assert.IsTrue(delivery.playerMovement.enabled);
                        Assert.That(Vector3.Distance(at, delivery.Player.position), Is.LessThan(.05f));
                        Assert.That(Vector3.Distance(cameraAt, Camera.main.transform.position), Is.LessThan(.1f));
                        Assert.AreEqual(revision, batch.Delivery.Revision);
                        Assert.AreEqual(snapshot, OrderSnapshot(run.Batch));

                        var moveX = delivery.playerMovement.GetType().GetField("moveX", BindingFlags.Instance | BindingFlags.NonPublic);
                        moveX.SetValue(delivery.playerMovement, -1f);
                        Call(delivery.playerMovement, "FixedUpdate");
                        Assert.Less(delivery.playerBody.linearVelocity.x, -.1f);
                        moveX.SetValue(delivery.playerMovement, 0f);
                        delivery.playerBody.linearVelocity = Vector2.zero;
                        yield return PressParkInteract(delivery);
                        yield return null;
                    }
                    Assert.AreEqual(revision, batch.Delivery.Revision);
                    Assert.IsTrue(delivery.ActivateInteractionSlot(1));
                    delivery.SelectBag(id);
                    delivery.OpenConfirmation();
                    StringAssert.DoesNotContain("번지", delivery.view.confirmationDestination.text);
                    delivery.Confirm();
                    var result = delivery.LastResult;
                    Assert.IsNotNull(result, id);
                    Assert.AreEqual(actualId, result.ActualRecipientId);
                    Assert.IsTrue(result.FoodMatches);
                    Assert.AreEqual(correct, result.Success);
                    Assert.AreEqual(!correct, result.WrongRecipient);
                    Assert.IsNull(run.Batch.Delivery.ReadBag(id));
                    var settlement = flow.Session.SettledOrders.Single(value => value.Outcome.OrderId == order.orderId);
                    Assert.AreEqual(correct ? 0 : 100, settlement.AppliedPenaltyPercent);
                    if (!correct) StringAssert.Contains("오배달", string.Join(" ", result.DeliveryReasons));
                    yield return Until(() => delivery.ReactionFinished);
                    Assert.IsTrue(portrait.EnvelopeOwnedByNpc);
                    delivery.AcknowledgeResult();
                    Assert.IsFalse(portrait.IsOpen);
                    Assert.IsTrue(delivery.playerMovement.enabled);
                    Assert.That(Vector3.Distance(at, delivery.Player.position), Is.LessThan(.08f));
                    yield return null;
                }
                Assert.IsTrue(flow.ReturnToStageSelection());
                yield return Ready("Stage_Select");
            }
            Assert.AreEqual(5, locations.Values.Distinct().Count());
        }
        finally { Time.captureDeltaTime = previousDelta; }
        yield return new ExitPlayMode();
    }

    [UnityTest] public IEnumerator ResidentsWanderPauseAndReceiveAtTheirHand()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        float previousDelta = Time.captureDeltaTime;
        try {
            Application.runInBackground = true;
            Time.captureDeltaTime = .05f;
            GameplayLoadingBridge.SceneLoader = Direct;
            yield return Direct("Stage_Select");
            var flow = GameFlowController.Instance;
            Assert.IsTrue(flow.TrySelectStage(4));
            yield return Ready("Kitchen");
            var run = Stage1Run.Instance;
            yield return Until(() => run.Batch != null && flow.CanAcceptActions);
            var order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
            Assert.IsTrue(run.TryReceiveCookedBag(new Bag { id = "natural-handoff", contents = order.expected }, run.AttemptToken));
            Assert.IsTrue(flow.LoadGameplayScene(run.DeliveryScene));
            yield return Ready(run.DeliveryScene);
            var delivery = Object.FindFirstObjectByType<Stage1DeliveryController>();
            Camera.main.aspect = 16f / 9;
            yield return null;
            var resident = delivery.customers.Select(body => body.GetComponent(Runtime("CookAndRun.Delivery.Stage4ParkResident")))
                .First(component => !(bool)component.GetType().GetField("reserved", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(component));
            var original = resident.transform.position;
            resident.GetType().GetField("pauseRemaining", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(resident, 0f);
            for (int i = 0; i < 15; i++) yield return null;
            Assert.Greater(Mathf.Abs(resident.transform.position.x - original.x), .05f);
            Assert.AreEqual((float)delivery.playerMovement.GetType().GetField("walkSpeed").GetValue(delivery.playerMovement) * .5f,
                (float)Read(resident, "walkSpeed"), .001f, "주인공 걷기 속도보다 조금 느려야 합니다.");
            Assert.Greater(Mathf.Abs((float)Read(resident, "destinationX") - original.x), 1.25f,
                "출발 위치 주변에 제한하지 않고 맵 전역을 걸어야 합니다.");
            Assert.AreEqual(original.y, resident.transform.position.y, .001f);
            foreach (var body in delivery.customers)
                Assert.Less(body.sortingOrder, delivery.Player.GetComponent<SpriteRenderer>().sortingOrder);
            Stage3TugPlayTests.Capture("Stage4NaturalWalking");
            yield return CaptureParkRival(delivery, Find("CookAndRun.Delivery.RivalDeliveryPursuit"));

            var residents = delivery.customers.Select(body => body.GetComponent(Runtime("CookAndRun.Delivery.Stage4ParkResident"))).ToArray();
            var originalPositions = residents.Select(component => component.transform.position).ToArray();
            foreach (var component in residents)
            {
                Call(component, "ReserveHandoff", true);
                Call(Read(component, "passingContacts"), "Clear");
                component.GetType().GetField("encounterRemaining", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(component, 0f);
            }
            float meetingX = Camera.main.GetComponent<Stage1CameraFollow>().map.bounds.center.x;
            for (int i = 0; i < 2; i++) {
                Call(residents[i], "ReserveHandoff", false);
                residents[i].transform.position = new Vector3(meetingX + (i == 0 ? -.1f : .1f), originalPositions[i].y);
                residents[i].GetType().GetField("pauseRemaining", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(residents[i], 99f);
            }
            Call(residents[0], "DetectEncounter");
            Assert.AreEqual(2f, (float)Read(residents[0], "encounterRemaining"), .001f);
            Assert.AreEqual(2f, (float)Read(residents[1], "encounterRemaining"), .001f);
            var meetingPositions = residents.Take(2).Select(component => component.transform.position).ToArray();
            yield return WaitActive(1.5f);
            for (int i = 0; i < 2; i++) Assert.AreEqual(meetingPositions[i], residents[i].transform.position);
            yield return Until(() => (bool)Read(residents[0], "walking") && (bool)Read(residents[1], "walking"), 3);
            yield return WaitActive(.5f);
            var encounterState = string.Join("; ", residents.Select(component =>
                Read(component, "RecipientId") + " x=" + component.transform.position.x + " wait=" + Read(component, "encounterRemaining") +
                " reserved=" + Read(component, "reserved") + " direction=" + Read(component, "departureDirection") + " target=" + Read(component, "destinationX")));
            Assert.Less(residents[0].transform.position.x, meetingPositions[0].x - .1f, encounterState);
            Assert.Greater(residents[1].transform.position.x, meetingPositions[1].x + .1f, encounterState);
            Assert.AreEqual(0f, (float)Read(residents[0], "encounterRemaining"));
            Assert.AreEqual(0f, (float)Read(residents[1], "encounterRemaining"));
            Stage3TugPlayTests.Capture("Stage4ResidentsSeparateAfterWaiting");
            for (int i = 0; i < residents.Length; i++) {
                residents[i].transform.position = originalPositions[i];
                Call(residents[i], "StopWalking");
                Call(residents[i], "ReserveHandoff", false);
            }

            var portrait = delivery.firstPerson;
            foreach (var body in delivery.customers) {
                var component = body.GetComponent(Runtime("CookAndRun.Delivery.Stage4ParkResident"));
                Call(portrait, "SelectParkResident", component);
                portrait.Open(true);
                var at = body.transform.position;
                var scale = portrait.npc.rectTransform.localScale;
                yield return WaitActive(.35f);
                Assert.AreEqual(at, body.transform.position);
                Assert.Less(portrait.npc.rectTransform.localScale.x, 0);
                Assert.AreNotEqual(scale.y, portrait.npc.rectTransform.localScale.y);
                portrait.GetType().GetField("parkBreath", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(portrait, 1.3f);
                Call(portrait, "TickPark");
                var resting = (Sprite)Call(component, "Pose", 0);
                Assert.AreSame(resting, portrait.npc.sprite, "대기 중 입을 반복해서 벌리지 않아야 합니다.");
                portrait.Close();
            }
            int target = Array.FindIndex(delivery.customers, body =>
                (string)Read(body.GetComponent(Runtime("CookAndRun.Delivery.Stage4ParkResident")), "RecipientId") == order.customerId);
            delivery.player.position = new Vector3(delivery.customers[target].transform.position.x, delivery.player.position.y);
            delivery.playerBody.linearVelocity = Vector2.zero;
            yield return null;
            yield return PressParkInteract(delivery);
            yield return null;
            Assert.IsTrue(portrait.IsOpen);
            Stage3TugPlayTests.Capture("Stage4NaturalFacing");
            Assert.IsTrue(delivery.ActivateInteractionSlot(1));
            delivery.SelectBag("natural-handoff");
            delivery.OpenConfirmation();
            var fixedFoot = portrait.npc.rectTransform.anchoredPosition;
            delivery.Confirm();
            Assert.AreEqual(fixedFoot, portrait.npc.rectTransform.anchoredPosition);
            yield return Until(() => portrait.EnvelopeOwnedByNpc);
            Assert.AreEqual(fixedFoot, portrait.npc.rectTransform.anchoredPosition, "수령 포즈로 바뀌어도 발 위치를 옮기지 않아야 합니다.");
            Assert.AreEqual(portrait.npcGrip, portrait.envelope.transform.parent);
            yield return WaitActive(.2f);
            Assert.IsFalse(portrait.envelope.gameObject.activeSelf, "두 손과 봉투가 함께 그려진 수령 원화로 이어져야 합니다.");
            Assert.IsTrue(portrait.npc.sprite == (Sprite)Call(delivery.customers[target].GetComponent(Runtime("CookAndRun.Delivery.Stage4ParkResident")), "Pose", 16) ||
                portrait.npc.sprite == (Sprite)Call(delivery.customers[target].GetComponent(Runtime("CookAndRun.Delivery.Stage4ParkResident")), "Pose", 17));
            var bagBounds = DeliveryUiLayout.Bounds(portrait.envelope.rectTransform, portrait.composition);
            var bodyBounds = DeliveryUiLayout.Bounds(portrait.npc.rectTransform, portrait.composition);
            Assert.Less(bagBounds.yMax, bodyBounds.yMin + bodyBounds.height * .62f, "봉투가 얼굴을 가리지 않아야 합니다.");
            Assert.Less(portrait.TransferContinuityError, .1f);
            Stage3TugPlayTests.Capture("Stage4NaturalReceiving");
            yield return Until(() => portrait.Phase == DeliveryPresentationPhase.Reacting);
            Stage3TugPlayTests.Capture("Stage4NaturalHeldBag");
            yield return Until(() => delivery.ReactionFinished);
            Stage3TugPlayTests.Capture("Stage4NaturalHolding");
            delivery.AcknowledgeResult();
            Assert.IsFalse(portrait.IsOpen);
        }
        finally { Time.captureDeltaTime = previousDelta; }
        yield return new ExitPlayMode();
    }

    static IEnumerator WaitActive(float seconds)
    {
        float until = Time.time + seconds;
        yield return Until(() => Time.time >= until);
    }

    [Test] public void Stage4DrawsThreeRegularOrdersAndKeepsTheEightLayerRecipe()
    {
        var data = UnityEditor.AssetDatabase.LoadAssetAtPath<DeliveryStageData>("Assets/Resources/Stage4Sabotage/Stage4Orders.asset");
        Assert.IsFalse(data.orders.Any(order => order.awkwardKorean));
        var replacement = data.orders.Single(order => order.destinationId == "16");
        var basic = data.orders.Single(order => order.orderId == "stage4-classic");
        var doublePatty = basic.expected.burgers.Single().layers.ToList();
        int firstPatty = doublePatty.IndexOf("patty");
        Assert.AreEqual("patty", doublePatty[firstPatty + 1]);
        doublePatty.RemoveAt(firstPatty);
        CollectionAssert.AreEqual(replacement.expected.burgers.Single().layers, doublePatty);
        Assert.IsTrue(replacement.strictBurgerRecipe);
        Assert.IsTrue(replacement.ignoreBurgerLayerOrder);
        Assert.AreEqual(DeliveryAction.Hand, replacement.required);
        Assert.AreEqual(DeliveryAction.None, replacement.forbidden);
        Assert.AreEqual(DeliveryPayment.Prepaid, replacement.payment);

        var draws = new System.Collections.Generic.List<DeliveryOrder>();
        var arrangements = new System.Collections.Generic.HashSet<string>();
        var drinks = new System.Collections.Generic.HashSet<string>();
        for (int seed = 0; seed < 48; seed++)
        {
            var batch = new Stage1Batch(seed, "stage4-draw");
            Assert.IsTrue(batch.InitializeStage4(data.orders, data.addresses, ParkClues.Keys.ToArray()));
            var orders = batch.OrderIds.Select(batch.Delivery.ReadOrder).ToArray();
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, orders.Select(RecipeGroup));
            int patties = orders.SelectMany(order => order.expected.burgers).SelectMany(burger => burger.ingredients)
                .Where(item => item.id == "patty").Sum(item => item.count);
            Assert.That(patties, Is.GreaterThanOrEqualTo(3), "Seed " + seed);
            Assert.AreEqual(3, orders.Select(order => order.customerId).Distinct().Count());
            Assert.IsTrue(orders.All(order => ParkClues.ContainsKey(order.customerId)));
            Assert.IsFalse(orders.Any(order => order.awkwardKorean));
            var burgerAndCola = orders.Single(order => RecipeGroup(order) == 2);
            CollectionAssert.AreEquivalent(new[] { "burger", ColaIn(burgerAndCola).id },
                burgerAndCola.expected.foods.Select(food => food.id));
            Assert.IsTrue(burgerAndCola.expected.foods.All(food => food.count == 1));
            Assert.AreEqual($"기본 햄버거 1개와 {ColaIn(burgerAndCola).label} 1개를 배달해 주세요.",
                burgerAndCola.requestText);
            var eightLayer = orders.Single(order => RecipeGroup(order) == 0).expected.burgers.Single();
            Assert.AreEqual(8, eightLayer.layers.Count);
            Assert.AreEqual(8, eightLayer.ingredients.Sum(item => item.count));
            Assert.That(eightLayer.ingredients.Count, Is.InRange(1, 3));
            Assert.IsFalse(eightLayer.ingredients.Any(item => item.id == "patty"));
            var colas = orders.Select(ColaIn).ToArray();
            Assert.IsTrue(colas.All(cola => cola.count == 1));
            Assert.AreEqual(3, colas.Select(cola => cola.id).Distinct().Count());
            foreach (var order in orders)
            {
                var cola = ColaIn(order);
                drinks.Add(cola.id);
                if (RecipeGroup(order) != 0) StringAssert.Contains(cola.label, order.requestText);
            }
            string snapshot = OrderSnapshot(batch);
            Assert.IsFalse(batch.InitializeStage4(data.orders, data.addresses, ParkClues.Keys.ToArray()));
            Assert.AreEqual(snapshot, OrderSnapshot(batch));
            draws.AddRange(orders);
            arrangements.Add(string.Join(",", orders.Select(order => order.destinationId)));
        }
        Assert.Greater(arrangements.Count, 1);
        CollectionAssert.AreEquivalent(new[] { "cola", "cola-bottle", "zero-cola", "zero-cola-bottle" }, drinks);
        foreach (var group in draws.GroupBy(RecipeGroup))
        {
            Assert.AreEqual(group.Key == 2 ? 1 : 3,
                group.Select(order => DeliveryJudge.LayerDescription(order.expected.burgers.Single())).Distinct().Count());
            CollectionAssert.AreEquivalent(ParkClues.Keys, group.Select(order => order.customerId).Distinct());
        }
    }

    [Test] public void Stage4CountsPattiesInEachOrderedBurgerAndSkipsCombinationsBelowThree()
    {
        var data = UnityEditor.AssetDatabase.LoadAssetAtPath<DeliveryStageData>("Assets/Resources/Stage4Sabotage/Stage4Orders.asset");
        var pattyFree = data.orders.First(order => order.destinationId == "10");
        var oneBurger = data.orders.Single(order => order.orderId == "stage4-burger-and-cola");
        var copies = new DeliverySession();
        Assert.IsTrue(copies.AddOrder(oneBurger));
        var oneBurgerWithFries = copies.ReadOrder(oneBurger.orderId);
        oneBurgerWithFries.orderId = "single-test-burger";
        oneBurgerWithFries.destinationId = "12";
        oneBurgerWithFries.expected.foods.Add(new Amount("fries", "Fries"));
        var twoBurgers = copies.ReadOrder(oneBurger.orderId);
        twoBurgers.orderId = "double-test-burgers";
        twoBurgers.destinationId = "12";
        twoBurgers.expected.foods.Single(food => food.id == "burger").count = 2;
        twoBurgers.expected.burgers.Add(oneBurgerWithFries.expected.burgers.Single());

        var residents = ParkClues.Keys.ToArray();
        var unavailable = new Stage1Batch(0, "below-minimum");
        Assert.IsFalse(unavailable.InitializeStage4(new[] { pattyFree, oneBurgerWithFries, oneBurger }, data.addresses, residents));
        Assert.IsEmpty(unavailable.OrderIds);
        for (int seed = 0; seed < 16; seed++)
        {
            var batch = new Stage1Batch(seed, "multiple-burgers");
            Assert.IsTrue(batch.InitializeStage4(new[] { pattyFree, oneBurgerWithFries, twoBurgers, oneBurger }, data.addresses, residents));
            var orders = batch.OrderIds.Select(batch.Delivery.ReadOrder).ToArray();
            var selected = orders.Single(order => order.expected.burgers.Count == 2);
            Assert.AreEqual(2, selected.expected.foods.Single(food => food.id == "burger").count);
            Assert.AreEqual(3, orders.SelectMany(order => order.expected.burgers).SelectMany(burger => burger.ingredients)
                .Where(item => item.id == "patty").Sum(item => item.count));
        }
    }

    [UnityTest] public IEnumerator Stage4OrdersUseTheKoreanSchoolCardLayout()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return CompareSchoolAndParkOrderBoards();
        yield return new ExitPlayMode();
    }

    static IEnumerator CompareSchoolAndParkOrderBoards()
    {
        GameplayLoadingBridge.SceneLoader = Direct;
        yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Scenes/Stage2_Delivery.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return Until(() => Stage1Run.Instance?.Batch?.OrderIds.Length == 3 && Object.FindFirstObjectByType<SchoolDeliveryController>()?.BriefingOpen == true);
        var school = Object.FindFirstObjectByType<SchoolDeliveryController>();
        school.ConfirmBriefing();
        school.enabled = false;
        var run = Stage1Run.Instance;
        var flow = GameFlowController.Instance;
        Assert.IsTrue(run.Travel("Kitchen"));
        yield return Until(() => SceneManager.GetActiveScene().name == "Kitchen" &&
            (run.SchoolCookingBriefingSeen || Object.FindFirstObjectByType<SchoolCookingBriefing>()?.IsVisible == true));
        if (!run.SchoolCookingBriefingSeen) Object.FindFirstObjectByType<SchoolCookingBriefing>().Confirm();
        yield return Until(() => flow.CanAcceptActions);
        int index = Array.FindIndex(run.Batch.OrderIds, id => !run.Batch.Delivery.ReadOrder(id).awkwardKorean);
        Assert.GreaterOrEqual(index, 0);
        run.ViewedOrderIndex = index;
        run.hud.OpenOrders();
        yield return null;
        yield return null;
        var schoolPanel = (RectTransform)run.hud.ordersPanel.transform;
        OrderBoardAssertions.Picture(schoolPanel, run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[index]), cooking: true);
        var schoolSize = schoolPanel.rect.size;
        var schoolDetails = schoolPanel.Find("OrderViewport/Details");
        var schoolLabel = schoolDetails.Find("Food_0/NameQuantity").GetComponent<Text>();
        var font = schoolLabel.font;
        int fontSize = schoolLabel.fontSize;
        float cardHeight = ((RectTransform)schoolLabel.transform.parent).rect.height;
        string ingredientHeading = schoolDetails.Find("CookingHeading").GetComponent<Text>().text;
        Stage3TugPlayTests.Capture("Stage2KoreanKitchenOrder", 1280, 720);
        run.hud.CloseOrders();

        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Ready("Stage_Select");
        Assert.IsTrue(flow.TrySelectStage(4));
        yield return Ready("Kitchen");
        run = Stage1Run.Instance;
        yield return Until(() => run.Batch?.OrderIds.Length == 3 && flow.CanAcceptActions);
        string originalOrders = OrderSnapshot(run.Batch);
        run.hud.OpenOrders();
        yield return null;
        yield return null;
        var parkPanel = (RectTransform)run.hud.ordersPanel.transform;
        var parkDetails = parkPanel.Find("OrderViewport/Details");
        Assert.AreEqual(schoolSize, parkPanel.rect.size);
        for (int i = 0; i < run.Batch.OrderIds.Length; i++)
        {
            parkPanel.Find("Orders/Order" + i).GetComponent<Button>().onClick.Invoke();
            yield return null;
            var order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);
            Assert.IsFalse(string.IsNullOrWhiteSpace(order.requestText));
            Assert.IsNull(parkDetails.Find("SpecialRequest"));
            Assert.IsNull(parkDetails.Find("LayerOrder_0"));
            Assert.AreEqual(ingredientHeading, parkDetails.Find("CookingHeading").GetComponent<Text>().text);
            OrderBoardAssertions.Picture(parkPanel, order, cooking: true);
            var parkLabel = parkDetails.Find("Food_0/NameQuantity").GetComponent<Text>();
            Assert.AreSame(font, parkLabel.font);
            Assert.AreEqual(fontSize, parkLabel.fontSize);
            Assert.AreEqual(cardHeight, ((RectTransform)parkLabel.transform.parent).rect.height);
            Stage3TugPlayTests.Capture("Stage4KitchenOrder" + i, 1280, 720);
        }
        Assert.AreEqual(originalOrders, OrderSnapshot(run.Batch));
        run.hud.CloseOrders();

        Assert.IsTrue(flow.LoadGameplayScene("Stage4_Delivery"));
        yield return Ready("Stage4_Delivery");
        run.hud.OpenOrders();
        yield return null;
        yield return null;
        var deliveryOrder = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[run.ViewedOrderIndex]);
        yield return VerifyParkOrderBoard(run.hud, deliveryOrder, automatic: false, capture: false);
    }

    [UnityTest] public IEnumerator Stage4AssemblyShowsThreeOrdersAndDeliversTheirActualRecipes()
    {
        if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return Stage4OrdersJourney();
        yield return new ExitPlayMode();
    }

    static IEnumerator Stage4OrdersJourney()
    {
        Application.runInBackground = true;
        GameplayLoadingBridge.SceneLoader = Direct;
        yield return Direct("Stage_Select");
        var flow = GameFlowController.Instance;
        Assert.IsTrue(flow.TrySelectStage(4));
        yield return Ready("Kitchen");
        var run = Stage1Run.Instance;
        yield return Until(() => run.Batch?.OrderIds.Length == 3 && flow.CanAcceptActions);
        var orders = run.Batch.OrderIds.Select(run.Batch.Delivery.ReadOrder).ToArray();
        CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, orders.Select(RecipeGroup));
        Assert.IsFalse(orders.Any(order => order.awkwardKorean));
        string originalOrders = OrderSnapshot(run.Batch);

        foreach (var order in orders)
        {
            Assert.IsTrue(order.strictBurgerRecipe);
            Assert.IsTrue(order.ignoreBurgerLayerOrder);
            Assert.IsNotEmpty(order.expected.burgers.Single().layers);
            Assert.IsFalse(BuildOrderRecipe(order.expected.burgers.Single()).Any(BurgerRecipe.IsSabotage));
            foreach (var name in new[] { "된장", "장난감", "김치" })
                StringAssert.DoesNotContain(name, order.requestText);
        }

        Assert.IsTrue((bool)Runtime("CookAndRun.Cooking.BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null, null));
        yield return null;
        var assembly = Find("CookAndRun.Cooking.BurgerAssemblyController");
        var root = (RectTransform)run.hud.transform;
        var orderRect = (RectTransform)run.hud.ordersPanel.transform;
        var finish = (Button)Read(assembly, "TutorialFinishButton");
        var back = (Button)Read(assembly, "TutorialBackButton");
        run.hud.OpenOrders();
        yield return null;
        yield return null;
        Assert.AreEqual("중앙 타이머", run.hud.TimerRect.name);
        Assert.GreaterOrEqual(orderRect.rect.height, 164);
        Assert.Less(orderRect.anchoredPosition.y, -12);
        Assert.That(Camera.main.orthographicSize, Is.GreaterThanOrEqualTo(5.1f));
        var orderBounds = DeliveryUiLayout.Bounds(orderRect, root);
        Assert.IsFalse(DeliveryUiLayout.Bounds(run.hud.TimerRect, root).Overlaps(orderBounds));
        foreach (var control in new[] { (RectTransform)finish.transform, (RectTransform)back.transform })
        {
            var bounds = DeliveryUiLayout.Bounds(control, root);
            Assert.IsFalse(bounds.Overlaps(orderBounds));
            Assert.IsTrue(root.rect.Contains(bounds.min) && root.rect.Contains(bounds.max));
            Assert.Greater(bounds.width, 0);
        }
        foreach (var button in new[] { finish, back })
        {
            var rect = (RectTransform)button.transform;
            Assert.IsFalse(button.targetGraphic.canvasRenderer.cull, button.name);
            var cursor = new PointerEventData(EventSystem.current)
                { position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(cursor, hits);
            Assert.IsTrue(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(rect), button.name);
        }

        var polygons = (Vector2[][])assembly.GetType().GetField("ContainerOutlines", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        var containsPoint = assembly.GetType().GetMethod("ContainsPoint", BindingFlags.NonPublic | BindingFlags.Static);
        var highlights = (System.Collections.Generic.List<LineRenderer>)Read(assembly, "highlights");
        var paths = (Vector3[][])Read(assembly, "highlightPaths");
        for (int i = 0; i < polygons.Length; i++)
        {
            Vector2 center = polygons[i].Aggregate(Vector2.zero, (sum, p) => sum + p) / polygons[i].Length;
            var world = (Vector3)Call(assembly, "MapPoint", center);
            var pointer = (Vector2)Camera.main.WorldToScreenPoint(world);
            var parameters = new object[] { pointer, Vector2.zero };
            Assert.IsTrue((bool)Call(assembly, "TryGetPointerPixel", parameters));
            var mapped = (Vector2)parameters[1];
            Assert.That(Vector2.Distance(mapped, center), Is.LessThan(.2f));
            Assert.That(polygons.Count(poly => (bool)containsPoint.Invoke(null, new object[] { poly, mapped })), Is.EqualTo(1));
            Assert.IsFalse((bool)Call(assembly, "IsPointerOverUI", pointer), $"재료 통 {i} 클릭 위치");
            Call(assembly, "SelectIngredient", i - (int)Read(assembly,"SelectedIngredientIndex"));
            var actual = new Vector3[highlights[0].positionCount];
            highlights[0].GetPositions(actual);
            CollectionAssert.AreEqual(paths[i], actual);
        }

        for (int i = 0; i < orders.Length; i++)
        {
            var tab = run.hud.ordersPanel.GetComponentsInChildren<Button>().Single(b => b.name == "Order" + i);
            tab.onClick.Invoke();
            yield return null;
            var details = orderRect.Find("OrderViewport/Details");
            Assert.IsNull(details.Find("SpecialRequest"));
            Assert.IsFalse(details.Cast<Transform>().Any(item => item.name.StartsWith("LayerOrder_")));
            OrderBoardAssertions.Picture(orderRect, orders[i], cooking: true);
            Stage3TugPlayTests.Capture("Stage4AssemblyOrder" + i, 1280, 720);
        }

        run.hud.CloseOrders();
        run.hud.OpenOrders();
        yield return null;
        Assert.AreEqual(originalOrders, OrderSnapshot(run.Batch));
        run.hud.CloseOrders();
        orders = orders.OrderBy(RecipeGroup).ToArray(); // 패티가 없는 주문을 빈 트레이에서 먼저 조립한다.
        var inventory = Find("CookAndRun.Cooking.KitchenPattyInventory");
        var stock = Runtime("CookAndRun.Cooking.PattyTrayStock").GetProperty("Instance").GetValue(null);
        Assert.AreEqual(0, Read(stock, "Count"));
        for (int i = 0; i < orders.Length; i++)
        {
            if (i == 1)
            {
                var cooked = new KitchenInventoryState(8);
                int requiredPatties = orders.SelectMany(order => order.expected.burgers).SelectMany(burger => burger.ingredients)
                    .Where(item => item.id == "patty").Sum(item => item.count);
                for (int patty = 0; patty < requiredPatties; patty++)
                    Assert.IsTrue(cooked.TryAdd(FoodItem.CookedPatty));
                Assert.AreEqual(requiredPatties, Call(stock, "Deposit", cooked));
                Call(stock, "NotifyChanged");
            }
            Assert.IsTrue((bool)Call(assembly, "SelectDraft", 0));
            var recipe = BuildOrderRecipe(orders[i].expected.burgers.Single()).ToArray();
            int replacementIndex = i == 0 ? 0 : 1;
            BurgerDraftWorkspace.PlanSabotage(0, replacementIndex + 1, replacementIndex + 3);
            int recovered = 0;
            foreach (var item in recipe)
            {
                Place(assembly, item);
                while (BurgerRecipe.IsSabotage(BurgerDraftWorkspace.Read(0).Last()))
                {
                    recovered++;
                    Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
                    Assert.AreEqual(recovered, BurgerDraftWorkspace.SabotageCount(0));
                    Place(assembly, item);
                }
            }
            Assert.AreEqual(2, recovered);
            finish.onClick.Invoke();
            var burger = (BurgerRecipe)Call(inventory, "GetBurger", i);
            Assert.IsNotNull(burger);
            CollectionAssert.AreEqual(recipe, burger.Layers);
            if (i == 0)
            {
                Assert.AreEqual(8, burger.Layers.Count);
                Assert.AreEqual(0, burger.PattyCount);
                Assert.AreEqual(0, Read(stock, "Count"));
            }
            var packed = PackForOrder(burger, orders[i]);
            Assert.IsEmpty(DeliveryJudge.CompareFood(orders[i], packed.contents));
            var incorrectCola = ColaIn(orders[i]).id == "cola" ? FoodItem.ZeroColaCan : FoodItem.ColaCan;
            Assert.IsNotEmpty(DeliveryJudge.CompareFood(orders[i], PackForOrder(burger, orders[i], incorrectCola).contents));
            Assert.IsNotEmpty(DeliveryJudge.CompareFood(orders[i], PackForOrder(burger, orders[i], colaCount: 2).contents));

            var reordered = recipe.Reverse().ToArray();
            CollectionAssert.AreNotEqual(recipe, reordered);
            var reorderedBag = PackForOrder(new BurgerRecipe(reordered), orders[i]);
            Assert.IsEmpty(DeliveryJudge.CompareFood(orders[i], reorderedBag.contents));
            orders[i].ignoreBurgerLayerOrder = false;
            AssertRejectedRecipe(orders[i], reordered, "쌓는 순서");
            orders[i].ignoreBurgerLayerOrder = true;
            AssertRejectedRecipe(orders[i], recipe.Where((_, index) => index != 1), "부족");
            AssertRejectedRecipe(orders[i], recipe.Prepend(BurgerIngredient.Tomato), "추가");
            foreach (var odd in new[] { BurgerIngredient.ToyCar, BurgerIngredient.Kimchi, BurgerIngredient.Tofu, BurgerIngredient.Seaweed, BurgerIngredient.Doenjang })
                AssertRejectedRecipe(orders[i], recipe.Prepend(odd), BurgerRecipe.GetIngredientName(odd));

            var wrongPlan = DeliveryAction.Door;
            Assert.IsNotEmpty(DeliveryJudge.Compare(orders[i], packed.contents, wrongPlan));
            var session = run.Batch.Delivery;
            Assert.IsTrue(session.AddBag(reorderedBag));
            Assert.IsTrue(session.TryDeliver(orders[i].orderId, reorderedBag.id, orders[i].required, session.Revision, true, out var result, out var reason), reason);
            Assert.IsTrue(result.Success, string.Join("\n", result.Reasons));
        }
        Assert.IsTrue(run.Batch.AllCompleted);

        bool drewNewOrders = false;
        for (int retry = 0; retry < 3 && !drewNewOrders; retry++)
        {
            Assert.IsTrue(flow.ReturnToStageSelection());
            yield return Ready("Stage_Select");
            Assert.IsTrue(flow.TrySelectStage(4));
            yield return Ready("Kitchen");
            var next = Stage1Run.Instance;
            yield return Until(() => next.Batch?.OrderIds.Length == 3 && flow.CanAcceptActions);
            Assert.AreNotSame(run.Batch, next.Batch);
            drewNewOrders = OrderSnapshot(next.Batch) != originalOrders;
        }
        Assert.IsTrue(drewNewOrders, "새 플레이에서는 다시 추첨한다.");
    }

    static string OrderSnapshot(Stage1Batch batch) => string.Join("|", batch.OrderIds.Select(batch.Delivery.ReadOrder)
        .Select(order => order.customerId + "/" + order.destinationId + "/" + order.requestText + "/" + DeliveryJudge.LayerDescription(order.expected.burgers.Single()) +
            "/" + string.Join(",", order.expected.foods.Select(food => $"{food.id}={food.count}"))));

    static Amount ColaIn(DeliveryOrder order) => order.expected.foods.Single(food =>
        food.id is "cola" or "cola-bottle" or "zero-cola" or "zero-cola-bottle");

    static FoodItem ColaItem(string id) => id switch
    {
        "cola" => FoodItem.ColaCan,
        "cola-bottle" => FoodItem.ColaBottle,
        "zero-cola" => FoodItem.ZeroColaCan,
        "zero-cola-bottle" => FoodItem.ZeroColaBottle,
        _ => throw new ArgumentException("Unexpected cola variant"),
    };

    static Bag PackForOrder(BurgerRecipe burger, DeliveryOrder order, FoodItem? colaOverride = null, int colaCount = 1)
    {
        var cola = colaOverride ?? ColaItem(ColaIn(order).id);
        var inventory = new KitchenInventoryState(8);
        Assert.IsTrue(inventory.TryAddBurger(burger, _ => true));
        for (int i = 0; i < colaCount; i++) Assert.IsTrue(inventory.TryAdd(cola));
        int fries = order.expected.foods.Where(food => food.id == "fries").Sum(food => food.count);
        for (int i = 0; i < fries; i++) Assert.IsTrue(inventory.TryAdd(FoodItem.FrenchFries));
        int itemCount = 1 + colaCount + fries;
        var packing = new PackingState();
        Assert.AreEqual(itemCount, packing.Deposit(inventory));
        Assert.IsTrue(packing.TryPack(Enumerable.Range(0, itemCount), out var packed));
        return PackedBagAdapter.Convert(packed);
    }

    static System.Collections.Generic.IEnumerable<BurgerIngredient> BuildOrderRecipe(Burger burger) =>
        burger.layers.Select(id => id == "bottom-bun" ? BurgerIngredient.BottomBun :
            id == "top-bun" ? BurgerIngredient.TopBun : Enum.Parse<BurgerIngredient>(id, true));

    static void AssertRejectedRecipe(DeliveryOrder order, System.Collections.Generic.IEnumerable<BurgerIngredient> layers, string expectedReason)
    {
        var session = new DeliverySession();
        var bag = PackForOrder(new BurgerRecipe(layers), order);
        Assert.IsTrue(session.AddOrder(order));
        Assert.IsTrue(session.AddBag(bag));
        Assert.IsTrue(session.TryDeliver(order.orderId, bag.id, order.required, session.Revision, true, out var result, out var rejection), rejection);
        Assert.IsFalse(result.FoodMatches);
        Assert.IsFalse(result.Success);
        Assert.IsTrue(result.FoodReasons.Any(reason => reason.Contains(expectedReason)), string.Join("\n", result.FoodReasons));
    }

    static void Place(Component assembly, BurgerIngredient item)
    {
        Select(assembly, item);
        Assert.IsTrue((bool)Call(assembly, "TryPlaceSelectedIngredient"), item.ToString());
    }

    static void Select(Component assembly, BurgerIngredient item)
    {
        int wanted = item == BurgerIngredient.BottomBun ? 9 : (int)item;
        int current = (int)Read(assembly, "SelectedIngredientIndex");
        if (current != wanted) Call(assembly, "SelectIngredient", wanted - current);
    }
    static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
    static Component Find(string name) => (Component)Object.FindFirstObjectByType(Runtime(name));
    static object Read(object obj, string name)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var field = obj.GetType().GetField(name, flags);
        return field != null ? field.GetValue(obj) : obj.GetType().GetProperty(name, flags).GetValue(obj);
    }
    static object Call(object obj, string name, params object[] args) =>
        obj.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(obj, args);
    static IEnumerator Until(Func<bool> condition, float seconds = 35, [System.Runtime.CompilerServices.CallerLineNumber] int callerLine = 0)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) {
            if(GameplayLoadingBridge.CurrentChapterNumber==4) {
                var opening=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(c=>c.GetType().Name=="Stage3Opening");
                opening?.GetType().GetMethod("Skip").Invoke(opening,null);
            }
            yield return null;
        }
        Assert.IsTrue(condition(), "공원 대기 시간 초과: 호출 줄 " + callerLine + ", scene=" + SceneManager.GetActiveScene().name + ", ending=" + GameFlowController.Instance?.IsEndingPending);
    }
    static IEnumerator Direct(string name)
    {
        var op = SceneManager.LoadSceneAsync(name);
        while (!op.isDone) yield return null;
    }
    static IEnumerator Ready(string name) => Until(() => SceneManager.GetActiveScene().name == name &&
        !GameplayLoadingBridge.IsLoading && !GameplayLoadingBridge.IsTransitionActive && !GameplayLoadingBridge.IsSceneSwitching);
}
