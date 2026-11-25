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
using Flow = CookAndRun.Progression.GameFlowController;

public sealed class StudioFinalJourneyTests
{
    [SetUp] public void SaveProfile() => TutorialTestActions.BeginSavedProfile(nameof(StudioFinalJourneyTests));
    [TearDown] public void RestoreProfile() => TutorialTestActions.EndSavedProfile(nameof(StudioFinalJourneyTests));

    [UnityTest] public IEnumerator StageSelectKitchenAndThreeRealDeliverySettlements()
    {
        if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        foreach (var frame in StudioTestSteps.Frames(Journey())) yield return frame;
        yield return new ExitPlayMode();
    }

    private static IEnumerator Journey()
    {
        var flow = Flow.EnsureExists();
        yield return SceneManager.LoadSceneAsync("Stage_Select");
        yield return Until(() => Flow.Instance != null && !GameplayLoadingBridge.IsTransitionActive && !Flow.Instance.IsSwitchingScene);
        for (int stage = 0; stage <= 5; stage++) Assert.IsFalse(flow.IsStageCleared(stage));
        for (int stage = 1; stage <= 4; stage++) Assert.IsFalse(flow.IsStageUnlocked(stage));
        var finalButton = GameObject.Find("Stage5Button").GetComponent<Button>();
        Assert.IsTrue(finalButton.isActiveAndEnabled && finalButton.interactable);
        finalButton.onClick.Invoke();
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage5_Kitchen" && Stage1Run.Instance?.Batch?.OrderIds?.Length == 3 &&
            !GameplayLoadingBridge.IsTransitionActive && flow.CanAcceptActions);

        var run = Stage1Run.Instance;
        int token = run.AttemptToken;
        var session = flow.Session;
        Assert.AreEqual(5, session.ChapterNumber);
        foreach (string side in new[] { "Kitchen", "Boss Kitchen" })
            Assert.AreEqual("DuelKitchen", GameObject.Find(side).GetComponent<SpriteRenderer>().sprite.texture.name);
        Assert.IsFalse(session.CurrentRules.HasTimeLimit);
        Assert.IsFalse(flow.IsStageCleared(5));
        AssertGauge(session);
        var orders = run.Batch.OrderIds.Select(run.Batch.Delivery.ReadOrder).ToArray();
        var inventory = FindKitchenComponent("KitchenPattyInventory");
        var movePatties = inventory.GetType().GetMethod("MoveAllCookedPattiesTo");
        var tray = movePatties.GetParameters()[0].ParameterType.GetProperty("Instance").GetValue(null);
        int pattyCount = orders.SelectMany(o => o.expected.burgers).SelectMany(b => b.ingredients)
            .Where(a => a.id == "patty").Sum(a => a.count);
        for (int i = 0; i < pattyCount; i++) Assert.IsTrue((bool)Call(inventory, "TryAddCookedPatty"));
        Assert.AreEqual(pattyCount, movePatties.Invoke(inventory, new[] { tray }));
        Assert.IsTrue(run.Travel("Making_Burger"));
        yield return Until(() => SceneManager.GetActiveScene().name == "Making_Burger" && flow.CanAcceptActions &&
            !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        AssertGauge(session);
        var assembly = FindKitchenComponent("BurgerAssemblyController");
        var finish = (Button)assembly.GetType().GetProperty("TutorialFinishButton").GetValue(assembly);
        foreach (var order in orders)
        {
            PlaceIngredient(assembly, BurgerIngredient.TopBun);
            foreach (var amount in order.expected.burgers.Single().ingredients.Where(a => a.id != "bun"))
                for (int n = 0; n < amount.count; n++)
                    PlaceIngredient(assembly, (BurgerIngredient)Enum.Parse(typeof(BurgerIngredient), amount.id, true));
            PlaceIngredient(assembly, BurgerIngredient.TopBun);
            Assert.IsTrue(finish.interactable);
            finish.onClick.Invoke();
        }
        Assert.AreEqual(0, tray.GetType().GetProperty("Count").GetValue(tray));
        Assert.IsTrue(run.Travel("Kitchen"));
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage5_Kitchen" && flow.CanAcceptActions &&
            !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        var packing = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .Single(component => component.GetType().Name == "PackingController");
        var packingType = packing.GetType();
        const System.Reflection.BindingFlags instanceFields =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        yield return Until(() => packingType.GetField("view", instanceFields).GetValue(packing) != null &&
            Time.timeScale > 0 && !GameplayLoadingBridge.IsLoading);
        run.hud.CloseOrders();
        var table = (Vector3)packingType.GetProperty("TutorialTargetPosition").GetValue(packing);
        var player = ((Component)packingType.GetField("player", instanceFields).GetValue(packing)).transform;
        var body = player.GetComponent<Rigidbody2D>();
        body.position = new Vector2(table.x, body.position.y);
        player.position = new Vector3(table.x, body.position.y, player.position.z);
        Physics2D.SyncTransforms();
        Assert.IsTrue((bool)packingType.GetProperty("IsTutorialInRange").GetValue(packing),
            $"포장대 {table.x}, 플레이어 {player.position.x}");
        var openPacking = packingType.GetMethod("SetOpen");
        bool opened = (bool)openPacking.Invoke(packing,new object[]{true});
        Assert.IsTrue(opened,
            $"world={flow.CanAcceptActions}, packing={flow.IsSchoolPackingOpen}, loading={GameplayLoadingBridge.IsLoading}, " +
            $"enabled={packing.isActiveAndEnabled}, timeScale={Time.timeScale}, station distance={packingType.GetProperty("InteractionDistanceSquared").GetValue(packing)}");
        double before = session.RivalProgress01;
        yield return new WaitForSecondsRealtime(.3f);
        Assert.Greater(session.RivalProgress01,before);
        Assert.AreEqual(0,session.LoadingDepth);
        var packingOrders = GameObject.Find("StudioPackingOrder");
        Assert.IsNotNull(packingOrders);
        for (int i = 0; i < orders.Length; i++)
        {
            packingOrders.transform.Find("Orders/Order" + i).GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual(i, run.ViewedOrderIndex);
            StringAssert.Contains(run.DestinationLabel(orders[i].destinationId),
                packingOrders.transform.Find("OrderViewport/Details/Destination").GetComponent<Text>().text);
        }
        Assert.IsTrue((bool)openPacking.Invoke(packing,new object[]{false}));
        inventory = FindKitchenComponent("KitchenPattyInventory");
        Assert.AreEqual(orders.Length, Call(packing, "TryDeposit"));
        var packingState = (PackingState)packingType.GetProperty("State").GetValue(packing);
        for (int i = 0; i < orders.Length; ++i)
        {
            var sides = orders[i].expected.foods.Where(food => food.id != "burger").ToArray();
            foreach (var food in sides)
                for (int n = 0; n < food.count; ++n)
                    Assert.IsTrue((bool)Call(inventory, "TryAddItem", SideItem(food.id)));
            Assert.AreEqual(sides.Sum(food => food.count), Call(packing, "TryDeposit"));
            Assert.IsTrue((bool)Call(packing, "SetOpen", true));
            Assert.IsTrue((bool)Call(packing, "ToggleSelection", 0));
            for (int slot = orders.Length - i; slot < packingState.Count; slot++)
                Assert.IsTrue((bool)Call(packing, "ToggleSelection", slot));
            Assert.IsTrue((bool)Call(packing, "TryPackSelected"));
            Assert.IsTrue((bool)Call(packing, "SetOpen", false));
        }
        var packedIds = packingState.Bags.Select(b => b.Id).ToArray();
        Assert.AreEqual(orders.Length, packedIds.Length);
        Assert.AreEqual(0, run.Batch.Delivery.BagCount);
        Assert.IsTrue(run.Travel(run.DeliveryScene));
        yield return Until(() => SceneManager.GetActiveScene().name == run.DeliveryScene && flow.CanAcceptActions &&
            !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);

        AssertGauge(session);
        CollectionAssert.AreEqual(packedIds, run.Batch.Delivery.PackedBagIds);
        Assert.IsEmpty(packingState.Bags);
        int ended = 0;
        flow.ChapterEnded += result =>
        {
            ++ended;
            Assert.IsTrue(result.Passed);
            Assert.AreEqual(0, run.Batch.Delivery.BagCount);
            Assert.IsTrue(run.Batch.Delivery.IsCompleted(run.Batch.OrderIds[2]));
        };
        for (int i = 0; i < 3; ++i)
        {
            int room = i + 1;
            var order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);
            Assert.IsTrue(flow.RecordStudioEncounter(token, room));
            Assert.IsFalse(flow.CanAcceptActions);
            Assert.IsFalse(flow.ResolveStudioEncounter(token - 1, room, true));
            Assert.IsTrue(flow.ResolveStudioEncounter(token, room, true));
            var canvasRoot = (RectTransform)run.hud.GetComponentInParent<Canvas>().transform;
            var hall = UnityEngine.Object.FindFirstObjectByType<Stage1DeliveryController>();
            var playerSprites = hall.player.GetComponentsInChildren<Renderer>()
                .Where(sprite => sprite.enabled && !sprite.forceRenderingOff).ToArray();
            Assert.IsNotEmpty(playerSprites);
            var guest = StudioFirstPersonHandOff.Open(canvasRoot, run, room);
            Assert.IsNotNull(guest);
            Assert.IsTrue(playerSprites.All(sprite => !sprite.gameObject.activeInHierarchy || sprite.forceRenderingOff), "응대 중에는 배달원이 손님 뒤로 비치지 않는다.");
            yield return Until(() => guest.transform.Find("Desk/DeliveryBags").gameObject.activeInHierarchy);
            Press(guest, "Desk/DeliveryBags/Bag1");
            if (order.payment == DeliveryPayment.Cash)
            {
                Press(guest, "Desk/Contents/Cash");
                int change = order.cashReceived - order.displayPrice;
                foreach (int amount in new[] {10000,5000,1000})
                    while (change >= amount)
                    {
                        Press(guest, "Desk/Payment/CashInput/Add" + amount);
                        change -= amount;
                    }
                Press(guest, "Desk/Payment/CashInput/Confirm");
            }
            else
            {
                Press(guest, "Desk/Contents/Prepaid");
                Press(guest, "Desk/Payment/PaymentChoices/Prepaid");
            }
            Assert.IsTrue(run.Batch.Delivery.GetResult(order.orderId).Success);
            Assert.AreEqual(0, ended, "승리 엔딩 완료 전에는 결과 알림을 보내지 않는다.");
            if (room < 3)
            {
                yield return Until(() => guest.transform.Find("Desk/DeliveryResult/Next") != null);
                Press(guest, "Desk/DeliveryResult/Next");
            }
            yield return Until(() => guest == null || !guest.IsOpen);
            Assert.IsTrue(playerSprites.All(sprite => !sprite.forceRenderingOff), "응대가 끝나면 복도의 배달원이 다시 보인다.");
            if (room == 1)
            {
                yield return Until(() => run.hud.travel.isActiveAndEnabled && run.hud.travel.interactable);
                run.hud.travel.onClick.Invoke();
                yield return Until(() => SceneManager.GetActiveScene().name == "Stage5_Kitchen" && flow.CanAcceptActions &&
                    !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
                CollectionAssert.AreEqual(packedIds.Skip(1), run.Batch.Delivery.PackedBagIds);
                yield return Until(() => run.hud.travel.isActiveAndEnabled && run.hud.travel.interactable);
                run.hud.travel.onClick.Invoke();
                yield return Until(() => SceneManager.GetActiveScene().name == run.DeliveryScene && flow.CanAcceptActions &&
                    !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
                Assert.AreEqual(2, session.StudioRace.RoomNumber);
                Assert.IsTrue(run.Batch.Delivery.IsCompleted(order.orderId));
            }
        }
        Assert.IsTrue(flow.IsStage5EndingPending);
        Assert.IsFalse(flow.IsStageCleared(5));
        Assert.IsFalse(flow.CompleteStage5Ending(token-1));
        yield return Until(() => GameObject.Find("Stage5EndingCanvas") != null);
        var ending = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(c => c.GetType().Name == "Stage5Ending");
        ending.GetType().GetMethod("Skip").Invoke(ending, null);
        yield return Until(() => !flow.IsEndingPending && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsFalse(flow.CompleteStage5Ending(token));
        Assert.IsTrue(run.Ended);
        Assert.AreEqual(3, session.LastResult.CompletedOrders);
        Assert.IsTrue(flow.IsStageCleared(5));
        yield return Until(() => run.hud.resultPanel.activeInHierarchy);
        Assert.AreSame(run.hud.passed, run.hud.resultImage.sprite);
        Assert.AreEqual("스테이지 선택", run.hud.menu.GetComponentInChildren<Text>().text);
        flow.PublishStage1Settlement();
        Assert.AreEqual(1, ended);
    }

    private static void AssertGauge(GameSession session)
    {
        var gauge = GameObject.Find("Stage5 Rival Progress")?.GetComponentInChildren<Canvas>(true);
        Assert.IsNotNull(gauge, SceneManager.GetActiveScene().name);
        Assert.IsTrue(gauge.enabled);
        var fill = gauge.GetComponentsInChildren<Image>().Single(i => i.name == "게이지 채움");
        Assert.AreEqual("RivalGaugeFillV2", fill.sprite.name);
        Assert.AreEqual(session.RivalProgress01, fill.fillAmount, .01);
    }

    private static Component FindKitchenComponent(string name) =>
        UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(c => c.GetType().Name == name);

    private static object Call(Component component, string method, params object[] args) =>
        component.GetType().GetMethod(method).Invoke(component, args);

    private static void PlaceIngredient(Component assembly, BurgerIngredient ingredient)
    {
        int index = (int)assembly.GetType().GetProperty("SelectedIngredientIndex").GetValue(assembly);
        Call(assembly, "SelectIngredient", (int)ingredient - index);
        Assert.IsTrue((bool)Call(assembly, "TryPlaceSelectedIngredient"), ingredient.ToString());
    }

    private static FoodItem SideItem(string id)
    {
        switch (id)
        {
            case "cola": return FoodItem.ColaCan;
            case "cola-bottle": return FoodItem.ColaBottle;
            case "zero-cola": return FoodItem.ZeroColaCan;
            case "zero-cola-bottle": return FoodItem.ZeroColaBottle;
            case "fries": return FoodItem.FrenchFries;
            default: throw new ArgumentOutOfRangeException(nameof(id), id, "결승 주문에 없는 음식");
        }
    }

    private static void Press(StudioFirstPersonHandOff guest,string path)
    {
        var control = guest.transform.Find(path)?.GetComponent<Button>();
        Assert.IsNotNull(control,path);
        Assert.IsTrue(control.gameObject.activeInHierarchy && control.interactable,path);
        control.onClick.Invoke();
    }

    private static IEnumerator Until(Func<bool> condition)
    {
        float end = Time.realtimeSinceStartup + 50;
        do
        {
            yield return null;
            var opening = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(c => c.GetType().Name == "Stage5Opening");
            if (opening != null) opening.GetType().GetMethod("Skip").Invoke(opening, null);
            var guide = GameObject.Find("StudioRulesUnderstood");
            if (guide != null) guide.GetComponent<Button>().onClick.Invoke();
            if (condition()) yield break;
        } while (Time.realtimeSinceStartup < end);
        Assert.Fail("결승 진행 대기 시간 초과: " + SceneManager.GetActiveScene().name);
    }
}
