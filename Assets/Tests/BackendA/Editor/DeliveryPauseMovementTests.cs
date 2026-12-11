using System;
using System.Collections;
using System.Linq;
using System.Reflection;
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

public sealed class DeliveryPauseMovementTests
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
    static object Read(object target, string name) => target.GetType().GetField(name, Flags).GetValue(target);
    static void Call(object target, string name) => target.GetType().GetMethod(name, Flags).Invoke(target, null);
    [SetUp] public void Save() => TutorialTestActions.BeginSavedProfile(nameof(DeliveryPauseMovementTests));
    [TearDown] public void Restore() => TutorialTestActions.EndSavedProfile(nameof(DeliveryPauseMovementTests));
    [UnityTearDown] public IEnumerator Leave() { if (Application.isPlaying) yield return new ExitPlayMode(); }

    [Test]
    public void NormalClothingUsesExactlyTheFinalRunGeometry()
    {
        var geometry=Resources.Load<Texture2D>("Stage5/ProtagonistRunV3");
        var clothing=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Player/Player_Sprite_run0.png");
        var final=CookAndRun.Delivery.CourierRunFrames.Build(geometry,geometry,1,0,"Final");
        var normal=CookAndRun.Delivery.CourierRunFrames.Build(geometry,clothing,1,0,"Normal");
        try
        {
            Assert.IsNotNull(final);Assert.IsNotNull(normal);Assert.AreEqual(6,normal.Length);
            for(int i=0;i<6;i++)
            {
                Assert.AreEqual(final[i].rect,normal[i].rect);
                Assert.AreEqual(final[i].pivot,normal[i].pivot);
                Assert.AreEqual(final[i].pixelsPerUnit,normal[i].pixelsPerUnit);
                Assert.AreSame(clothing,normal[i].texture);
                Assert.AreEqual(normal[0].pixelsPerUnit,normal[i].pixelsPerUnit,"컷마다 키를 늘이거나 줄이지 않는다");
            }
        }
        finally
        {
            if(final!=null)foreach(var frame in final)if(frame!=null)Object.DestroyImmediate(frame);
            if(normal!=null)foreach(var frame in normal)if(frame!=null)Object.DestroyImmediate(frame);
        }
    }

    [Test]
    public void RunFramesUseFinalStageForwardOrderAndStride()
    {
        // 결승은 FloorToInt(distance / 5 * 6)으로 0→5 정순 재생한다. 같은 자세의 일반 의상도 동일하게 재생한다.
        var frameTime = Runtime("PlayerMovement").GetMethod("RunFrameTime", BindingFlags.Static | BindingFlags.Public);
        Assert.IsNotNull(frameTime);
        Assert.AreEqual(0f, (float)frameTime.Invoke(null, new object[] { 0f }), 1e-6f, "정지 상태는 0이다.");
        var shown = Enumerable.Range(0, 6).Select(i => Mathf.FloorToInt((float)frameTime.Invoke(null, new object[] { (i + .5f) / 6f }) * 6f)).ToArray();
        CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5 }, shown);
        foreach(float distance in new[]{0f,.2f,1f,2.6f,4.9f,5f,8.2f,10.3f})
        {
            int frame=Mathf.FloorToInt((float)frameTime.Invoke(null,new object[]{distance/5f})*6f);
            Assert.AreEqual(Mathf.FloorToInt(distance/5f*6f)%6,frame,"결승과 같은 이동 거리당 프레임");
        }
        // 튜토리얼 배달도 2번 배달과 같은 걷기/달리기 속도를 쓰므로 다리 속도도 같다.
        Assert.AreEqual(new Vector2(5f, 7f), GameplayLoadingBridge.GameplayMovementSpeeds("Tutorial_delivery"));
        Assert.AreEqual(GameplayLoadingBridge.GameplayMovementSpeeds("Stage2_Delivery"), GameplayLoadingBridge.GameplayMovementSpeeds("Tutorial_delivery"));
    }

    [UnityTest]
    public IEnumerator EveryDeliveryUsesKitchenSpeedsAndExistingEscapeMenu()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        var previousBackground = InputSystem.settings.backgroundBehavior;
        var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        InputSystem.EnableDevice(keyboard); keyboard.MakeCurrent();
        var flow = GameFlowController.EnsureExists();
        Assert.IsTrue(flow.StartStage1Session(0));
        var menu = Object.FindFirstObjectByType(Runtime("CookAndRun.Presentation.GlobalPauseMenu"));
        Assert.IsNotNull(menu);
        try
        {
            foreach (var name in new[] { "Tutorial_delivery", "Stage1_Delivery", "Stage2_Delivery", "Stage3_Delivery", "Stage4_Delivery", "Stage5_Delivery", "Stage1_Delivery_Practice", "Stage3_Delivery_Practice" })
            {
                var scene = SceneManager.CreateScene(name);
                SceneManager.SetActiveScene(scene);
                var cameraObject = new GameObject("MovementCamera");
                cameraObject.tag = "MainCamera";
                var view = cameraObject.AddComponent<Camera>(); view.orthographic = true;
                view.transform.position = new Vector3(0, 0, -10);
                view.orthographicSize = name == "Tutorial_delivery" ? 3.15f : name == "Stage2_Delivery" ? 5.4f : 3f;
                var player = new GameObject("MovementProbe");
                player.SetActive(false);
                var body = player.AddComponent<Rigidbody2D>(); body.gravityScale = 0;
                var movement = player.AddComponent(Runtime("PlayerMovement"));
                movement.GetType().GetField("walkSpeed").SetValue(movement, 99f);
                movement.GetType().GetField("runSpeed").SetValue(movement, 99f);
                movement.GetType().GetField("allowRunning").SetValue(movement, false);
                player.SetActive(true);
                // 튜토리얼 배달도 2번 배달과 같은 걷기/달리기 속도를 쓴다.
                var expected = new Vector2(5f, 7f);
                Assert.AreEqual(expected.x, Read(movement, "walkSpeed"), name);
                Assert.AreEqual(expected.y, Read(movement, "runSpeed"), name);
                Assert.IsTrue((bool)Read(movement, "allowRunning"), name);
                // 직렬화 숫자가 아니라 실제 물리 속도를 화면 좌표로 투영하여 주방과 비교한다.
                foreach (float aspect in new[] { 16f / 9f, 4f / 3f, 21f / 9f })
                {
                    view.aspect = aspect;
                    float kitchenSize = 5.1f * Mathf.Max(1f, (16f / 9f) / aspect);
                    foreach (float speed in new[] { expected.x, expected.y })
                    {
                        movement.GetType().GetField("moveX", Flags).SetValue(movement, 1f);
                        movement.GetType().GetField("currentSpeed", Flags).SetValue(movement, speed);
                        Call(movement, "FixedUpdate");
                        float screenDistance = view.WorldToViewportPoint(Vector3.right * body.linearVelocity.x).x - view.WorldToViewportPoint(Vector3.zero).x;
                        Assert.That(screenDistance, Is.EqualTo(speed / (2f * kitchenSize * aspect)).Within(.00001f), name);
                    }
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape)); InputSystem.Update();
                Assert.IsTrue(keyboard.escapeKey.wasPressedThisFrame, "ESC input: " + name);
                Assert.IsTrue(GameplayLoadingBridge.CanOpenSystemMenu, "Menu gate: " + name);
                Call(menu, "Update");
                Assert.IsTrue(flow.IsSystemMenuOpen, name);
                Assert.IsTrue(flow.PauseShortcutConsumedThisFrame, name);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                yield return null; yield return null;
                Assert.IsTrue(((GameObject)Read(menu, "panel")).activeSelf, name);
                Assert.AreEqual(0f, Time.timeScale, name);
                body.linearVelocity = Vector2.right * 20;
                Call(movement, "FixedUpdate");
                Assert.AreEqual(0f, body.linearVelocity.x, name);
                var choices = (GameObject)Read(menu, "choices");
                choices.transform.Find("PauseChoice3").GetComponent<Button>().onClick.Invoke();
                var settingsPanel = (GameObject)Read(menu, "settingsPanel");
                Assert.IsTrue(settingsPanel.activeInHierarchy, name);
                Assert.IsTrue(settingsPanel.transform.Find("SoundSettings").gameObject.activeInHierarchy, name);
                var controlsTab = settingsPanel.transform.Find("ControlsTab").GetComponent<Button>();
                Assert.IsTrue(controlsTab.gameObject.activeInHierarchy && controlsTab.interactable, name);
                controlsTab.onClick.Invoke();
                Assert.IsTrue(settingsPanel.transform.Find("ControlSettings/ResetControls").gameObject.activeInHierarchy, name);
                var soundTab = settingsPanel.transform.Find("SoundTab").GetComponent<Button>();
                soundTab.onClick.Invoke();
                Assert.IsTrue(settingsPanel.transform.Find("SoundSettings").gameObject.activeInHierarchy, name);
                settingsPanel.transform.Find("BackToPause").GetComponent<Button>().onClick.Invoke();
                choices.transform.Find("PauseChoice0").GetComponent<Button>().onClick.Invoke();
                Assert.IsFalse(flow.IsSystemMenuOpen, name);
                Assert.AreEqual(1f, Time.timeScale, name);
                Object.Destroy(player);
                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }
        finally {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
        }
        yield return new ExitPlayMode();
    }
}
