using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class EnvironmentSettingsTests
{
    [SetUp] public void Save() => TutorialTestActions.BeginSavedProfile(nameof(EnvironmentSettingsTests));
    [TearDown] public void Restore() => TutorialTestActions.EndSavedProfile(nameof(EnvironmentSettingsTests));
    [UnityTearDown] public IEnumerator Leave() { if (Application.isPlaying) yield return new ExitPlayMode(); }

    [Test] public void MixerHasIndependentMusicAndEffectsChannels()
    {
        var mixer = Resources.Load<AudioMixer>("Audio/SettingsAudio");
        Assert.NotNull(mixer);
        Assert.AreEqual(1, mixer.FindMatchingGroups("Music").Length);
        Assert.AreEqual(1, mixer.FindMatchingGroups("Effects").Length);
        Assert.IsTrue(mixer.GetFloat("MusicVolume", out _));
        Assert.IsTrue(mixer.GetFloat("EffectsVolume", out _));
    }

    [UnityTest] public IEnumerator MainMenuSharesSettingsAndPreservesVolumeAcrossMuteAndReopen()
    {
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("MainPlay");
        yield return null; yield return null;
        var menu = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(b => b != null && b.GetType().Name == "GlobalPauseMenu");
        var type = menu.GetType();
        var panel = (GameObject)type.GetField("panel").GetValue(menu);
        var settings = (GameObject)type.GetField("settingsPanel").GetValue(menu);
        float oldVolume = GamePreferences.Volume("Music"); bool oldMute = GamePreferences.Muted("Music");
        float oldTime = Time.timeScale;
        try {
            var mainButton = GameObject.Find("SettingButton").GetComponent<Button>();
            mainButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(panel.activeSelf); Assert.IsTrue(settings.activeInHierarchy);
            Assert.AreEqual("MainPlay", SceneManager.GetActiveScene().name);
            Assert.AreEqual(oldTime, Time.timeScale);
            Assert.AreEqual(3, settings.GetComponentsInChildren<Slider>().Length);
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) {
                position = RectTransformUtility.WorldToScreenPoint(mainButton.GetComponentInParent<Canvas>().worldCamera, mainButton.transform.position)
            };
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsTrue(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(menu.transform), "설정 창 뒤 메인 버튼 클릭 차단");
            var slider = settings.transform.Find("SoundSettings/MusicVolume").GetComponent<Slider>();
            slider.value = .37f;
            Assert.AreEqual(.37f, GamePreferences.Volume("Music"), .001f);
            var mute = settings.transform.Find("SoundSettings/MusicMute").GetComponent<Button>();
            GamePreferences.SetMuted("Music", false); mute.onClick.Invoke();
            Assert.IsTrue(GamePreferences.Muted("Music")); Assert.IsTrue(panel.activeSelf);
            var mixer = Resources.Load<AudioMixer>("Audio/SettingsAudio");
            mixer.GetFloat("MusicVolume", out var db); Assert.AreEqual(-80, db, .01f);
            mute.onClick.Invoke(); mixer.GetFloat("MusicVolume", out db);
            Assert.AreEqual(20 * Mathf.Log10(.37f), db, .01f);
            Assert.AreEqual(.37f, slider.value, .001f);
            settings.transform.Find("ControlsTab").GetComponent<Button>().onClick.Invoke();
            Assert.IsNotNull(settings.transform.Find("ControlSettings/ResetControls"));
            Assert.IsTrue(settings.transform.Find("ControlSettings").gameObject.activeSelf);
            Assert.IsNull(settings.transform.Find("ControlSettings/PlayGuide"));
            type.GetMethod("CloseSettings").Invoke(menu, null); Assert.IsFalse(panel.activeSelf);
            type.GetMethod("OpenMainMenuSettings").Invoke(null, null);
            Assert.AreEqual(.37f, slider.value, .001f);
            Assert.AreEqual(3, settings.GetComponentsInChildren<Slider>().Length);
            yield return new WaitForSecondsRealtime(2.2f);
            System.IO.Directory.CreateDirectory("Documentation/SettingsValidation");
            ScreenCapture.CaptureScreenshot("Documentation/SettingsValidation/MainSettings.png");
            yield return null;
            type.GetMethod("CloseSettings").Invoke(menu, null);
            var flow = CookAndRun.Progression.GameFlowController.EnsureExists();
            Assert.IsTrue(flow.StartStage1Session(0));
            var stage = SceneManager.CreateScene("Stage1_Delivery");
            SceneManager.SetActiveScene(stage);
            UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
            type.GetMethod("OpenMenu").Invoke(menu, null);
            float deadline = Time.realtimeSinceStartup + 5;
            while (!panel.activeSelf && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(panel.activeSelf, "게임 뷰의 프레임 캡처 후 ESC 메뉴 표시");
            Assert.IsTrue(flow.IsSystemMenuOpen); Assert.AreEqual(0, Time.timeScale);
            type.GetMethod("OpenSettings").Invoke(menu, null);
            Assert.IsTrue(settings.activeInHierarchy);
            Assert.AreEqual(.37f, settings.transform.Find("SoundSettings/MusicVolume").GetComponent<Slider>().value, .001f);
            type.GetMethod("CloseSettings").Invoke(menu, null);
            Assert.IsTrue(flow.IsSystemMenuOpen); Assert.AreEqual(0, Time.timeScale);
            type.GetMethod("ResumeGame").Invoke(menu, null);
            Assert.IsFalse(flow.IsSystemMenuOpen); Assert.AreEqual(1, Time.timeScale);
            SceneManager.SetActiveScene(SceneManager.GetSceneByName("MainPlay"));
            yield return SceneManager.UnloadSceneAsync(stage);
        } finally {
            GamePreferences.SetVolume("Music", oldVolume); GamePreferences.SetMuted("Music", oldMute);
            PlayerPrefs.Save();
        }
        yield return new ExitPlayMode();
    }
}
