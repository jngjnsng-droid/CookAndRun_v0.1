using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Progression;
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
        Assert.IsTrue((bool)assemblyType.GetMethod("CanUseInput", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(assembly, null),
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
}
