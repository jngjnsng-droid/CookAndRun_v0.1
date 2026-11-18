using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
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

    [UnityTest] public IEnumerator DraftsPackAndDeliverWithOneOddLayerWhileRivalCanBeCaught()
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
        var order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
        Assert.IsTrue(flow.LoadGameplayScene("Making_Burger"));
        yield return Ready("Making_Burger");
        var assembly = Find("CookAndRun.Cooking.BurgerAssemblyController");
        var stock = Runtime("CookAndRun.Cooking.PattyTrayStock").GetProperty("Instance").GetValue(null);
        var expectedBurger = order.expected.burgers.Single();
        var recipe = expectedBurger.layers.Select(id => id == "top-bun" ? BurgerIngredient.TopBun :
            id == "bottom-bun" ? BurgerIngredient.BottomBun : Enum.Parse<BurgerIngredient>(id, true)).ToArray();
        var inventoryModel = new KitchenInventoryState(8);
        for (int i = 0; i < recipe.Count(item => item == BurgerIngredient.Patty); i++)
            Assert.IsTrue(inventoryModel.TryAdd(FoodItem.CookedPatty));
        Call(stock, "Deposit", inventoryModel);
        Call(stock, "NotifyChanged");
        // 강제 삽입 경로도 실제 완료 버튼 흐름을 사용한다.
        for (int slot = 0; slot < 3; slot++)
        {
            Assert.IsTrue((bool)Call(assembly, "SelectDraft", slot));
            BurgerDraftWorkspace.PlanSabotage(slot, slot == 0 ? 1 : 12,
                slot == 1 ? BurgerIngredient.StarCrisp : BurgerIngredient.SpiralJelly);
            if (slot > 0) Place(assembly, BurgerIngredient.BottomBun);
            else foreach (var item in recipe) Place(assembly, item);
        }
        Assert.IsTrue((bool)Call(assembly, "SelectDraft", 0));
        Assert.AreEqual(1, BurgerDraftWorkspace.Read(0).Count(BurgerRecipe.IsSabotage));
        Assert.AreEqual(recipe.Length + 1, Read(assembly, "LayerCount"));
        Assert.IsTrue((bool)Read(assembly, "CanCompleteBurger"));
        ((Button)Read(assembly, "TutorialFinishButton")).onClick.Invoke();
        Assert.AreEqual(0, BurgerDraftWorkspace.Read(0).Count);
        Assert.IsTrue((bool)Call(assembly, "SelectDraft", 1));
        Assert.IsTrue((bool)Read(assembly, "CanCompleteBurger"));
        ((Button)Read(assembly, "TutorialFinishButton")).onClick.Invoke();
        Assert.IsTrue((bool)Call(assembly, "SelectDraft", 2));
        Assert.IsTrue((bool)Call(assembly, "TryUndoLastIngredient"));
        Assert.AreEqual(0, BurgerDraftWorkspace.Read(2).Count);
        Place(assembly, BurgerIngredient.BottomBun);
        Assert.IsTrue((bool)Read(assembly, "CanCompleteBurger"));
        ((Button)Read(assembly, "TutorialFinishButton")).onClick.Invoke();
        Assert.AreEqual(0, BurgerDraftWorkspace.Read(2).Count);

        Assert.IsTrue(flow.LoadGameplayScene("Kitchen"));
        yield return Ready("Kitchen");
        var inventory = Find("CookAndRun.Cooking.KitchenPattyInventory");
        for (int i = 0; i < 3; i++)
        {
            var burger = (BurgerRecipe)Call(inventory, "GetBurger", i);
            Assert.AreEqual(1, burger.Layers.Count(BurgerRecipe.IsSabotage));
        }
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
        Assert.AreEqual(expectedBurger.layers.Count + 1, bag.contents.burgers[0].layers.Count);
        Assert.IsEmpty(DeliveryJudge.CompareFood(order.expected, bag.contents));
        run.Batch.Delivery.TryDeliverAccepted(order.orderId, bagId, order.required,
            run.Batch.Delivery.Revision, true, result => run.Settle(result, run.Batch.Rooms[0], run.AttemptToken),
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

    static void Place(Component assembly, BurgerIngredient item)
    {
        int wanted = item == BurgerIngredient.BottomBun ? 9 : (int)item;
        int current = (int)Read(assembly, "SelectedIngredientIndex");
        if (current != wanted) Call(assembly, "SelectIngredient", wanted - current);
        Assert.IsTrue((bool)Call(assembly, "TryPlaceSelectedIngredient"), item.ToString());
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
