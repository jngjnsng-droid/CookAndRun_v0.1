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
    [SetUp] public void Save() => TutorialTestActions.BeginSavedProfile(Scope, 15);
    [TearDown] public void Restore() => TutorialTestActions.EndSavedProfile(Scope);
    [UnityTearDown] public IEnumerator StopPlay() { if (Application.isPlaying) yield return new ExitPlayMode(); }

    [UnityTest] public IEnumerator DraftsRecoverFromSabotageAndDeliverWhileRivalCanBeCaught()
    {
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
        Assert.AreEqual("Stage3_Delivery", run.DeliveryScene);
        int orderIndex = Array.FindIndex(run.Batch.OrderIds, id => run.Batch.Delivery.ReadOrder(id).destinationId == "12");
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
        for (int slot = 1; slot < 3; slot++)
        {
            Assert.IsTrue((bool)Call(assembly, "SelectDraft", slot));
            BurgerDraftWorkspace.PlanSabotage(slot, slot == 2 ? 2 : 4, slot == 1 ? 5 : 0);
            Place(assembly, BurgerIngredient.BottomBun);
        }
        Assert.IsTrue((bool)Call(assembly, "SelectDraft", 0));
        Assert.AreEqual(1, BurgerDraftWorkspace.SabotageCount(0));
        CollectionAssert.AreEqual(recipe, BurgerDraftWorkspace.Read(0));
        Assert.AreEqual(recipe.Length, Read(assembly, "LayerCount"));
        Assert.IsTrue((bool)Read(assembly, "CanCompleteBurger"));
        ((Button)Read(assembly, "TutorialFinishButton")).onClick.Invoke();
        Assert.AreEqual(0, BurgerDraftWorkspace.Read(0).Count);
        Assert.IsTrue((bool)Call(assembly, "SelectDraft", 1));
        Place(assembly, BurgerIngredient.TopBun);
        Assert.AreEqual(0, BurgerDraftWorkspace.SabotageCount(1));
        Assert.IsTrue((bool)Read(assembly, "CanCompleteBurger"));
        var finish = (Button)Read(assembly, "TutorialFinishButton");
        var inventory = Find("CookAndRun.Cooking.KitchenPattyInventory");
        finish.onClick.Invoke();
        var shown = BurgerDraftWorkspace.Read(1);
        Assert.AreEqual(3, shown.Count, "완성 시 처음 발동하면 방해 재료를 도마에 남긴다.");
        Assert.IsTrue(BurgerRecipe.IsSabotage(shown[1]));
        Assert.AreEqual(BurgerIngredient.TopBun, shown[2]);
        Assert.IsNull(Call(inventory, "GetBurger", 1), "방해 층이 나타난 첫 클릭에서 인벤토리에 저장하지 않는다.");
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        Place(assembly, BurgerIngredient.TopBun);
        finish.onClick.Invoke();
        Assert.AreEqual(2, BurgerDraftWorkspace.SabotageCount(1));
        Assert.IsNull(Call(inventory, "GetBurger", 1));
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        Place(assembly, BurgerIngredient.TopBun);
        finish.onClick.Invoke();
        yield return Until(() => (int)Read(assembly, "LayerCount") == 0, 5);
        Assert.IsTrue((bool)Call(assembly, "SelectDraft", 2));
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        Assert.AreEqual(0, BurgerDraftWorkspace.Read(2).Count);
        Assert.IsFalse(BurgerDraftWorkspace.NeedsSabotagePlan(2));
        Assert.AreEqual(0, BurgerDraftWorkspace.SabotageCount(2));
        Place(assembly, BurgerIngredient.BottomBun);
        Assert.IsTrue((bool)Read(assembly, "CanCompleteBurger"));
        ((Button)Read(assembly, "TutorialFinishButton")).onClick.Invoke();
        Assert.AreEqual(0, BurgerDraftWorkspace.Read(2).Count);

        Assert.IsTrue(flow.LoadGameplayScene("Kitchen"));
        yield return Ready("Kitchen");
        Assert.AreEqual(orderSnapshot, OrderSnapshot(Stage1Run.Instance.Batch), "씬을 오가도 같은 주문을 유지한다.");
        CollectionAssert.AreEqual(recipe, ((BurgerRecipe)Call(inventory, "GetBurger", 0)).Layers);
        CollectionAssert.AreEqual(new[] { BurgerIngredient.BottomBun, BurgerIngredient.TopBun },
            ((BurgerRecipe)Call(inventory, "GetBurger", 1)).Layers);
        Assert.IsTrue(BurgerRecipe.IsSabotage(((BurgerRecipe)Call(inventory, "GetBurger", 2)).Layers.Single()));
        foreach (var food in order.expected.foods.Where(food => food.id != "burger"))
        {
            var item = food.id == "fries" ? FoodItem.FrenchFries : FoodItem.ColaCan;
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
        Physics2D.SyncTransforms();
        yield return new WaitForSeconds(.2f);
        Assert.Less(Mathf.Abs(actor.transform.position.x - x), .14f);
        Object.Destroy(wall.gameObject);
        yield return null;

        // 현관에서 떨어진 곳에서 실제 F 입력이 기존 배달 컨트롤러를 통과하는지 확인한다.
        float lane = Enumerable.Range(1, 9).Select(i => Mathf.Lerp(map.bounds.min.x, map.bounds.max.x, i / 10f))
            .First(point => delivery.doors.All(door => Mathf.Abs(point - door.position.x) > delivery.doorInteractionRadius + 1));
        actor.transform.position = new Vector3(lane, ground, 0);
        delivery.Player.position = new Vector3(lane + .4f, delivery.Player.position.y, 0);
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
            Assert.Greater((float)Read(chase, "tiedRemaining"), 0);
            Assert.IsFalse((bool)Call(chase, "TryCapture"));
            float remaining = (float)Read(chase, "tiedRemaining");
            Vector3 caughtAt = actor.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
            flow.SetPaused(true);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.AreEqual(remaining, Read(chase, "tiedRemaining"));
            Assert.AreEqual(caughtAt, actor.transform.position);
            flow.SetPaused(false);
            yield return Until(() => (float)Read(chase, "tiedRemaining") == 0 && actor.transform.position != caughtAt, 8);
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

    [UnityTest] public IEnumerator Stage4SharesOneOrTwoSabotagesAcrossIngredientsAndKeepsTheirInventoryArt()
    {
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
        var replacements = new[] { BurgerIngredient.ToyCar, BurgerIngredient.Doenjang, BurgerIngredient.Kimchi,
            BurgerIngredient.Doenjang, BurgerIngredient.ToyCar, BurgerIngredient.Doenjang, BurgerIngredient.Kimchi };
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
                int slot = sample % BurgerDraftWorkspace.SlotCount;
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

        for (int i = 0; i < replacements.Length; i++)
        {
            int slot = i % BurgerDraftWorkspace.SlotCount;
            var next = BurgerDraftWorkspace.NextOddIngredient;
            Assert.IsTrue((bool)Call(assembly, "SelectDraft", slot));
            BurgerDraftWorkspace.PlanSabotage(slot, 2);
            Place(assembly, BurgerIngredient.BottomBun);
            Select(assembly, normalInputs[i]);
            CollectionAssert.AreEqual(new[] { BurgerIngredient.BottomBun }, BurgerDraftWorkspace.Read(slot));
            Assert.AreEqual(next, BurgerDraftWorkspace.NextOddIngredient, "선택과 슬롯 이동은 교대 순서를 소비하지 않는다.");
            // F는 이 공통 추가 경로를 부른다. 같은 위치에 정상 레이어가 더 생기지 않는지 확인한다.
            Call(assembly, "HandleAssemblyInteraction");
            CollectionAssert.AreEqual(new[] { BurgerIngredient.BottomBun, replacements[i] }, BurgerDraftWorkspace.Read(slot));
            var expectedNext = replacements[i] == BurgerIngredient.Doenjang ? next
                : replacements[i] == BurgerIngredient.ToyCar ? BurgerIngredient.Kimchi : BurgerIngredient.ToyCar;
            Assert.AreEqual(expectedNext, BurgerDraftWorkspace.NextOddIngredient);
            Assert.AreEqual(0, Read(assembly, "PlacedPattyCount"));
            var root = (Transform)Read(assembly, "layerRoot");
            var layer = root.GetComponentsInChildren<SpriteRenderer>().Last();
            Assert.AreEqual("Odd" + replacements[i], layer.sprite.name);
            Assert.Less(layer.sprite.rect.width, layer.sprite.texture.width);
            var landingFeedback = Runtime("CookAndRun.Cooking.IngredientLandingFeedback");
            yield return Until(() => root.GetComponentInChildren(landingFeedback) == null, 5);
            if (replacements[i] != BurgerIngredient.Doenjang)
            {
                var bun = root.GetComponentsInChildren<SpriteRenderer>().First();
                Assert.That(layer.bounds.size.x / bun.bounds.size.x, Is.InRange(.80f, .90f));
                Assert.That(layer.bounds.center.x, Is.EqualTo(bun.bounds.center.x).Within(.001f));
                Assert.That(layer.transform.localScale.x, Is.EqualTo(layer.transform.localScale.y).Within(.001f));
            }
            if (i <= 2) Stage3TugPlayTests.Capture("Stage4Alternation_" + replacements[i], 1024, 576);
            Place(assembly, BurgerIngredient.TopBun);
            finish.onClick.Invoke();
            Assert.AreEqual(1, Read(stock, "Count"));
            var stored = (BurgerRecipe)Call(inventory, "GetBurger", i);
            CollectionAssert.AreEqual(new[] { BurgerIngredient.BottomBun, replacements[i], BurgerIngredient.TopBun }, stored.Layers);
            Call(view, "SelectSlot", i);
            var details = Find("CookAndRun.Cooking.BurgerDetailsPanel");
            Assert.IsNotNull(details);
            StringAssert.Contains(BurgerRecipe.GetIngredientName(replacements[i]) + " × 1", ((Text)Read(details, "description")).text);
            Call(details, "Close");
        }

        Assert.IsTrue((bool)Call(assembly, "SelectDraft", 0));
        BurgerDraftWorkspace.PlanSabotage(0, 2, 4);
        Place(assembly, BurgerIngredient.BottomBun);
        Place(assembly, BurgerIngredient.Ketchup);
        CollectionAssert.AreEqual(new[] { BurgerIngredient.BottomBun, BurgerIngredient.Doenjang }, BurgerDraftWorkspace.Read(0));
        Assert.AreEqual(1, BurgerDraftWorkspace.SabotageCount(0));
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        Assert.IsTrue((bool)Call(assembly, "SelectDraft", 1));
        Assert.IsTrue(BurgerDraftWorkspace.NeedsSabotagePlan(1));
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
        var undone = (BurgerRecipe)Call(inventory, "GetBurger", replacements.Length);
        CollectionAssert.AreEqual(new[] { BurgerIngredient.BottomBun, BurgerIngredient.Ketchup, BurgerIngredient.Lettuce, BurgerIngredient.TopBun }, undone.Layers,
            "된장과 일반 방해 재료가 한도를 공유하고 두 번 제거한 뒤에도 정상 완성할 수 있다.");
    }

    [Test] public void Stage4DrawsVaryByRecipeAndDisplayOrderUsingExistingSchoolOrders()
    {
        var data = UnityEditor.AssetDatabase.LoadAssetAtPath<DeliveryStageData>("Assets/Resources/Stage4Sabotage/Stage4Orders.asset");
        var schoolRecipe = UnityEditor.AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>("Assets/Codes/BackendB/TutorialPractice.asset");
        var foreignOrders = data.orders.Where(order => order.awkwardKorean).ToArray();
        foreach (int seed in new[] { 27, 101, 144 })
        {
            var school = new Stage1Batch(seed, "stage4-foreign-source");
            Assert.IsTrue(school.Next(schoolRecipe.order.expected, 10000, school: true));
            var source = school.OrderIds.Select(school.Delivery.ReadOrder).Single(order => order.awkwardKorean);
            var reused = foreignOrders.Single(order => order.requestText == source.requestText);
            Assert.AreEqual(source.required, reused.required);
            Assert.AreEqual(source.forbidden, reused.forbidden);
            Assert.AreEqual(source.payment, reused.payment);
            CollectionAssert.AreEqual(source.expected.foods.Select(item => (item.id, item.label, item.count)),
                reused.expected.foods.Select(item => (item.id, item.label, item.count)));
            CollectionAssert.AreEqual(TutorialBurgerPlan.FromOrder(source.expected.burgers.Single()).Layers,
                BuildOrderRecipe(reused.expected.burgers.Single()));
        }

        var draws = new System.Collections.Generic.List<DeliveryOrder>();
        var arrangements = new System.Collections.Generic.HashSet<string>();
        for (int seed = 0; seed < 48; seed++)
        {
            var batch = new Stage1Batch(seed, "stage4-draw");
            Assert.IsTrue(batch.InitializeStage4(data.orders, data.addresses));
            var orders = batch.OrderIds.Select(batch.Delivery.ReadOrder).ToArray();
            CollectionAssert.AreEquivalent(new[] { "10", "12", "16" }, orders.Select(order => order.destinationId));
            var eightLayer = orders.Single(order => order.destinationId == "10").expected.burgers.Single();
            Assert.AreEqual(8, eightLayer.layers.Count);
            Assert.AreEqual(8, eightLayer.ingredients.Sum(item => item.count));
            Assert.That(eightLayer.ingredients.Count, Is.InRange(1, 3));
            Assert.IsFalse(eightLayer.ingredients.Any(item => item.id == "patty"));
            string snapshot = OrderSnapshot(batch);
            Assert.IsFalse(batch.InitializeStage4(data.orders, data.addresses));
            Assert.AreEqual(snapshot, OrderSnapshot(batch));
            draws.AddRange(orders);
            arrangements.Add(string.Join(",", orders.Select(order => order.destinationId)));
        }
        Assert.Greater(arrangements.Count, 1);
        foreach (var group in draws.GroupBy(order => order.destinationId))
            Assert.AreEqual(3, group.Select(order => DeliveryJudge.LayerDescription(order.expected.burgers.Single())).Distinct().Count());
    }

    [UnityTest] public IEnumerator Stage4AssemblyShowsThreeOrdersAndDeliversTheirActualRecipes()
    {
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
        CollectionAssert.AreEquivalent(new[] { "10", "12", "16" }, orders.Select(order => order.destinationId));
        Assert.AreEqual(1, orders.Count(order => order.awkwardKorean));
        string originalOrders = OrderSnapshot(run.Batch);

        foreach (var order in orders)
        {
            Assert.IsTrue(order.strictBurgerRecipe);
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
        Assert.AreEqual(Stage1OrderBoard.KitchenPanelHeight, orderRect.rect.height);
        Assert.That(orderRect.anchoredPosition.y, Is.EqualTo(-12).Within(.1f));
        Assert.That(Camera.main.orthographicSize, Is.GreaterThanOrEqualTo(5.1f));
        var orderBounds = DeliveryUiLayout.Bounds(orderRect, root);
        Assert.IsFalse(DeliveryUiLayout.Bounds(run.hud.TimerRect, root).Overlaps(orderBounds));
        foreach (var control in new[] { (RectTransform)finish.transform, (RectTransform)back.transform, (RectTransform)Read(assembly,"DraftControls") })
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
            Assert.AreEqual(orders[i].requestText,
                run.hud.ordersPanel.GetComponentsInChildren<Text>().Single(t => t.name == "SpecialRequest").text);
            var shownOrder = run.hud.ordersPanel.GetComponentsInChildren<Text>().Single(t => t.name == "LayerOrder_0");
            Assert.AreEqual(DeliveryJudge.LayerDescription(orders[i].expected.burgers.Single()), shownOrder.text);
            if (orders[i].destinationId == "10")
            {
                StringAssert.Contains("총 8개", orders[i].requestText);
                var quantities = run.hud.ordersPanel.GetComponentsInChildren<Text>()
                    .Where(text => text.name == "Name" && text.transform.parent.name.StartsWith("Item_"))
                    .Select(text => text.text);
                CollectionAssert.AreEquivalent(orders[i].expected.burgers.Single().ingredients.Select(item => item.label + " ×" + item.count),
                    quantities);
            }
            Stage3TugPlayTests.Capture("Stage4AssemblyOrder" + i, 1280, 720);
        }

        run.hud.CloseOrders();
        run.hud.OpenOrders();
        yield return null;
        Assert.AreEqual(originalOrders, OrderSnapshot(run.Batch));
        run.hud.CloseOrders();
        orders = orders.OrderBy(order => order.destinationId).ToArray(); // 패티가 없는 주문을 빈 트레이에서 먼저 조립한다.
        var inventory = Find("CookAndRun.Cooking.KitchenPattyInventory");
        var stock = Runtime("CookAndRun.Cooking.PattyTrayStock").GetProperty("Instance").GetValue(null);
        Assert.AreEqual(0, Read(stock, "Count"));
        for (int i = 0; i < orders.Length; i++)
        {
            if (i == 1)
            {
                var cooked = new KitchenInventoryState(8);
                Assert.IsTrue(cooked.TryAdd(FoodItem.CookedPatty));
                Assert.IsTrue(cooked.TryAdd(FoodItem.CookedPatty));
                Assert.AreEqual(2, Call(stock, "Deposit", cooked));
                Call(stock, "NotifyChanged");
            }
            Assert.IsTrue((bool)Call(assembly, "SelectDraft", i));
            var recipe = BuildOrderRecipe(orders[i].expected.burgers.Single()).ToArray();
            int replacementIndex = i == 0 ? 0 : 1;
            BurgerDraftWorkspace.PlanSabotage(i, replacementIndex + 1, replacementIndex + 3);
            int recovered = 0;
            foreach (var item in recipe)
            {
                Place(assembly, item);
                while (BurgerRecipe.IsSabotage(BurgerDraftWorkspace.Read(i).Last()))
                {
                    recovered++;
                    Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
                    Assert.AreEqual(recovered, BurgerDraftWorkspace.SabotageCount(i));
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
            var packed = PackForOrder(burger);
            Assert.IsEmpty(DeliveryJudge.CompareFood(orders[i], packed.contents));

            var reordered = recipe.ToArray();
            int different = Array.FindIndex(reordered, 2, item => item != reordered[1]);
            (reordered[1], reordered[different]) = (reordered[different], reordered[1]);
            AssertRejectedRecipe(orders[i], reordered, "쌓는 순서");
            AssertRejectedRecipe(orders[i], recipe.Where((_, index) => index != 1), "부족");
            AssertRejectedRecipe(orders[i], recipe.Prepend(BurgerIngredient.Tomato), "추가");
            foreach (var odd in new[] { BurgerIngredient.ToyCar, BurgerIngredient.Kimchi, BurgerIngredient.Doenjang })
                AssertRejectedRecipe(orders[i], recipe.Prepend(odd), BurgerRecipe.GetIngredientName(odd));

            var wrongPlan = i == 1 ? DeliveryAction.Knock | DeliveryAction.Hand : DeliveryAction.Door;
            Assert.IsNotEmpty(DeliveryJudge.Compare(orders[i], packed.contents, wrongPlan));
            var session = run.Batch.Delivery;
            Assert.IsTrue(session.AddBag(packed));
            Assert.IsTrue(session.TryDeliver(orders[i].orderId, packed.id, orders[i].required, session.Revision, true, out var result, out var reason), reason);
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
        .Select(order => order.destinationId + "/" + order.requestText + "/" + DeliveryJudge.LayerDescription(order.expected.burgers.Single())));

    static Bag PackForOrder(BurgerRecipe burger)
    {
        var inventory = new KitchenInventoryState(8);
        Assert.IsTrue(inventory.TryAddBurger(burger, _ => true));
        Assert.IsTrue(inventory.TryAdd(FoodItem.ColaCan));
        Assert.IsTrue(inventory.TryAdd(FoodItem.FrenchFries));
        var packing = new PackingState();
        Assert.AreEqual(3, packing.Deposit(inventory));
        Assert.IsTrue(packing.TryPack(new[] { 0, 1, 2 }, out var packed));
        return PackedBagAdapter.Convert(packed);
    }

    static System.Collections.Generic.IEnumerable<BurgerIngredient> BuildOrderRecipe(Burger burger) =>
        burger.layers.Select(id => id == "bottom-bun" ? BurgerIngredient.BottomBun :
            id == "top-bun" ? BurgerIngredient.TopBun : Enum.Parse<BurgerIngredient>(id, true));

    static void AssertRejectedRecipe(DeliveryOrder order, System.Collections.Generic.IEnumerable<BurgerIngredient> layers, string expectedReason)
    {
        var session = new DeliverySession();
        var bag = PackForOrder(new BurgerRecipe(layers));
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
    static IEnumerator Until(Func<bool> condition, float seconds = 35)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        Assert.IsTrue(condition());
    }
    static IEnumerator Direct(string name)
    {
        var op = SceneManager.LoadSceneAsync(name);
        while (!op.isDone) yield return null;
    }
    static IEnumerator Ready(string name) => Until(() => SceneManager.GetActiveScene().name == name &&
        !GameplayLoadingBridge.IsLoading && !GameplayLoadingBridge.IsTransitionActive && !GameplayLoadingBridge.IsSceneSwitching);
}
