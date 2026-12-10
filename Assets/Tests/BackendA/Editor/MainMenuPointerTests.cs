using System;
using System.Collections;
using System.Linq;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class MainMenuPointerTests
{
    [UnityTest]
    public IEnumerator MouseClicksOpenRulesSettingsAndKitchenInBothMenus()
    {
        yield return new EnterPlayMode();
        yield return Journey();
        yield return new ExitPlayMode();
    }

    static IEnumerator Journey()
    {
        Application.runInBackground = true;
        var settings = InputSystem.settings;
        var previousBackground = settings.backgroundBehavior;
        var previousEditorInput = settings.editorInputBehaviorInPlayMode;
        var previousMouse = Mouse.current;
        var originalDevices = InputSystem.devices.ToArray();
        var mouse = InputSystem.AddDevice<Mouse>();
        var originalLoader = GameplayLoadingBridge.SceneLoader;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        GameplayLoadingBridge.SceneLoader = DirectLoad;
        InputSystem.EnableDevice(mouse);
        mouse.MakeCurrent();
        try
        {
            foreach (string menu in new[] { "MainPlay", "MainMenuScene" })
            {
                yield return DirectLoad(menu); yield return null;
                Assert.IsNotNull(EventSystem.current);
                Assert.IsInstanceOf<InputSystemUIInputModule>(EventSystem.current.currentInputModule);
                foreach (var button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                    Assert.AreSame(button, HitButton(button), "버튼의 실제 포인터 경로: " + button.name);

                yield return Click(mouse, GameObject.Find("HelpButton").GetComponent<Button>());
                Assert.IsNotNull(GameObject.Find("gamerule"), "도움말 버튼의 포인터 클릭으로 기존 안내 창이 열린다.");
                var close = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                    .Single(b => b.onClick.GetPersistentEventCount() > 0 && b.onClick.GetPersistentMethodName(0) == "CloseGameRule");
                yield return Click(mouse, close);
                Assert.IsNull(GameObject.Find("gamerule"));

                yield return Click(mouse, GameObject.Find("SettingButton").GetComponent<Button>());
                Assert.AreEqual(menu, SceneManager.GetActiveScene().name);
                var settingsBack = GameObject.Find("BackToPause").GetComponent<Button>();
                yield return Click(mouse, settingsBack);
                Assert.IsFalse(GameplayLoadingBridge.IsSystemMenuOpen);
                yield return Click(mouse, GameObject.Find("StartButton").GetComponent<Button>());
                if (GameplayLoadingBridge.HasBusinessRun)
                    yield return Click(mouse, GameObject.Find("StartGameChoices/Choices/Continue").GetComponent<Button>());
                else
                {
                    var fresh = GameObject.Find("StartGameChoices/Choices/Fresh").GetComponent<Button>();
                    yield return Click(mouse, fresh);
                    GameObject.Find("StartGameChoices/Choices/PlayerName").GetComponent<InputField>().text = "버거 셰프";
                    yield return Click(mouse, fresh);
                }
                yield return Ready("Kitchen");
                Assert.IsTrue(GameFlowController.EnsureExists().TutorialMode);
                GameFlowController.EnsureExists().ReturnToMenu();
                yield return Ready(menu);
            }
        }
        finally
        {
            // 입력 설정 객체를 복제/파괴하지 않는다. 실제 장치는 그대로 두고 테스트용 마우스만 제거한다.
            settings.backgroundBehavior = previousBackground;
            settings.editorInputBehaviorInPlayMode = previousEditorInput;
            if (mouse.added) InputSystem.RemoveDevice(mouse);
            if (previousMouse != null && previousMouse.added) previousMouse.MakeCurrent();
            GameplayLoadingBridge.SceneLoader = originalLoader;
        }
        foreach (var device in originalDevices) Assert.IsTrue(device.added, "실제 입력 장치를 테스트가 제거하지 않는다.");
    }

    static Vector2 Position(Button button)
    {
        Canvas.ForceUpdateCanvases();
        var canvas = button.GetComponentInParent<Canvas>();
        var rect = (RectTransform)button.transform;
        return RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, rect.TransformPoint(rect.rect.center));
    }
    static Button HitButton(Button button)
    {
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = Position(button) }, hits);
        return hits.Count == 0 ? null : hits[0].gameObject.GetComponentInParent<Button>();
    }
    static IEnumerator Click(Mouse mouse, Button button)
    {
        Assert.IsTrue(button.IsInteractable());
        Assert.AreSame(button, HitButton(button));
        Vector2 position = Position(button);
        foreach (ushort buttons in new ushort[] { 0, 1, 0 })
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position, buttons = buttons });
            InputSystem.Update();
            Assert.IsTrue(mouse.enabled);
            Assert.AreEqual(buttons == 1, mouse.leftButton.isPressed);
            EventSystem.current.currentInputModule.Process();
            yield return null;
        }
    }
    static IEnumerator DirectLoad(string scene)
    {
        var operation = SceneManager.LoadSceneAsync(scene);
        while (!operation.isDone) yield return null;
    }
    static IEnumerator Ready(string scene)
    {
        float deadline = Time.realtimeSinceStartup + 35;
        while ((SceneManager.GetActiveScene().name != scene || GameFlowController.EnsureExists().IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive) && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
        Assert.IsFalse(GameFlowController.EnsureExists().IsSwitchingScene);
        yield return null;
    }
}
