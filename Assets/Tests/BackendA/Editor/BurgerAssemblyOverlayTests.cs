using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Progression;
using CookAndRun.Cooking;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class BurgerAssemblyOverlayTests
{
    [SetUp] public void PrepareSavedProfile()=>TutorialTestActions.BeginSavedProfile(nameof(BurgerAssemblyOverlayTests),1);
    [TearDown] public void RestoreSavedProfile()=>TutorialTestActions.EndSavedProfile(nameof(BurgerAssemblyOverlayTests));
    private static Type RuntimeType(string name) => AppDomain.CurrentDomain.GetAssemblies()
        .Select(a => a.GetType("CookAndRun.Cooking." + name)).First(t => t != null);
    private static object Call(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name).Invoke(target, args);
    private static object SlotModel(Component system, string field)
    {
        var slots = (Array)system.GetType().GetField("slots", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(system);
        return slots.GetValue(0).GetType().GetField(field).GetValue(slots.GetValue(0));
    }
    private static double Elapsed(object state) => (double)state.GetType().GetProperty("ElapsedSeconds").GetValue(state);

    private static IEnumerator LoadScene(string name)
    {
        var operation = SceneManager.LoadSceneAsync(name);
        while (!operation.isDone) yield return null;
    }

    static void Capture(string name,int width,int height) {
        var audit=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        audit.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/AssemblyValidation/"+name+".png",width,height});
    }
    [UnityTest]
    public IEnumerator AssemblyKeepsKitchenCookingAndCancelDoesNotConsumePatties()
    {
        yield return new EnterPlayMode();
        var flow = GameFlowController.EnsureExists();
        GameplayLoadingBridge.SceneLoader = LoadScene;
        Assert.IsTrue(flow.ReturnToStageSelection());
        float selectionTimeout = Time.realtimeSinceStartup + 40;
        while (SceneManager.GetActiveScene().name != "Stage_Select" || flow.IsSwitchingScene)
        {
            Assert.Less(Time.realtimeSinceStartup, selectionTimeout);
            yield return null;
        }
        Assert.IsTrue(flow.TrySelectStage(1));
        float timeout = Time.realtimeSinceStartup + 40;
        while (SceneManager.GetActiveScene().name != "Kitchen" || flow.IsSwitchingScene || flow.Session.LoadingDepth > 0)
        {
            Assert.Less(Time.realtimeSinceStartup, timeout);
            yield return null;
        }
        while (!flow.CanAcceptActions) yield return null;
        yield return null;
        var kitchen = SceneManager.GetActiveScene();
        var grill = (Component)Object.FindFirstObjectByType(RuntimeType("GrillSystem"));
        var fryer = (Component)Object.FindFirstObjectByType(RuntimeType("FryerSystem"));
        Assert.IsNotNull(grill); Assert.IsNotNull(fryer);
        var patty = SlotModel(grill, "model");
        var fries = SlotModel(fryer, "state");
        Assert.IsTrue((bool)Call(patty, "TryInteract", new object[] { null }));
        Assert.IsTrue((bool)Call(fries, "TryInteract", new object[] { null }));
        var inventory = Object.FindFirstObjectByType(RuntimeType("KitchenPattyInventory"));
        var tray = RuntimeType("PattyTrayStock").GetProperty("Instance").GetValue(null);
        Assert.IsTrue((bool)Call(inventory, "TryAddCookedPatty"));
        Call(inventory, "MoveAllCookedPattiesTo", tray);
        int trayCount = (int)tray.GetType().GetProperty("Count").GetValue(tray);
        var camera = Camera.main;
        var overlayType = RuntimeType("BurgerAssemblyOverlay");
        var assemblyType = RuntimeType("BurgerAssemblyController");
        int depth = flow.Session.LoadingDepth;
        Assert.IsTrue((bool)overlayType.GetMethod("TryOpen").Invoke(null, null));
        Assert.IsFalse((bool)overlayType.GetMethod("TryOpen").Invoke(null, null));
        yield return null;
        Assert.AreEqual(kitchen.handle, SceneManager.GetActiveScene().handle);
        Assert.AreEqual(1, SceneManager.sceneCount, "조립용 씬을 추가 로드하지 않는다.");
        Assert.AreSame(grill, Object.FindFirstObjectByType(RuntimeType("GrillSystem")));
        Assert.IsFalse(camera.enabled);
        var assembly = Object.FindFirstObjectByType(assemblyType);
        Assert.IsNotNull(assembly);
        var runType = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CookAndRun.Delivery.Stage1Run")).First(t => t != null);
        var run = (Component)Object.FindFirstObjectByType(runType);
        var hud = (Component)runType.GetField("hud").GetValue(run);
        Call(hud, "OpenOrders");
        Assert.IsTrue((bool)assemblyType.GetMethod("CanUseInput", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(assembly, new object[]{false}),
            "주문 요청사항을 보면서도 조립 입력을 받는다.");
        Assert.IsTrue((bool)Call(assembly, "TryPlaceSelectedIngredient"));
        Call(hud, "CloseOrders");
        Call(assembly, "SelectIngredient", -9);
        Assert.IsTrue((bool)Call(assembly, "TryPlaceSelectedIngredient"));
        double pattyBefore = Elapsed(patty), friesBefore = Elapsed(fries);
        double clockBefore = flow.Session.RemainingSeconds;
        yield return new WaitForSecondsRealtime(.35f);
        Assert.Greater(Elapsed(patty), pattyBefore);
        Assert.Greater(Elapsed(fries), friesBefore);
        Assert.Less(flow.Session.RemainingSeconds, clockBefore);
        Assert.AreEqual(depth, flow.Session.LoadingDepth);
        var overlay = (Component)Object.FindFirstObjectByType(overlayType);
        // 배치 Editor에는 Game 뷰 포커스가 없으므로 ESC 이벤트를 직접 처리해 실제 Update 경로를 호출한다.
        var previousSettings = InputSystem.settings;
        var testSettings = Object.Instantiate(previousSettings);
        testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testSettings;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        InputSystem.EnableDevice(keyboard);
        keyboard.MakeCurrent();
        try
        {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
        InputSystem.Update();
        Assert.IsTrue(keyboard.escapeKey.wasPressedThisFrame);
        var pauseType = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CookAndRun.Presentation.GlobalPauseMenu")).First(t => t != null);
        var pauseMenu = (Component)Object.FindFirstObjectByType(pauseType);
        pauseMenu.SendMessage("Update");
        Assert.IsFalse(flow.IsSystemMenuOpen, "조립 중 ESC는 전역 메뉴를 열지 않는다.");
        overlay.SendMessage("Update");
        flow.SendMessage("Update");
        Assert.IsTrue(overlay == null || !overlay.gameObject.activeSelf, "ESC로 조립 창을 닫는다.");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.Update();
        Assert.AreEqual(trayCount, tray.GetType().GetProperty("Count").GetValue(tray));
        Assert.IsTrue(camera.enabled);
        Assert.GreaterOrEqual((int)typeof(GameFlowController).GetField("consumedPauseShortcutFrame", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(flow), Time.frameCount - 1);
        yield return null;
        Assert.AreSame(patty, SlotModel(grill, "model"));
        Assert.AreSame(fries, SlotModel(fryer, "state"));
        Assert.IsTrue((bool)overlayType.GetMethod("TryOpen").Invoke(null, null));
        yield return null;
        assembly = Object.FindFirstObjectByType(assemblyType);
        Assert.AreEqual(2, assemblyType.GetProperty("LayerCount").GetValue(assembly), "닫아도 같은 스테이지의 조립은 유지된다.");
        Assert.IsTrue((bool)Call(assembly,"TryUndoLastIngredient"));
        Assert.AreEqual(trayCount,tray.GetType().GetProperty("Count").GetValue(tray),"취소는 미차감 패티를 복제하지 않는다.");
        Call(assembly,"SelectIngredient",-9);
        Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));
        Assert.IsTrue((bool)Call(assembly,"SelectDraft",1));
        Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));
        Call(assembly,"SelectIngredient",-9);
        Assert.IsFalse((bool)Call(assembly,"TryPlaceSelectedIngredient"),"다른 슬롯이 예약한 마지막 패티를 중복 예약하지 않는다.");
        Assert.IsTrue((bool)Call(assembly,"TryUndoLastIngredient"));
        Assert.IsFalse((bool)Call(assembly,"TryUndoLastIngredient"));
        Assert.IsTrue((bool)Call(assembly,"SelectDraft",2));
        Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));
        Call(assembly,"SelectIngredient",-8); // 양상추
        Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));
        Assert.IsTrue((bool)Call(assembly,"SelectDraft",0));
        foreach(var button in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) {
            var frame=button.transform.Find("PixelFrame");
            if(frame!=null)Assert.IsNotNull(frame.GetComponent<CanvasRenderer>(),"버튼 배경 렌더러 누락");
        }
        Capture("ThreeSlots",1920,1080);Capture("ThreeSlotsSmall",960,540);
        var back = GameObject.Find("Go_To_Back_UI").GetComponent<Button>();
        back.onClick.Invoke();
        Assert.AreEqual(trayCount, tray.GetType().GetProperty("Count").GetValue(tray));
        Assert.AreEqual(kitchen.handle, SceneManager.GetActiveScene().handle);
        yield return null;
        Assert.IsNull(Object.FindFirstObjectByType(overlayType));
        Assert.IsTrue((bool)overlayType.GetMethod("TryOpen").Invoke(null, null));
        yield return null;
        assembly = Object.FindFirstObjectByType(assemblyType);
        Assert.AreEqual(2,assemblyType.GetProperty("LayerCount").GetValue(assembly));
        Assert.IsTrue((bool)Call(assembly, "TryPlaceSelectedIngredient"));
        var finish = GameObject.Find("Finish_Making_Burger_UI").GetComponent<Button>();
        finish.onClick.Invoke();
        Assert.AreEqual(trayCount - 1, tray.GetType().GetProperty("Count").GetValue(tray));
        Assert.IsNotNull(Call(inventory, "GetBurger", 0));
        yield return null;
        Assert.IsNotNull(Object.FindFirstObjectByType(overlayType),"완성 후에도 다음 햄버거를 조리할 수 있다.");
        assembly=Object.FindFirstObjectByType(assemblyType);
        Assert.AreEqual(0,assemblyType.GetProperty("SelectedDraft").GetValue(assembly));
        Assert.AreEqual(0,assemblyType.GetProperty("LayerCount").GetValue(assembly));
        finish.onClick.Invoke();
        Assert.IsNull(Call(inventory,"GetBurger",1),"같은 완료 입력으로 중복 저장하지 않는다.");
        Assert.AreEqual(trayCount-1,tray.GetType().GetProperty("Count").GetValue(tray));
        Assert.IsTrue((bool)Call(assembly,"SelectDraft",2));
        Assert.AreEqual(2,assemblyType.GetProperty("LayerCount").GetValue(assembly));
        finish.onClick.Invoke();yield return null;
        Assert.IsNotNull(Object.FindFirstObjectByType(overlayType),"다른 초안을 완성해도 계속 조리한다.");
        Assert.AreEqual(0,assemblyType.GetProperty("LayerCount").GetValue(assembly));
        var second=Call(inventory,"GetBurger",1);
        Assert.IsNotNull(second);Assert.AreEqual(0,second.GetType().GetProperty("PattyCount").GetValue(second));
        Assert.AreEqual(trayCount-1,tray.GetType().GetProperty("Count").GetValue(tray));
        Assert.AreEqual(kitchen.handle, SceneManager.GetActiveScene().handle);
        Assert.AreSame(grill, Object.FindFirstObjectByType(RuntimeType("GrillSystem")));
        GameObject.Find("Go_To_Back_UI").GetComponent<Button>().onClick.Invoke();
        yield return null;
        Assert.IsNull(Object.FindFirstObjectByType(overlayType));
        Assert.IsTrue(camera.enabled);
        Assert.IsFalse(flow.Session.IsPaused);
        yield return null;
        Call(pauseMenu, "OpenMenu");
        yield return null; yield return null;
        Assert.IsTrue(flow.IsSystemMenuOpen, "주방에서는 메뉴가 열린다.");
        Assert.IsTrue(((GameObject)pauseType.GetField("panel").GetValue(pauseMenu)).activeSelf);
        Call(pauseMenu, "ResumeGame");
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = previousSettings;
            Object.DestroyImmediate(testSettings);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator NumberKeysPreserveThreeBurgerLayoutsAndSaveOnlySelectedDraft()
    {
        yield return new EnterPlayMode();
        yield return VerifyThreeBurgerWorkspaces();
        yield return new ExitPlayMode();
    }

    private static IEnumerator OpenAssemblyWorkspace()
    {
        var flow = GameFlowController.EnsureExists();
        Assert.IsTrue(flow.ReturnToStageSelection());
        float selectionTimeout = Time.realtimeSinceStartup + 40;
        while (SceneManager.GetActiveScene().name != "Stage_Select" || flow.IsSwitchingScene)
        { Assert.Less(Time.realtimeSinceStartup, selectionTimeout); yield return null; }
        yield return TutorialTestActions.AcceptStageIntroduction();
        Assert.IsTrue(flow.TrySelectStage(1));
        float timeout = Time.realtimeSinceStartup + 40;
        while (SceneManager.GetActiveScene().name != "Kitchen" || flow.IsSwitchingScene || flow.Session.LoadingDepth > 0)
        {
            Assert.Less(Time.realtimeSinceStartup, timeout);
            yield return null;
        }
        while (!flow.CanAcceptActions) yield return null;
        yield return null;
        BurgerDraftWorkspace.Select(2);
        Assert.IsTrue((bool)RuntimeType("BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null, null));
        yield return null;
        yield return null;
        Assert.IsNotNull(Object.FindFirstObjectByType(RuntimeType("BurgerAssemblyController")));
    }

    private static object Read(object target, string name) => target.GetType().GetProperty(name).GetValue(target);
    private static void CompleteViaButton(Component assembly) => ((Button)Read(assembly,"TutorialFinishButton")).onClick.Invoke();
    private static void Press(Component assembly, Keyboard keyboard, Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        InputSystem.Update();
        assembly.SendMessage("Update");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.Update();
    }

    private static void Place(Component assembly, int ingredient)
    {
        Call(assembly, "SelectIngredient", ingredient - (int)Read(assembly, "SelectedIngredientIndex"));
        Assert.IsTrue((bool)Call(assembly, "TryPlaceSelectedIngredient"));
    }

    private sealed class DraftImage
    {
        public Vector3[] positions, scales;
        public Sprite[] sprites;
        public float height;
    }

    private static DraftImage Image(Component assembly)
    {
        var images = assembly.transform.Find("BurgerLayers").GetComponentsInChildren<SpriteRenderer>();
        Assert.AreEqual((int)Read(assembly, "LayerCount"), images.Length, "도마에는 현재 작업만 표시한다.");
        return new DraftImage {
            positions = images.Select(x => x.transform.position).ToArray(),
            scales = images.Select(x => x.transform.localScale).ToArray(),
            sprites = images.Select(x => x.sprite).ToArray(),
            height = (float)assembly.GetType().GetField("accumulatedHeight", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(assembly)
        };
    }

    private static IEnumerator WaitForLanding(Component assembly)
    {
        float deadline=Time.realtimeSinceStartup+2;
        while(assembly.GetComponentsInChildren(RuntimeType("IngredientLandingFeedback")).Length>0 && Time.realtimeSinceStartup<deadline)
            yield return null;
        Assert.AreEqual(0,assembly.GetComponentsInChildren(RuntimeType("IngredientLandingFeedback")).Length,"착지 후 최종 배치를 저장/복원해 비교한다.");
    }

    private static void AssertImage(Component assembly, DraftImage expected)
    {
        var actual = Image(assembly);
        CollectionAssert.AreEqual(expected.positions, actual.positions);
        CollectionAssert.AreEqual(expected.scales, actual.scales);
        CollectionAssert.AreEqual(expected.sprites, actual.sprites);
        Assert.AreEqual(expected.height, actual.height);
    }

    private static InputSettings ConfigureKeyboard(out InputSettings previous, out Keyboard keyboard)
    {
        previous = InputSystem.settings;
        var settings = Object.Instantiate(previous);
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = settings;
        keyboard = InputSystem.AddDevice<Keyboard>();
        InputSystem.EnableDevice(keyboard);
        keyboard.MakeCurrent();
        return settings;
    }

    private static IEnumerator VerifyThreeBurgerWorkspaces()
    {
        yield return OpenAssemblyWorkspace();
        var assembly = (Component)Object.FindFirstObjectByType(RuntimeType("BurgerAssemblyController"));
        var inventory = Object.FindFirstObjectByType(RuntimeType("KitchenPattyInventory"));
        var tray = RuntimeType("PattyTrayStock").GetProperty("Instance").GetValue(null);
        Assert.AreEqual(0, Read(assembly, "SelectedDraft"), "진입 시 첫 번째 작업을 선택한다.");
        Assert.IsFalse((bool)Read(assembly, "HasTutorialPlan"));
        for (int i = 0; i < 3; i++) Assert.IsTrue((bool)Call(inventory, "TryAddCookedPatty"));
        Call(inventory, "MoveAllCookedPattiesTo", tray);
        var settings = ConfigureKeyboard(out var previous, out var keyboard);
        try
        {
            int scene = SceneManager.GetActiveScene().handle;
            int[][] ingredients = { new[] { 9, 0, 4, 6, 9 }, new[] { 9, 0, 3, 5, 9 }, new[] { 1, 0, 8 } };
            var images = new DraftImage[3];
            var recipes = new BurgerIngredient[3][];
            Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3 };
            for (int slot = 0; slot < 3; slot++)
            {
                Press(assembly, keyboard, keys[slot]);
                Assert.AreEqual(slot, Read(assembly, "SelectedDraft"));
                foreach (int ingredient in ingredients[slot]) Place(assembly, ingredient);
                yield return WaitForLanding(assembly);
                images[slot] = Image(assembly);
                recipes[slot] = BurgerDraftWorkspace.Read(slot).ToArray();
                Assert.AreEqual(3, Read(tray, "Count"), "작업 중에는 패티를 차감하지 않는다.");
                yield return null;
            }
            Call(assembly, "SelectIngredient", -(int)Read(assembly, "SelectedIngredientIndex"));
            Assert.IsFalse((bool)Call(assembly, "TryPlaceSelectedIngredient"), "세 작업의 패티 예약 합계가 재고를 넘지 않는다.");
            Place(assembly, 2);
            yield return WaitForLanding(assembly);
            images[2] = Image(assembly);
            recipes[2] = BurgerDraftWorkspace.Read(2).ToArray();
            for (int repeat = 0; repeat < 3; repeat++)
                for (int slot = 0; slot < 3; slot++)
                {
                    Press(assembly, keyboard, keys[slot]);
                    AssertImage(assembly, images[slot]);
                    CollectionAssert.AreEqual(recipes[slot], BurgerDraftWorkspace.Read(slot));
                }
            Press(assembly, keyboard, Key.Digit1);
            CompleteViaButton(assembly);
            Assert.AreEqual(0, Read(assembly, "LayerCount"), "저장한 작업만 비우며 같은 입력으로 재료를 추가하지 않는다.");
            Assert.AreEqual(0, BurgerDraftWorkspace.Read(0).Count);
            Assert.AreEqual(2, Read(tray, "Count"));
            CollectionAssert.AreEqual(recipes[0], ((BurgerRecipe)Call(inventory, "GetBurger", 0)).Layers);
            GameObject.Find("Finish_Making_Burger_UI").GetComponent<Button>().onClick.Invoke();
            Assert.IsNull(Call(inventory, "GetBurger", 1), "완료 버튼이 이어서 호출돼도 중복 저장하지 않는다.");
            Assert.AreEqual(scene, SceneManager.GetActiveScene().handle);
            Assert.IsTrue(assembly.gameObject.activeInHierarchy);
            yield return null;
            Press(assembly, keyboard, Key.F);
            Assert.AreEqual(1, Read(assembly, "LayerCount"), "비워진 같은 번호에서 다음 햄버거를 시작한다.");
            Assert.AreEqual(1, Read(inventory, "Count"));
            Press(assembly, keyboard, Key.Numpad2);
            AssertImage(assembly, images[1]);
            CompleteViaButton(assembly);
            Assert.AreEqual(1, Read(tray, "Count"));
            CollectionAssert.AreEqual(recipes[1], ((BurgerRecipe)Call(inventory, "GetBurger", 1)).Layers);
            Press(assembly, keyboard, Key.Numpad3);
            AssertImage(assembly, images[2]);
            Call(assembly, "SelectIngredient", 9 - (int)Read(assembly, "SelectedIngredientIndex"));
            Press(assembly, keyboard, Key.F);
            Assert.AreEqual(recipes[2].Length + 1, Read(assembly, "LayerCount"), "윗번이 없으면 F는 재료만 추가한다.");
            var thirdRecipe = BurgerDraftWorkspace.Read(2).ToArray();
            CompleteViaButton(assembly);
            Assert.AreEqual(0, Read(tray, "Count"));
            CollectionAssert.AreEqual(thirdRecipe, ((BurgerRecipe)Call(inventory, "GetBurger", 2)).Layers);
            Assert.AreEqual(3, Read(inventory, "Count"));
            Assert.AreEqual(0, Read(assembly, "LayerCount"));
            Assert.AreNotEqual(((BurgerRecipe)Call(inventory, "GetBurger", 0)).Id, ((BurgerRecipe)Call(inventory, "GetBurger", 1)).Id);
            Press(assembly, keyboard, Key.Numpad1);
            Assert.AreEqual(1, Read(assembly, "LayerCount"), "다른 작업에서 새로 시작한 햄버거는 유지한다.");
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = previous;
            Object.DestroyImmediate(settings);
        }
    }

    [UnityTest]
    public IEnumerator TopBunSaveFailuresKeepDraftUntilInventoryAndStockAllowCommit()
    {
        yield return new EnterPlayMode();
        yield return VerifyTopBunSaveFailures();
        yield return new ExitPlayMode();
    }

    private static IEnumerator VerifyTopBunSaveFailures()
    {
        yield return OpenAssemblyWorkspace();
        var assembly = (Component)Object.FindFirstObjectByType(RuntimeType("BurgerAssemblyController"));
        var inventory = Object.FindFirstObjectByType(RuntimeType("KitchenPattyInventory"));
        var tray = RuntimeType("PattyTrayStock").GetProperty("Instance").GetValue(null);
        var settings = ConfigureKeyboard(out var previous, out var keyboard);
        try
        {
            for (int i = 0; i < 8; i++) Assert.IsTrue((bool)Call(inventory, "TryAddItem", FoodItem.ColaCan));
            Place(assembly, 1); Place(assembly, 9);
            var before = Image(assembly);
            for (int i = 0; i < 4; i++) CompleteViaButton(assembly);
            AssertImage(assembly, before);
            Assert.AreEqual(8, Read(inventory, "Count"));
            Assert.AreEqual(0, Read(tray, "Count"));
            Assert.IsTrue((bool)Call(inventory, "TryDiscardItem", 7));
            CompleteViaButton(assembly);
            Assert.AreEqual(0, Read(assembly, "LayerCount"));
            var burger = (BurgerRecipe)Call(inventory, "GetBurger", 7);
            CollectionAssert.AreEqual(new[] { BurgerIngredient.Lettuce, BurgerIngredient.TopBun }, burger.Layers);
            Assert.AreEqual(0, burger.PattyCount);
            Assert.AreEqual(0, Read(tray, "Count"));
            Assert.IsTrue((bool)Call(inventory, "TryDiscardItem", 0));
            Assert.IsTrue((bool)Call(inventory, "TryAddCookedPatty"));
            Call(inventory, "MoveAllCookedPattiesTo", tray);
            Press(assembly, keyboard, Key.Digit2);
            Place(assembly, 9); Place(assembly, 0); Place(assembly, 9);
            var reserved = Image(assembly);
            Assert.IsTrue((bool)Call(tray, "TryConsume", 1));
            CompleteViaButton(assembly);
            AssertImage(assembly, reserved);
            Assert.AreEqual(7, Read(inventory, "Count"));
            Assert.IsTrue((bool)Call(inventory, "TryAddCookedPatty"));
            Call(inventory, "MoveAllCookedPattiesTo", tray);
            CompleteViaButton(assembly);
            Assert.AreEqual(0, Read(assembly, "LayerCount"));
            Assert.AreEqual(0, Read(tray, "Count"));
            Assert.AreEqual(1, ((BurgerRecipe)Call(inventory, "GetBurger", 7)).PattyCount);
            Assert.AreEqual(8, Read(inventory, "Count"));
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = previous;
            Object.DestroyImmediate(settings);
        }
    }

    [UnityTest]
    public IEnumerator OpenOrderRequestsAllowAssemblyAndKeepUIClicksBlocked()
    {
        yield return new EnterPlayMode();
        yield return VerifyAssemblyWithOrderRequests();
        yield return new ExitPlayMode();
    }

    private static Vector2 UIPosition(RectTransform rect)
    {
        Canvas.ForceUpdateCanvases();
        var canvas = rect.GetComponentInParent<Canvas>();
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        return RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
    }

    private static bool PointerBlocked(Component assembly, Vector2 position) => (bool)assembly.GetType()
        .GetMethod("IsPointerOverUI", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(assembly, new object[] { position });

    private static IEnumerator ClickOrderButton(Mouse mouse, Component assembly, Button button)
    {
        Assert.IsTrue(button.IsInteractable());
        Vector2 position = UIPosition((RectTransform)button.transform);
        Assert.IsTrue(PointerBlocked(assembly, position), "주문 버튼의 실제 화면 영역은 재료 클릭에서 제외한다.");
        var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        var events = UnityEngine.EventSystems.EventSystem.current;
        events.RaycastAll(new UnityEngine.EventSystems.PointerEventData(events) { position = position }, hits);
        Assert.AreSame(button, hits[0].gameObject.GetComponentInParent<Button>());
        foreach (ushort buttons in new ushort[] { 0, 1, 0 })
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position, buttons = buttons });
            InputSystem.Update();
            events.currentInputModule.Process();
            yield return null;
        }
    }

    private static IEnumerator VerifyAssemblyWithOrderRequests()
    {
        var loading = SceneManager.LoadSceneAsync("Stage1_Start");
        while (!loading.isDone) yield return null;
        var flow = GameFlowController.EnsureExists();
        float deadline = Time.realtimeSinceStartup + 40;
        while (SceneManager.GetActiveScene().name != "Kitchen" || !flow.CanAcceptActions ||
            CookAndRun.Delivery.Stage1Run.Instance == null || CookAndRun.Delivery.Stage1Run.Instance.hud == null)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline);
            yield return null;
        }
        yield return null;
        if (CookAndRun.Delivery.Stage1HUD.OpeningOrderPending)
        {
            while (!CookAndRun.Delivery.Stage1HUD.OpeningOrderReady)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline);
                yield return null;
            }
            CookAndRun.Delivery.Stage1Run.Instance.hud.orders.onClick.Invoke();
            CookAndRun.Delivery.Stage1Run.Instance.hud.CloseOrders();
            yield return null;
        }
        Assert.IsTrue((bool)RuntimeType("BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null, null));
        yield return null;
        yield return null;
        var assembly = (Component)Object.FindFirstObjectByType(RuntimeType("BurgerAssemblyController"));
        var inventory = Object.FindFirstObjectByType(RuntimeType("KitchenPattyInventory"));
        var tray = RuntimeType("PattyTrayStock").GetProperty("Instance").GetValue(null);
        var hud = CookAndRun.Delivery.Stage1Run.Instance.hud;
        var settings = ConfigureKeyboard(out var previous, out var keyboard);
        var previousMouse = Mouse.current;
        var mouse = InputSystem.AddDevice<Mouse>();
        InputSystem.EnableDevice(mouse); mouse.MakeCurrent();
        try
        {
            for (int i = 0; i < 2; i++) Assert.IsTrue((bool)Call(inventory, "TryAddCookedPatty"));
            Call(inventory, "MoveAllCookedPattiesTo", tray);
            hud.OpenOrders();
            yield return null;
            Assert.IsTrue(hud.ordersPanel.activeInHierarchy);
            Assert.IsTrue(GameFlowController.Instance.CanAcceptActions);
            Press(assembly, keyboard, Key.F);
            Assert.AreEqual(1, Read(assembly, "LayerCount"), "주문창이 열려 있어도 F로 재료를 추가한다.");
            Press(assembly, keyboard, Key.D);
            Assert.AreEqual(0, Read(assembly, "SelectedIngredientIndex"));
            Press(assembly, keyboard, Key.F);
            Assert.AreEqual(2, Read(assembly, "LayerCount"));
            Press(assembly, keyboard, Key.A);
            Assert.AreEqual(9, Read(assembly, "SelectedIngredientIndex"));
            Press(assembly, keyboard, Key.RightArrow);
            Assert.AreEqual(0, Read(assembly, "SelectedIngredientIndex"));
            Press(assembly, keyboard, Key.LeftArrow);
            Assert.AreEqual(9, Read(assembly, "SelectedIngredientIndex"));
            Press(assembly, keyboard, Key.Digit2); Press(assembly, keyboard, Key.F);
            Assert.AreEqual(1, Read(assembly, "SelectedDraft"));
            Assert.AreEqual(1, Read(assembly, "LayerCount"));
            Press(assembly, keyboard, Key.Digit3); Press(assembly, keyboard, Key.F);
            Assert.AreEqual(2, Read(assembly, "SelectedDraft"));
            Press(assembly, keyboard, Key.Digit1);
            Assert.AreEqual(2, Read(assembly, "LayerCount"));
            Press(assembly, keyboard, Key.F); CompleteViaButton(assembly);
            Assert.AreEqual(0, Read(assembly, "LayerCount"));
            Assert.AreEqual(1, Read(tray, "Count"));
            Assert.AreEqual(1, ((BurgerRecipe)Call(inventory, "GetBurger", 0)).PattyCount);
            Assert.AreEqual(1, BurgerDraftWorkspace.Read(1).Count);
            Assert.AreEqual(1, BurgerDraftWorkspace.Read(2).Count);
            Assert.IsTrue(hud.ordersPanel.activeInHierarchy, "저장 후에도 보고 있던 주문창과 조립 화면을 유지한다.");
            Assert.IsTrue(PointerBlocked(assembly, UIPosition((RectTransform)hud.ordersPanel.transform)), "주문창 배경도 뒤쪽 재료 클릭을 차단한다.");
            var point = (Vector3)assembly.GetType().GetMethod("MapPoint", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(assembly, new object[] { new Vector2(350, 480) });
            Assert.IsFalse(PointerBlocked(assembly, Camera.main.WorldToScreenPoint(point)), "창 밖의 양상추 통은 기존 클릭 경로를 유지한다.");
            int selected = (int)Read(assembly, "SelectedIngredientIndex");
            yield return ClickOrderButton(mouse, assembly, hud.ordersClose);
            Assert.IsFalse(hud.ordersPanel.activeSelf);
            Assert.AreEqual(0, Read(assembly, "LayerCount"));
            Assert.AreEqual(selected, Read(assembly, "SelectedIngredientIndex"));
            yield return ClickOrderButton(mouse, assembly, hud.orders);
            Assert.IsTrue(hud.ordersPanel.activeSelf);
            Assert.AreEqual(0, Read(assembly, "LayerCount"));
            Assert.AreEqual(selected, Read(assembly, "SelectedIngredientIndex"));
            Press(assembly, keyboard, Key.F);
            Assert.AreEqual(1, Read(assembly, "LayerCount"));
            yield return OrderPanelReadabilityTests.CheckAllTabs(hud,assembly);
            Time.timeScale = 0;
            Assert.IsFalse((bool)Call(assembly, "SelectDraft", 1));
            Assert.IsFalse((bool)Call(assembly, "TryPlaceSelectedIngredient"));
            Assert.IsFalse((bool)Call(assembly, "TryCompleteBurger"));
            Time.timeScale = 1;
            int token = GameplayLoadingBridge.Begin();
            try
            {
                Assert.IsFalse((bool)Call(assembly, "SelectDraft", 1));
                Assert.IsFalse((bool)Call(assembly, "TryPlaceSelectedIngredient"));
                Assert.IsFalse((bool)Call(assembly, "TryCompleteBurger"));
            }
            finally { GameplayLoadingBridge.End(token); }
            Assert.AreEqual(1, Read(assembly, "LayerCount"));
            Assert.AreEqual(1, Read(tray, "Count"));
            Assert.AreEqual(1, Read(inventory, "Count"));
        }
        finally
        {
            Time.timeScale = 1;
            InputSystem.RemoveDevice(mouse);
            if (previousMouse != null && previousMouse.added) previousMouse.MakeCurrent();
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = previous;
            Object.DestroyImmediate(settings);
        }
    }
}
