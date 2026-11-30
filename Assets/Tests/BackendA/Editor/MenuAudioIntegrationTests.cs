using System;
using System.Collections;
using System.Collections.Generic;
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

    static AudioSource Music(Scene scene) => FindMusic(scene) ?? throw new InvalidOperationException(scene.name + " BGMPlayer");

    static AudioSource FindMusic(Scene scene) => scene.GetRootGameObjects()
        .SingleOrDefault(obj => obj.name == "BGMPlayer")?.GetComponent<AudioSource>();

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

    [UnityTest]
    public IEnumerator MainMusicFadesAndKitchenMusicStartsAfterLoadingCloses()
    {
        yield return new EnterPlayMode();
        yield return Load("MainPlay");
        float previous = GamePreferences.Volume("Music");
        bool muted = GamePreferences.Muted("Music");
        try
        {
            GamePreferences.SetVolume("Music", .37f);
            GamePreferences.SetMuted("Music", false);
            var main = Music(SceneManager.GetActiveScene());
            Assert.IsTrue(main.isPlaying);
            Assert.IsTrue(GameFlowController.EnsureExists().StartTutorialGame());
            yield return CheckPreparation("Kitchen", main, true);
        }
        finally
        {
            GamePreferences.SetVolume("Music", previous);
            GamePreferences.SetMuted("Music", muted);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StageSelectionPreparesAndFadesAllFiveStartScenes()
    {
        yield return new EnterPlayMode();
        yield return Load("Stage_Select");
        var flow = GameFlowController.EnsureExists();
        float previous = GamePreferences.Volume("Music");
        bool muted = GamePreferences.Muted("Music");
        try
        {
            GamePreferences.SetVolume("Music", .58f);
            GamePreferences.SetMuted("Music", false);
            for (int stage = 1; stage <= 5; stage++)
            {
                var selection = Music(SceneManager.GetActiveScene());
                Assert.IsTrue(selection.isPlaying);
                Assert.IsTrue(flow.TrySelectStage(stage), "Stage " + stage);
                yield return CheckPreparation(stage == 3 || stage == 5 ? "Stage" + stage + "_Start" : "Kitchen",
                    selection, stage != 3);

                if (stage == 3)
                {
                    // 3번 시작 씬에 BGM이 없고, 실제 주방을 여는 준비 전환이 한 번 더 이어진다.
                    float deadline = Time.realtimeSinceStartup + 15f;
                    while (!GameplayLoadingBridge.IsTransitionActive)
                    {
                        Assert.Less(Time.realtimeSinceStartup, deadline);
                        yield return null;
                    }
                    yield return CheckPreparation("Kitchen", null, true);
                }
                yield return WaitForTransition(flow);

                if (stage == 5)
                {
                    var studioOpening = Music(SceneManager.GetActiveScene());
                    Assert.IsTrue(flow.CompleteStage5Opening(flow.Session.RunId));
                    yield return CheckOrdinaryTransition("Stage5_Kitchen", studioOpening, alreadyCovered: true);
                    yield return WaitForTransition(flow);
                }
                else
                {
                    var leaving = Music(SceneManager.GetActiveScene());
                    Assert.IsTrue(flow.ReturnToStageSelection());
                    yield return CheckOrdinaryTransition("Stage_Select", leaving);
                    yield return WaitForTransition(flow);
                }
            }
        }
        finally
        {
            GamePreferences.SetVolume("Music", previous);
            GamePreferences.SetMuted("Music", muted);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator LegacyMenuRestartAndDeliveryFadeIntoTheKitchen()
    {
        yield return new EnterPlayMode();
        yield return Load("MainMenuScene");
        var flow = GameFlowController.EnsureExists();
        float previous = GamePreferences.Volume("Music");
        bool muted = GamePreferences.Muted("Music");
        try
        {
            GamePreferences.SetVolume("Music", .42f);
            GamePreferences.SetMuted("Music", false);
            var main = Music(SceneManager.GetActiveScene());
            flow.StartNewGame();
            yield return CheckPreparation("Kitchen", main, true);
            yield return WaitForTransition(flow);
            var kitchen = Music(SceneManager.GetActiveScene());
            var kitchenClip = kitchen.clip;
            flow.StartNewGame();
            yield return CheckPreparation("Kitchen", kitchen, true);
            Assert.AreSame(kitchenClip, Music(SceneManager.GetActiveScene()).clip);
            yield return WaitForTransition(flow);
            yield return Load("Stage1_Delivery");
            var delivery = Music(SceneManager.GetActiveScene());
            Assert.IsTrue(delivery.isPlaying);
            flow.StartCoroutine(GameplayLoadingBridge.LoadScene("Kitchen"));
            yield return CheckPreparation("Kitchen", delivery, true);
        }
        finally
        {
            GamePreferences.SetVolume("Music", previous);
            GamePreferences.SetMuted("Music", muted);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator MusicMuteAndZeroStaySilentThroughoutPreparation()
    {
        yield return new EnterPlayMode();
        yield return Load("MainMenuScene");
        var flow = GameFlowController.EnsureExists();
        float previous = GamePreferences.Volume("Music");
        bool muted = GamePreferences.Muted("Music");
        try
        {
            GamePreferences.SetVolume("Music", .42f);
            GamePreferences.SetMuted("Music", true);
            flow.StartNewGame();
            yield return CheckPreparation("Kitchen", Music(SceneManager.GetActiveScene()), true);
            yield return WaitForTransition(flow);

            GamePreferences.SetVolume("Music", 0f);
            GamePreferences.SetMuted("Music", false);
            flow.StartNewGame();
            yield return CheckPreparation("Kitchen", Music(SceneManager.GetActiveScene()), true);
        }
        finally
        {
            GamePreferences.SetVolume("Music", previous);
            GamePreferences.SetMuted("Music", muted);
        }
        yield return new ExitPlayMode();
    }

    static IEnumerator CheckPreparation(string destination, AudioSource outgoing, bool hasDestinationMusic)
    {
        float deadline = Time.realtimeSinceStartup + 25f;
        var mixer = Resources.Load<AudioMixer>("Audio/SettingsAudio");
        float volume = GamePreferences.Volume("Music");
        bool muted = GamePreferences.Muted("Music");
        bool silentSetting = muted || volume <= 0f;
        float targetDb = silentSetting ? -80f : 20f * Mathf.Log10(volume);
        float lastDb = targetDb;
        float effects = ReadLevel(mixer, "EffectsVolume");
        bool requireFadeOut = outgoing != null && !silentSetting;
        bool fadedBeforePreparation = false, sawEarlySilence = false, sawCoveredScene = false;
        float preparationShownAt = -1f;
        int origin = SceneManager.GetActiveScene().handle;
        do
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, destination);
            float db = ReadLevel(mixer, "MusicVolume");
            Assert.LessOrEqual(db, lastDb + .01f, destination);
            lastDb = db;
            var loadingText = GameObject.Find("LoadingStatus");
            if (preparationShownAt < 0f && loadingText != null &&
                loadingText.GetComponent<Text>().text == "주방 준비 중…" &&
                loadingText.GetComponentInParent<CanvasGroup>().alpha > .99f)
            {
                preparationShownAt = Time.realtimeSinceStartup;
                if (requireFadeOut)
                {
                    Assert.IsTrue(fadedBeforePreparation, "문구가 보이기 전부터 이전 곡이 줄어든다.");
                    Assert.That(db, Is.GreaterThan(-79f).And.LessThan(targetDb - 12f),
                        "준비 화면 첫 프레임에서 이전 곡이 작게 이어진다.");
                    Assert.IsTrue(outgoing.isPlaying);
                    Assert.AreEqual(1, PlayingMusicCount());
                }
            }
            if (preparationShownAt < 0f && db > -79f && db < targetDb - .5f) fadedBeforePreparation = true;
            if (preparationShownAt >= 0f && !sawEarlySilence && db <= -79.99f)
            {
                Assert.Less(Time.realtimeSinceStartup - preparationShownAt, .5f, "준비 화면 초반에 무음에 도달한다.");
                sawEarlySilence = true;
            }
            if (sawEarlySilence || silentSetting) Assert.AreEqual(-80f, db, .01f);
            var scene = SceneManager.GetActiveScene();
            if (scene.handle != origin)
            {
                Assert.AreEqual(0, PlayingMusicCount(), "로딩 화면이 닫히기 전에는 다음 곡이 정지 상태다.");
                Assert.AreEqual(-80f, db, .01f);
                if (scene.name == destination)
                {
                    if (hasDestinationMusic) Assert.IsNotNull(FindMusic(scene));
                    sawCoveredScene = true;
                }
            }
            Assert.AreEqual(effects, ReadLevel(mixer, "EffectsVolume"), .01f);
            Assert.AreEqual(volume, GamePreferences.Volume("Music"), .001f);
            Assert.AreEqual(muted, GamePreferences.Muted("Music"));
            yield return null;
        } while (GameplayLoadingBridge.IsTransitionActive);

        Assert.AreEqual(destination, SceneManager.GetActiveScene().name);
        Assert.IsTrue(sawEarlySilence && sawCoveredScene, destination);
        var canvas = Resources.FindObjectsOfTypeAll<CanvasGroup>().Single(item => item.name == "LoadingCanvas");
        Assert.AreEqual(0f, canvas.alpha, .01f);
        if (!hasDestinationMusic)
        {
            Assert.IsNull(FindMusic(SceneManager.GetActiveScene()));
            yield break;
        }
        var music = Music(SceneManager.GetActiveScene());
        Assert.IsTrue(music.isPlaying);
        Assert.IsTrue(outgoing == null || !outgoing.isPlaying);
        Assert.AreEqual(1, PlayingMusicCount());
        Assert.AreEqual("Music", music.outputAudioMixerGroup.name);
        Assert.AreEqual(.2f, music.volume, .001f);

        if (silentSetting)
        {
            float fadeEnd = Time.realtimeSinceStartup + .7f;
            do
            {
                Assert.AreEqual(-80f, ReadLevel(mixer, "MusicVolume"), .01f);
                yield return null;
            } while (Time.realtimeSinceStartup < fadeEnd);
        }
        else
        {
            float db = ReadLevel(mixer, "MusicVolume");
            Assert.Less(db, targetDb - .5f, destination);
            bool rising = false;
            do
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, destination);
                Assert.IsFalse(GameplayLoadingBridge.IsTransitionActive);
                Assert.AreEqual(0f, canvas.alpha, .01f);
                Assert.IsTrue(music.isPlaying);
                Assert.GreaterOrEqual(db, lastDb - .01f);
                rising |= db > -79f && db < targetDb - .5f;
                if (db >= targetDb - .01f) break;
                lastDb = db;
                yield return null;
                db = ReadLevel(mixer, "MusicVolume");
            } while (true);
            Assert.IsTrue(rising, destination);
            Assert.AreEqual(targetDb, db, .01f);
        }
    }

    static int PlayingMusicCount() => Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)
        .Count(source => source.isPlaying && SettingsAudioRouting.IsMusic(source));

    [UnityTest]
    public IEnumerator MenuShopDeliveryAndReturnUseThreeMusicPhases()
    {
        yield return new EnterPlayMode();
        yield return VerifyMenuShopDeliveryTransitions();
        yield return new ExitPlayMode();
    }

    static IEnumerator VerifyMenuShopDeliveryTransitions()
    {
        yield return Load("MainPlay");
        GamePreferences.SetVolume("Music", .37f);
        GamePreferences.SetMuted("Music", false);

        var flow = GameplayLoadingBridge.BusinessFlow;
        Assert.IsNotNull(flow, SceneManager.GetActiveScene().name);
        var outgoing = Music(SceneManager.GetActiveScene());
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return CheckOrdinaryTransition("Stage_Select", outgoing);
        yield return WaitForTransition(flow);

        outgoing = Music(SceneManager.GetActiveScene());
        Assert.IsTrue(flow.OpenStore());
        yield return CheckOrdinaryTransition("Store", outgoing);
        yield return WaitForTransition(flow);

        outgoing = Music(SceneManager.GetActiveScene());
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return CheckOrdinaryTransition("Stage_Select", outgoing);
        yield return WaitForTransition(flow);

        Assert.IsTrue(flow.TrySelectStage(1));
        yield return WaitForTransition(flow);
        Assert.AreEqual("Kitchen", SceneManager.GetActiveScene().name);
        if (flow.IsStage1OpeningPending) Assert.IsTrue(flow.CompleteStage1Opening(flow.Session.RunId));
        yield return Until(() => flow.CanAcceptActions && CookAndRun.Delivery.Stage1Run.Instance?.Batch != null,
            Time.realtimeSinceStartup + 20f);
        outgoing = Music(SceneManager.GetActiveScene());
        Assert.IsTrue(flow.LoadGameplayScene("Stage1_Delivery"));
        yield return CheckOrdinaryTransition("Stage1_Delivery", outgoing);

        outgoing = Music(SceneManager.GetActiveScene());
        flow.ReturnToMenu();
        yield return CheckOrdinaryTransition("MainPlay", outgoing);
    }

    [UnityTest]
    public IEnumerator OrdinaryLoadingHonorsMusicMuteAndZero()
    {
        yield return new EnterPlayMode();
        yield return Load("Stage_Select");
        var flow = GameplayLoadingBridge.BusinessFlow;
        Assert.IsNotNull(flow, SceneManager.GetActiveScene().name);
        GamePreferences.SetMuted("Music", true);
        Assert.IsTrue(flow.OpenStore());
        yield return CheckOrdinaryTransition("Store", Music(SceneManager.GetActiveScene()));
        yield return WaitForTransition(flow);
        GamePreferences.SetVolume("Music", 0f);
        GamePreferences.SetMuted("Music", false);
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return CheckOrdinaryTransition("Stage_Select", Music(SceneManager.GetActiveScene()));
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StageEndingKitchenAndSelectionWaitForTheScreenReveal()
    {
        yield return new EnterPlayMode();
        yield return VerifyEndingMusicTransitions();
        yield return new ExitPlayMode();
    }

    static IEnumerator VerifyEndingMusicTransitions()
    {
        yield return Load("Stage1_Delivery");
        var flow = GameplayLoadingBridge.BusinessFlow;
        Assert.IsNotNull(flow, SceneManager.GetActiveScene().name);
        float deadline = Time.realtimeSinceStartup + 40f;
        yield return Until(() => flow.CanAcceptActions, deadline);
        GamePreferences.SetVolume("Music", .44f);
        GamePreferences.SetMuted("Music", false);
        var run = CookAndRun.Delivery.Stage1Run.Instance;
        yield return Until(() => run?.Batch != null, deadline);
        for (int i = 0; i < run.Batch.OrderIds.Length; i++)
        {
            var order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);
            string bagId = "audio-ending-" + i;
            Assert.IsTrue(run.TryReceiveCookedBag(new CookAndRun.Delivery.Bag { id = bagId, contents = order.expected }, run.AttemptToken));
            Assert.IsTrue(run.Batch.Delivery.TryDeliverAccepted(order.orderId, bagId, order.required,
                run.Batch.Delivery.Revision, true, result => run.Settle(result, run.Batch.Rooms[i], run.AttemptToken),
                null, out _, out var reason), reason);
            flow.PublishStage1Settlement();
        }
        Assert.IsTrue(flow.ConfirmStageClear(run.AttemptToken));

        var mixer = Resources.Load<AudioMixer>("Audio/SettingsAudio");
        bool faded = false, waitedInKitchen = false;
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline);
            var scene = SceneManager.GetActiveScene();
            float level = ReadLevel(mixer, "MusicVolume");
            if (scene.name == "Stage1_Delivery")
                faded |= level > -79f && level < 20f * Mathf.Log10(.44f) - .5f;
            if (scene.name == "Kitchen")
            {
                var cover = GameObject.Find("EndingFade");
                var incoming = FindMusic(scene);
                if (cover != null && cover.GetComponent<Image>().color.a <= .01f && incoming != null && incoming.isPlaying) break;
                waitedInKitchen = true;
                Assert.AreEqual(0, PlayingMusicCount());
                Assert.AreEqual(-80f, level, .01f);
            }
            yield return null;
        }
        Assert.IsTrue(faded && waitedInKitchen);

        var ending = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .Single(item => item.GetType().FullName == "CookAndRun.Opening.Stage1Ending");
        ending.GetType().GetMethod("Skip").Invoke(ending, null);
        yield return Until(() => GameplayLoadingBridge.IsReturningFromEnding && flow.IsSwitchingScene &&
            GameplayLoadingBridge.IsTransitionActive, deadline);
        yield return CheckOrdinaryTransition("Stage_Select", null, alreadyCovered: true);
    }

    static IEnumerator Until(Func<bool> condition, float deadline)
    {
        while (!condition())
        {
            Assert.Less(Time.realtimeSinceStartup, deadline);
            yield return null;
        }
    }

    static IEnumerator CheckOrdinaryTransition(string destination, AudioSource outgoing, bool alreadyCovered = false)
    {
        float deadline = Time.realtimeSinceStartup + 25f;
        var mixer = Resources.Load<AudioMixer>("Audio/SettingsAudio");
        float volume = GamePreferences.Volume("Music");
        bool silent = GamePreferences.Muted("Music") || volume == 0;
        float target = silent ? -80f : 20f * Mathf.Log10(volume);
        float effects = ReadLevel(mixer, "EffectsVolume");
        float previous = target;
        bool sawFadeOut = false, sawCoveredScene = false;
        bool requireFade = !silent && !alreadyCovered && outgoing != null && outgoing.isPlaying;
        int origin = SceneManager.GetActiveScene().handle;
        Assert.IsTrue(GameplayLoadingBridge.IsTransitionActive);
        while (GameplayLoadingBridge.IsTransitionActive)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, destination);
            float db = ReadLevel(mixer, "MusicVolume");
            Assert.LessOrEqual(db, previous + .01f, destination);
            Assert.AreEqual(effects, ReadLevel(mixer, "EffectsVolume"), .01f);
            sawFadeOut |= db > -79f && db < target - .5f;
            previous = db;
            var scene = SceneManager.GetActiveScene();
            var canvas = GameObject.Find("LoadingCanvas")?.GetComponent<CanvasGroup>();
            if (canvas != null && canvas.alpha == 1) Assert.AreEqual(-80f, db, .01f, destination);
            if (scene.handle != origin && scene.name == destination)
            {
                sawCoveredScene = true;
                Assert.AreEqual(-80f, db, .01f);
                Assert.AreEqual(0, PlayingMusicCount(), "목적지 곡은 화면이 닫히기 전까지 정지한다.");
            }
            yield return null;
        }

        Assert.AreEqual(destination, SceneManager.GetActiveScene().name);
        Assert.IsTrue(sawCoveredScene, destination);
        if (requireFade)
            Assert.IsTrue(sawFadeOut, destination);
        Assert.IsTrue(Music(SceneManager.GetActiveScene()).isPlaying);
        Assert.AreEqual(1, PlayingMusicCount());
        float level = ReadLevel(mixer, "MusicVolume");
        Assert.That(level, Is.LessThan(target - .5f).Or.EqualTo(-80f).Within(.01f));
        float until = Time.realtimeSinceStartup + .8f;
        while (Time.realtimeSinceStartup < until)
        {
            yield return null;
            float next = ReadLevel(mixer, "MusicVolume");
            Assert.GreaterOrEqual(next, level - .01f);
            Assert.AreEqual(effects, ReadLevel(mixer, "EffectsVolume"), .01f);
            if (silent) Assert.AreEqual(-80f, next, .01f);
            level = next;
        }
        Assert.AreEqual(target, level, .01f);
    }

    static IEnumerator WaitForTransition(GameFlowController flow)
    {
        float deadline = Time.realtimeSinceStartup + 25f;
        while (flow.IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline);
            yield return null;
        }
    }

    static float ReadLevel(AudioMixer mixer, string parameter)
    {
        Assert.IsTrue(mixer.GetFloat(parameter, out float gain), parameter);
        return gain;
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
