using System;
using System.Collections;
using System.Linq;
using CookAndRun.Progression;
using CookAndRun.Cooking;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class StageSelectionTests
{
    [SetUp] public void PrepareSavedProfile()=>TutorialTestActions.BeginSavedProfile(nameof(StageSelectionTests),63);
    [TearDown] public void RestoreSavedProfile()=>TutorialTestActions.EndSavedProfile(nameof(StageSelectionTests));
    [Test]
    public void SelectionHasFiveWiredStagesQuestionAndWiredShop()
    {
        var previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Stage_Select.unity");
            var buttons = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Button>(true)).ToArray();
            for (int i = 0; i <= 5; i++)
            {
                var button = buttons.Single(b => b.name == "Stage" + i + "Button");
                Assert.IsTrue(button.interactable);
                Assert.AreEqual(1, button.onClick.GetPersistentEventCount());
                Assert.AreEqual("SelectStage", button.onClick.GetPersistentMethodName(0));
            }
            var shop = buttons.Single(b => b.name == "ShopButton");
            Assert.IsTrue(shop.interactable);
            Assert.AreEqual("ShopMarquee", shop.GetComponent<Image>().sprite.name);
            Assert.AreEqual(Vector2.one, ((RectTransform)shop.transform).anchorMax);
            Assert.AreEqual(1, shop.onClick.GetPersistentEventCount());
            Assert.AreEqual("OpenStore", shop.onClick.GetPersistentMethodName(0));
            Assert.IsNotNull(GameObject.Find("FinalStageQuestion").GetComponent<Image>().sprite);
            foreach (string name in new[] { "Stage_Select", "Stage1_Start", "Stage2_Start", "Stage3_Start", "Stage4_Start", "Stage5_Start" })
                Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == "Assets/Scenes/" + name + ".unity"));
        }
        finally
        {
            if (previous.Any(s => s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }

    [UnityTest]
    public IEnumerator ConnectedStagesStartWithoutClearsAndCanBeRevisited()
    {
        yield return new EnterPlayMode();
        yield return SelectionJourney();
        yield return new ExitPlayMode();
    }

    static IEnumerator SelectionJourney()
    {
        Application.runInBackground = true;
        GameplayLoadingBridge.SceneLoader = DirectLoad;
        new PlayerProgressStore().Save(0, 0, new System.Collections.Generic.Dictionary<string, int>());
        PlayerPrefs.SetInt("CookAndRun.ClearedStages", 0);
        PlayerPrefs.Save();
        if (GameFlowController.Instance != null) Object.Destroy(GameFlowController.Instance.gameObject);
        yield return null;
        yield return DirectLoad("Stage_Select");
        yield return Ready("Stage_Select");
        var flow = GameFlowController.EnsureExists();
        Assert.IsFalse(Enumerable.Range(0, 6).Any(flow.IsStageCleared));
        Assert.IsFalse(flow.TrySelectStage(-1));
        Assert.IsFalse(flow.TrySelectStage(6));
        Assert.IsTrue(GameObject.Find("Stage5Button").GetComponent<Button>().IsInteractable());

        foreach (int stage in new[] { 4, 2, 3, 1, 0, 4 })
        {
            Assert.IsFalse(Enumerable.Range(0, 6).Any(flow.IsStageCleared));
            var button = GameObject.Find("Stage" + stage + "Button").GetComponent<Button>();
            Assert.IsTrue(button.IsInteractable(), "선택 버튼 " + stage);
            button.onClick.Invoke();
            Assert.IsTrue(flow.IsSwitchingScene, "씬 이동 " + stage);
            Assert.IsFalse(flow.TrySelectStage(stage), "연타는 한 번만 이동한다.");
            yield return Ready("Kitchen");

            if (stage == 0) yield return TutorialTestActions.AcceptBriefing();
            else if (stage == 2 || stage == 3 || stage == 4)
            {
                string typeName = "CookAndRun.Opening.Stage" + (stage==4?3:stage) + "Opening";
                Type type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(typeName)).First(t => t != null);
                yield return Until(() => Object.FindFirstObjectByType(type) != null);
                type.GetMethod("Skip").Invoke(Object.FindFirstObjectByType(type), null);
            }

            yield return Until(() =>
            {
                TutorialTestActions.ClickBriefingIfVisible();
                if (stage == 0 && CookAndRun.Delivery.Stage1HUD.OpeningOrderReady)
                {
                    var opening = GameObject.Find("KitchenOpening")?.GetComponents<MonoBehaviour>()
                        .FirstOrDefault(script => script.GetType().Name == "KitchenOpening");
                    (opening?.GetType().GetProperty("OrderReceiptButton")?.GetValue(opening) as Button)?.onClick.Invoke();
                }
                return flow.CanAcceptActions;
            });
            Assert.AreEqual(stage, flow.Session.ChapterNumber);
            Assert.AreEqual(stage == 0, flow.TutorialMode);
            Assert.IsTrue(flow.ReturnToStageSelection());
            yield return Ready("Stage_Select");
            Assert.IsFalse(flow.HasRun);
        }
    }
    [UnityTearDown]
    public IEnumerator LeavePlayModeAfterFailure()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }
    static IEnumerator DirectLoad(string scene)
    {
        var operation = SceneManager.LoadSceneAsync(scene);
        while (!operation.isDone) yield return null;
    }
    static IEnumerator Ready(string scene)
    {
        yield return Until(() => SceneManager.GetActiveScene().name == scene && !GameFlowController.EnsureExists().IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        yield return null;
    }
    static IEnumerator Until(Func<bool> condition)
    {
        float end = Time.realtimeSinceStartup + 35;
        while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        Assert.IsTrue(condition(), "씬 전환/플레이 준비 시간 초과");
    }

    static Type CookingType(string name) => AppDomain.CurrentDomain.GetAssemblies()
        .Select(a => a.GetType("CookAndRun.Cooking." + name)).First(t => t != null);
    static Component CookingObject(string name) => (Component)Object.FindFirstObjectByType(CookingType(name));
    static object Field(object target, string name) => target.GetType()
        .GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(target);
    static object Property(object target, string name) => target.GetType().GetProperty(name).GetValue(target);
    static object InvokeCooking(object target, string name, params object[] args) => target.GetType()
        .GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(target, args);
    static object CookingStatic(string type, string name) => CookingType(type)
        .GetField(name, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
    static object SlotField(Component device, int index, string name) => Field(((Array)Field(device, "slots")).GetValue(index), name);
    static IEnumerator KitchenReady() => Until(() => SceneManager.GetActiveScene().name == "Kitchen" && GameFlowController.Instance.CanAcceptActions);

    [UnityTest]
    public IEnumerator SelectionClearsPreparationWithoutClearingInventoryWalletOrSettings()
    {
        yield return new EnterPlayMode();
        yield return PreparationResetJourney();
        yield return new ExitPlayMode();
    }

    static IEnumerator PreparationResetJourney()
    {
        GameplayLoadingBridge.SceneLoader = DirectLoad;
        var flow = GameFlowController.EnsureExists();
        flow.StartNewGame();
        yield return KitchenReady();
        yield return null;
        var inventory = CookingObject("KitchenPattyInventory");
        var tray = CookingType("PattyTrayStock").GetProperty("Instance").GetValue(null);
        var grill = CookingObject("GrillSystem");
        var fryer = CookingObject("FryerSystem");
        var packing = CookingObject("PackingController");
        Assert.IsNotNull(grill); Assert.IsNotNull(fryer); Assert.IsNotNull(packing);
        for (int i = 0; i < 3; i++) Assert.IsTrue((bool)InvokeCooking(inventory, "TryAddCookedPatty"));
        Assert.AreEqual(3, InvokeCooking(inventory, "MoveAllCookedPattiesTo", tray));
        Assert.IsTrue((bool)InvokeCooking(inventory, "TryAddItem", FoodItem.ColaCan));
        var savedBurger = new BurgerRecipe(new[] { BurgerIngredient.Lettuce, BurgerIngredient.TopBun });
        Assert.IsTrue((bool)CookingType("KitchenPattyInventory").GetMethod("TryStoreBurger")
            .Invoke(null, new object[] { savedBurger, new Func<int, bool>(amount => true) }));
        var inventoryState = (KitchenInventoryState)CookingStatic("KitchenPattyInventory", "storage");
        long wallet = flow.Session.Wallet;
        bool[] clears = Enumerable.Range(0, 6).Select(flow.IsStageCleared).ToArray();
        int savedClears = PlayerPrefs.GetInt("CookAndRun.ClearedStages", 0);
        float soundVolume = AudioListener.volume;
        var settings = flow.Settings;
        float cook = (float)Field(grill, "cookSeconds"), burn = (float)Field(grill, "burnAfterSeconds");
        var grillModels = new GrillSlotState[4];
        double[] times = { 1, cook + .1, cook + burn + 1, 2 };
        for (int i = 0; i < 4; i++)
        {
            grillModels[i] = (GrillSlotState)SlotField(grill, i, "model");
            Assert.IsTrue(grillModels[i].TryInteract(null));
            grillModels[i].Tick(times[i], cook, burn);
        }
        InvokeCooking(grill, "RefreshAll");
        var frying = new[] { (FryerSlotState)SlotField(fryer, 0, "state"), (FryerSlotState)SlotField(fryer, 1, "state") };
        foreach (var model in frying) Assert.IsTrue(model.TryInteract(null));
        frying[0].Tick(1); frying[1].Tick(frying[1].CookSeconds + frying[1].BurnAfterSeconds + 1);
        BurgerIngredient[][] drafts = {
            new[] { BurgerIngredient.BottomBun, BurgerIngredient.Patty, BurgerIngredient.Cheese, BurgerIngredient.TopBun },
            new[] { BurgerIngredient.Lettuce, BurgerIngredient.Patty, BurgerIngredient.Mayonnaise },
            new[] { BurgerIngredient.BottomBun, BurgerIngredient.Onion, BurgerIngredient.Patty }
        };
        for (int i = 0; i < 3; i++) BurgerDraftWorkspace.Save(i, drafts[i]);
        BurgerDraftWorkspace.Select(2);
        var pack = (PackingState)Property(packing, "State");
        var food = new KitchenInventoryState(8);
        food.TryAdd(FoodItem.FrenchFries); food.TryAdd(FoodItem.ZeroColaBottle); food.TryAdd(FoodItem.ColaCan);
        Assert.AreEqual(3, pack.Deposit(food));
        Assert.IsTrue(pack.TryPack(new[] { 0 }, out _));
        Assert.AreEqual(2, pack.Count); Assert.AreEqual(1, pack.Bags.Count);
        int kitchen = SceneManager.GetActiveScene().handle;
        double fryingBefore = frying[0].ElapsedSeconds;
        Assert.IsTrue((bool)CookingType("BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null, null));
        yield return null; yield return null;
        var assembly = CookingObject("BurgerAssemblyController");
        Assert.AreEqual(3, Property(tray, "Count"));
        Assert.IsTrue((bool)Property(assembly, "CanCompleteBurger"));
        for (int i = 0; i < 3; i++)
        {
            Assert.IsTrue((bool)InvokeCooking(assembly, "SelectDraft", i));
            CollectionAssert.AreEqual(drafts[i], BurgerDraftWorkspace.Read(i));
            Assert.AreEqual(drafts[i].Length, Property(assembly, "LayerCount"));
            Assert.AreEqual(1, Property(assembly, "PlacedPattyCount"));
        }
        yield return new WaitForSecondsRealtime(.15f);
        Assert.Greater(frying[0].ElapsedSeconds, fryingBefore);
        Assert.AreEqual(kitchen, SceneManager.GetActiveScene().handle);
        Assert.AreSame(grill, CookingObject("GrillSystem"));
        for (int i = 0; i < 4; i++) Assert.AreSame(grillModels[i], SlotField(grill, i, "model"));
        Assert.AreSame(pack, Property(packing, "State"));
        Assert.AreEqual(2, pack.Count); Assert.AreEqual(1, pack.Bags.Count);
        InvokeCooking(CookingObject("BurgerAssemblyOverlay"), "Close");
        yield return null; yield return null;

        var player = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(c => c.GetType().Name == "PlayerMovement");
        var table = (Vector3)Field(packing, "table");
        player.transform.position = new Vector3(table.x, player.transform.position.y, 0);
        yield return null;
        Assert.IsTrue((bool)InvokeCooking(packing, "SetOpen", true));
        Assert.IsTrue((bool)InvokeCooking(packing, "ToggleSelection", 0));
        Assert.IsTrue((bool)Property(packing, "IsOpen"));
        Assert.IsTrue((bool)InvokeCooking(packing, "IsSelected", 0));
        var trayStation = CookingObject("PattyTrayStation");
        Assert.Greater(((System.Collections.ICollection)Field(trayStation, "patties")).Count, 0);
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Ready("Stage_Select");
        Assert.AreEqual(0, Property(tray, "Count"));
        foreach (var model in frying)
        {
            Assert.AreEqual(PattyState.Empty, model.State);
            Assert.AreEqual(0, model.ElapsedSeconds);
            Assert.AreEqual(0, model.FrameIndex);
            model.Tick(100);
            Assert.AreEqual(PattyState.Empty, model.State, "늦게 들어온 시간 갱신이 이전 감자튀김을 완성하지 않는다.");
        }
        for (int i = 0; i < 3; i++)
        {
            Assert.AreEqual(0, BurgerDraftWorkspace.Read(i).Count);
            Assert.AreEqual(0, BurgerDraftWorkspace.OtherPatties(i));
        }
        Assert.AreEqual(0, BurgerDraftWorkspace.Selected);
        Assert.IsNull(CookingStatic("PackingController", "shared"));
        Assert.IsNull(CookingStatic("PackingController", "openPacking"));
        Assert.IsTrue(grill == null && packing == null && assembly == null && trayStation == null, "씬 소유 조리·선택·표시 오브젝트도 제거한다.");
        Assert.IsFalse(Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(r => r.name.StartsWith("StoredPatty")));
        Assert.AreSame(inventoryState, CookingStatic("KitchenPattyInventory", "storage"));
        Assert.AreEqual(2, inventoryState.Count);
        Assert.AreSame(savedBurger, inventoryState.GetBurger(1));
        Assert.AreEqual(wallet, flow.Session.Wallet);
        CollectionAssert.AreEqual(clears, Enumerable.Range(0, 6).Select(flow.IsStageCleared));
        Assert.AreEqual(savedClears, PlayerPrefs.GetInt("CookAndRun.ClearedStages", 0));
        Assert.AreSame(settings, flow.Settings); Assert.AreEqual(soundVolume, AudioListener.volume);
        yield return new WaitForSecondsRealtime(.2f);
        Assert.AreEqual(2, inventoryState.Count, "늦은 조리 완료로 음식이 추가되지 않는다.");
        yield return DirectLoad("Kitchen"); yield return KitchenReady(); yield return null;
        grill = CookingObject("GrillSystem"); fryer = CookingObject("FryerSystem"); packing = CookingObject("PackingController");
        for (int i = 0; i < 4; i++)
        {
            var model = (GrillSlotState)SlotField(grill, i, "model");
            Assert.AreEqual(PattyState.Empty, model.State); Assert.AreEqual(0, model.ElapsedSeconds);
            Assert.IsFalse(((SpriteRenderer)SlotField(grill, i, "pattyRenderer")).enabled);
        }
        Assert.AreEqual(0, Property(tray, "Count"));
        Assert.AreEqual(0, ((System.Collections.ICollection)Field(CookingObject("PattyTrayStation"), "patties")).Count);
        Assert.AreSame(frying[0], SlotField(fryer, 0, "state"));
        Assert.AreEqual(PattyState.Empty, frying[0].State);
        pack = (PackingState)Property(packing, "State");
        Assert.AreEqual(0, pack.Count); Assert.AreEqual(0, pack.Bags.Count);
        Assert.IsFalse((bool)Property(packing, "IsOpen"));
        Assert.IsFalse((bool)InvokeCooking(packing, "IsSelected", 0));
        Assert.IsTrue((bool)CookingType("BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null, null));
        yield return null; yield return null;
        assembly = CookingObject("BurgerAssemblyController");
        for (int i = 0; i < 3; i++)
        {
            Assert.IsTrue((bool)InvokeCooking(assembly, "SelectDraft", i));
            Assert.AreEqual(0, Property(assembly, "LayerCount")); Assert.AreEqual(0, Property(assembly, "PlacedPattyCount"));
            Assert.AreEqual(0, Field(assembly, "accumulatedHeight")); Assert.IsNull(Field(assembly, "pendingBurger"));
            Assert.IsFalse((bool)Property(assembly, "CanCompleteBurger"));
        }
        InvokeCooking(CookingObject("BurgerAssemblyOverlay"), "Close"); yield return null; yield return null;
        Assert.IsTrue(frying[1].TryInteract(null)); frying[1].Tick(frying[1].CookSeconds);
        Assert.AreEqual(PattyState.Cooked, frying[1].State);
        Assert.IsTrue(flow.ReturnToStageSelection()); yield return Ready("Stage_Select");
        Assert.AreEqual(PattyState.Empty, frying[1].State); Assert.AreEqual(0, frying[1].ElapsedSeconds);
        Assert.AreEqual(wallet, flow.Session.Wallet); Assert.AreEqual(2, inventoryState.Count);
    }
}
