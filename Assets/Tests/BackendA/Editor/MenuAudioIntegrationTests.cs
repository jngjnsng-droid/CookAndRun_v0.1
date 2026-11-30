using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Audio;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class MenuAudioIntegrationTests
{
    const string Scope = nameof(MenuAudioIntegrationTests);
    const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    [SetUp] public void SaveProfile()
    {
        TutorialTestActions.BeginSavedProfile(Scope);
        UnityEditor.SessionState.SetFloat(Scope + ".MusicVolume", GamePreferences.Volume("Music"));
        UnityEditor.SessionState.SetBool(Scope + ".MusicMuted", GamePreferences.Muted("Music"));
    }

    [TearDown] public void RestoreProfile()
    {
        GamePreferences.SetVolume("Music", UnityEditor.SessionState.GetFloat(Scope + ".MusicVolume", 1f));
        GamePreferences.SetMuted("Music", UnityEditor.SessionState.GetBool(Scope + ".MusicMuted", false));
        TutorialTestActions.EndSavedProfile(Scope);
    }
    [UnityTearDown] public IEnumerator LeavePlayMode()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    static int PlayedFrame(SoundCue cue)
    {
        var audio = Object.FindFirstObjectByType<GameAudio>();
        Assert.IsNotNull(audio, SceneManager.GetActiveScene().name);
        var frames = (int[])typeof(GameAudio).GetField("playedFrames", PrivateInstance).GetValue(audio);
        return frames[(int)cue];
    }

    static IEnumerator Load(string scene)
    {
        var operation = SceneManager.LoadSceneAsync(scene);
        while (!operation.isDone) yield return null;
        Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
        yield return null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator MainMenuPointerEntryDoesNotRepeatAndClickStillPlays()
    {
        yield return new EnterPlayMode();
        yield return Load("MainPlay");
        yield return WithMouse(CheckHover);
        yield return new ExitPlayMode();
    }

    static IEnumerator CheckHover(Mouse mouse)
    {
        var start = FindControl<Button>("StartButton");
        var settings = FindControl<Button>("SettingButton");
        Assert.NotNull(start.GetComponent<ButtonSound>());
        yield return Point(mouse, new Vector2(-20, -20));
        int before = PlayedFrame(SoundCue.MainMenuHover);
        yield return Point(mouse, ScreenPoint(start.transform));
        int first = PlayedFrame(SoundCue.MainMenuHover);
        Assert.Greater(first, before);
        yield return Point(mouse, ScreenPoint(start.transform));
        Assert.AreEqual(first, PlayedFrame(SoundCue.MainMenuHover));

        yield return Point(mouse, ScreenPoint(settings.transform));
        int second = PlayedFrame(SoundCue.MainMenuHover);
        Assert.Greater(second, first);
        start.interactable = false;
        yield return Point(mouse, ScreenPoint(start.transform));
        Assert.AreEqual(second, PlayedFrame(SoundCue.MainMenuHover));

        yield return Point(mouse, ScreenPoint(settings.transform));
        Assert.Greater(PlayedFrame(SoundCue.MainMenuHover), second);
        int click = PlayedFrame(SoundCue.Click);
        yield return Point(mouse, ScreenPoint(start.transform));
        start.interactable = true;
        yield return Point(mouse, ScreenPoint(start.transform), 1);
        yield return Point(mouse, ScreenPoint(start.transform));
        Assert.Greater(PlayedFrame(SoundCue.Click), click);
    }

    [UnityTest]
    public IEnumerator EffectsSliderPreviewsOnReleaseAtNewVolumeAndSkipsZero()
    {
        yield return new EnterPlayMode();
        yield return Load("MainPlay");
        float previous = GamePreferences.Volume("Effects");
        bool muted = GamePreferences.Muted("Effects");
        float master = GamePreferences.Volume("Master");
        bool masterMuted = GamePreferences.Muted("Master");
        try
        {
            GamePreferences.SetMuted("Effects", false);
            GamePreferences.SetMuted("Master", false);
            GamePreferences.SetVolume("Master", 1f);
            GamePreferences.SetVolume("Effects", .8f);
            FindControl<Button>("SettingButton").onClick.Invoke();
            yield return null;
            yield return WithMouse(CheckEffectsSlider);
        }
        finally
        {
            GamePreferences.SetVolume("Effects", previous);
            GamePreferences.SetMuted("Effects", muted);
            GamePreferences.SetVolume("Master", master);
            GamePreferences.SetMuted("Master", masterMuted);
        }
        yield return new ExitPlayMode();
    }

    static IEnumerator CheckEffectsSlider(Mouse mouse)
    {
        var slider = FindControl<Slider>("EffectsVolume");
        var area = (RectTransform)slider.handleRect.parent;
        Vector2 middle = ScreenPoint(area, .4f);
        int before = PlayedFrame(SoundCue.EffectsVolumePreview);
        yield return Point(mouse, ScreenPoint(slider.handleRect), 1);
        yield return Point(mouse, middle, 1);
        Assert.That(GamePreferences.Volume("Effects"), Is.InRange(.36f, .44f));
        Assert.AreEqual(before, PlayedFrame(SoundCue.EffectsVolumePreview), "드래그 중에는 조용해야 한다.");
        yield return Point(mouse, middle);
        int after = PlayedFrame(SoundCue.EffectsVolumePreview);
        Assert.Greater(after, before);
        var manager = Object.FindFirstObjectByType<GameAudio>();
        var source = (AudioSource)typeof(GameAudio).GetField("ui", PrivateInstance).GetValue(manager);
        Assert.AreEqual("Effects", source.outputAudioMixerGroup.name);
        var mixer = Resources.Load<AudioMixer>("Audio/SettingsAudio");
        Assert.IsTrue(mixer.GetFloat("EffectsVolume", out float db));
        Assert.AreEqual(20f * Mathf.Log10(GamePreferences.Volume("Effects")), db, .01f);
        yield return Point(mouse, middle);
        Assert.AreEqual(after, PlayedFrame(SoundCue.EffectsVolumePreview));

        // 트랙을 클릭하면 pointer-down 핸들러 호출 전에도 uGUI 값이 바뀐다.
        Vector2 track = ScreenPoint(area, .65f);
        yield return Point(mouse, track, 1);
        Assert.That(GamePreferences.Volume("Effects"), Is.InRange(.61f, .69f));
        Assert.AreEqual(after, PlayedFrame(SoundCue.EffectsVolumePreview));
        yield return Point(mouse, track);
        int trackRelease = PlayedFrame(SoundCue.EffectsVolumePreview);
        Assert.Greater(trackRelease, after);

        Vector2 farLeft = ScreenPoint(area, -.06f);
        yield return Point(mouse, ScreenPoint(slider.handleRect), 1);
        yield return Point(mouse, farLeft, 1);
        yield return Point(mouse, farLeft);
        Assert.AreEqual(0f, GamePreferences.Volume("Effects"));
        Assert.AreEqual(trackRelease, PlayedFrame(SoundCue.EffectsVolumePreview));
        Assert.IsTrue(mixer.GetFloat("EffectsVolume", out db));
        Assert.AreEqual(-80f, db, .01f);
    }

    [UnityTest]
    public IEnumerator StorePurchaseSoundFollowsAcceptedTransactionsOnly()
    {
        new PlayerProgressStore().Save(StoreAudioTestBudget(), 0, new Dictionary<string, int>());
        yield return new EnterPlayMode();
        const string machine = ProgressionSettings.AutoPattyMachineId;
        const string upgrade = ProgressionSettings.SpatulaId;

        yield return Load("Store");
        var flow = GameFlowController.EnsureExists();
        float readyBy = Time.realtimeSinceStartup + 15f;
        while ((GameplayLoadingBridge.IsLoading || flow.Session.State == SessionState.Ready) &&
               Time.realtimeSinceStartup < readyBy) yield return null;
        Assert.AreEqual(SessionState.Shop, flow.Session.State);
        Assert.AreEqual(StoreAudioTestBudget(), flow.Session.Wallet);
        var machineButton = FindPurchaseButton(machine);
        Assert.IsTrue(machineButton.IsInteractable());

        var offer = GameplayLoadingBridge.ShopOffers.Single(item => item != null && item.id == machine);
        int originalPrice = offer.price;
        int before = PlayedFrame(SoundCue.PurchaseSuccess);
        try
        {
            // 화면이 열린 뒤 테스트 중인 상품의 가격만 올려 실제 잔액 거절까지 통과시키고 즉시 복원한다.
            offer.price = checked((int)flow.Session.Wallet + 1);
            machineButton.onClick.Invoke();
            Assert.IsFalse(machineButton.IsInteractable());
            Assert.AreEqual(0, flow.Session.GetPurchaseLevel(machine));
            Assert.AreEqual(before, PlayedFrame(SoundCue.PurchaseSuccess));
        }
        finally { offer.price = originalPrice; }
        yield return Load("Store");
        machineButton = FindPurchaseButton(machine);
        var upgradeButton = FindPurchaseButton(upgrade);
        Assert.IsTrue(machineButton.IsInteractable());
        machineButton.onClick.Invoke();
        Assert.AreEqual(1, flow.Session.GetPurchaseLevel(machine));
        int success = PlayedFrame(SoundCue.PurchaseSuccess);
        Assert.AreEqual(Time.frameCount, success);
        Assert.AreNotEqual(Time.frameCount, PlayedFrame(SoundCue.Packed));
        yield return null;
        machineButton.onClick.Invoke();
        Assert.AreEqual(success, PlayedFrame(SoundCue.PurchaseSuccess), "두 번째 구매는 완료음이 없어야 한다.");
        for (int level = 1; level <= ProgressionSettings.MaxUpgradeLevel; level++)
        {
            yield return null;
            upgradeButton.onClick.Invoke();
            Assert.AreEqual(level, flow.Session.GetPurchaseLevel(upgrade));
            Assert.AreEqual(Time.frameCount, PlayedFrame(SoundCue.PurchaseSuccess));
        }
        int last = PlayedFrame(SoundCue.PurchaseSuccess);
        yield return null;
        Assert.IsFalse(upgradeButton.IsInteractable());
        upgradeButton.onClick.Invoke();
        Assert.AreEqual(last, PlayedFrame(SoundCue.PurchaseSuccess));
        Assert.AreEqual(0, flow.Session.Wallet);
        yield return new ExitPlayMode();
    }

    static int StoreAudioTestBudget()
    {
        var catalog = Resources.Load<ProgressionSettings>("ProgressionSettings");
        var machine = catalog.shopItems.Single(item => item.id == ProgressionSettings.AutoPattyMachineId);
        var upgrade = catalog.shopItems.Single(item => item.id == ProgressionSettings.SpatulaId);
        return machine.GetNextPrice(0).Value + Enumerable.Range(0, upgrade.maxLevel)
            .Sum(level => upgrade.GetNextPrice(level).Value);
    }

    static Button FindPurchaseButton(string id)
    {
        var store = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .Single(script => script != null && script.GetType().FullName == "CookAndRun.Presentation.StoreScreen");
        var products = (Array)store.GetType().GetField("products").GetValue(store);
        var product = products.Cast<object>().Single(item => (string)item.GetType().GetField("id").GetValue(item) == id);
        return (Button)product.GetType().GetField("buy").GetValue(product);
    }

    static IEnumerator WithMouse(Func<Mouse, IEnumerator> check)
    {
        Application.runInBackground = true;
        var settings = InputSystem.settings;
        var oldBackground = settings.backgroundBehavior;
        var oldEditor = settings.editorInputBehaviorInPlayMode;
        var oldMouse = Mouse.current;
        var mouse = InputSystem.AddDevice<Mouse>();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.EnableDevice(mouse);
        mouse.MakeCurrent();
        try { yield return check(mouse); }
        finally
        {
            settings.backgroundBehavior = oldBackground;
            settings.editorInputBehaviorInPlayMode = oldEditor;
            InputSystem.RemoveDevice(mouse);
            if (oldMouse != null && oldMouse.added) oldMouse.MakeCurrent();
        }
    }

    static IEnumerator Point(Mouse mouse, Vector2 position, ushort buttons = 0)
    {
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position, buttons = buttons });
        InputSystem.Update();
        EventSystem.current.currentInputModule.Process();
        yield return null;
    }

    static T FindControl<T>(string name) where T : Component
    {
        var control = GameObject.Find(name);
        Assert.IsNotNull(control, $"{SceneManager.GetActiveScene().name}: {name}");
        var component = control.GetComponent<T>();
        Assert.IsNotNull(component);
        return component;
    }

    static Vector2 ScreenPoint(Transform control, float fraction = .5f)
    {
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)control;
        var canvas = control.GetComponentInParent<Canvas>();
        float x = Mathf.LerpUnclamped(rect.rect.xMin, rect.rect.xMax, fraction);
        var point = rect.TransformPoint(new Vector2(x, rect.rect.center.y));
        return RectTransformUtility.WorldToScreenPoint(
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, point);
    }
}
