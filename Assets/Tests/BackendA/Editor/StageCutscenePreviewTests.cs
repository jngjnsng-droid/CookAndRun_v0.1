using System;
using System.Collections;
using System.Linq;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Flow=CookAndRun.Progression.GameFlowController;
using Object=UnityEngine.Object;

public sealed class StageCutscenePreviewTests
{
    [UnityTearDown] public IEnumerator LeavePlayMode() { if(Application.isPlaying)yield return new ExitPlayMode(); }
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(StageCutscenePreviewTests),0);
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(StageCutscenePreviewTests));
    [UnityTest] public IEnumerator EveryEndingCanPreviewWithoutWritingProgress()
    {if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();yield return Endings();yield return new ExitPlayMode();}
    static IEnumerator Endings()
    {
        string saved=PlayerPrefs.GetString(PlayerProgressStore.DefaultKey,"");int clears=PlayerPrefs.GetInt("CookAndRun.ClearedStages",0);
        for(int stage=1;stage<=5;stage++) {
            Debug.Log("Cutscene preview prepare: "+stage);
            yield return SceneManager.LoadSceneAsync("Stage1_Start");
            yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && Flow.Instance!=null && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
            var flow=Flow.Instance;long wallet=flow.Session.Wallet;
            Assert.IsTrue(flow.BeginEditorCutscenePreview(stage));Assert.AreEqual(stage,flow.Session.ChapterNumber);
            Debug.Log("Cutscene preview requested: "+stage);
            Assert.IsFalse(flow.CanAcceptActions);
            yield return HoldToSkip("Stage" + stage + "EndingCanvas");
            yield return Until(()=>!flow.IsEndingPending && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
            Debug.Log("Cutscene preview finished: "+stage);
            Assert.IsTrue(flow.Session.LastResult.Passed);Assert.AreEqual(wallet,flow.Session.Wallet);
            Assert.AreEqual(saved,PlayerPrefs.GetString(PlayerProgressStore.DefaultKey,""));
            Assert.AreEqual(clears,PlayerPrefs.GetInt("CookAndRun.ClearedStages",0));Assert.IsFalse(flow.IsStageCleared(stage));
            Assert.IsTrue(flow.ReturnToStageSelection());
            yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        }
    }
    [UnityTest] public IEnumerator StageOneOpeningBypassesUnlockWithoutSaving()
    {if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();yield return Opening();yield return new ExitPlayMode();}
    static IEnumerator Opening()
    {
        yield return SceneManager.LoadSceneAsync("Stage_Select");yield return null;
        yield return Until(()=>Flow.Instance!=null && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsTrue(Flow.Instance.IsStageUnlocked(1));Assert.IsTrue(Flow.Instance.BeginEditorCutscenePreview(-1));
        yield return Until(()=>GameObject.Find("RentChef")!=null && SceneManager.GetActiveScene().name=="Kitchen" && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsTrue(Flow.Instance.IsStage1OpeningPending);
        Assert.IsTrue(Flow.Instance.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !GameplayLoadingBridge.IsTransitionActive);
    }
    [UnityTest] public IEnumerator TutorialEndingPreviewsExistingMapIntroduction()
    {if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();yield return TutorialEnding();yield return new ExitPlayMode();}
    static IEnumerator TutorialEnding()
    {
        yield return SceneManager.LoadSceneAsync("Stage_Select");yield return null;
        yield return Until(()=>Flow.Instance!=null && !Flow.Instance.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsTrue(Flow.Instance.BeginEditorCutscenePreview(-3));
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Presentation.StageSelectionIntroduction")).First(t=>t!=null);
        yield return Until(()=>Object.FindFirstObjectByType(type)!=null && (bool)type.GetProperty("IsVisible").GetValue(Object.FindFirstObjectByType(type)));
        Assert.IsTrue(Flow.Instance.StageIntroductionPending);Assert.IsFalse(Flow.Instance.TutorialCleared);
    }
    [UnityTest]
    public IEnumerator EveryStageOpeningCanBeSkippedWithTheHoldRing()
    {
        if (!Application.isPlaying)
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return Openings();
        yield return new ExitPlayMode();
    }

    static IEnumerator Openings()
    {
        yield return SceneManager.LoadSceneAsync("Stage_Select");
        yield return Until(() => Flow.Instance != null);
        var flow = Flow.Instance;
        for (int stage = 1; stage <= 5; stage++)
        {
            yield return Until(() => SceneManager.GetActiveScene().name == "Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
            Assert.IsTrue(flow.TrySelectStage(stage), "스테이지 " + stage);
            string canvasName = stage == 5 ? "Stage5CutsceneCanvas" : "Stage" + Mathf.Min(stage, 3) + "OpeningCanvas";
            yield return HoldToSkip(canvasName);
            yield return Until(() => SceneManager.GetActiveScene().name == (stage == 5 ? "Stage5_Kitchen" : "Kitchen") &&
                !flow.IsStage1OpeningPending && !flow.IsStage2OpeningPending && !flow.IsStage3OpeningPending &&
                !flow.IsStage5OpeningPending && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
            Assert.AreEqual(stage, flow.Session.ChapterNumber);
            Assert.IsNull(GameObject.Find("HoldToSkip"), canvasName);
            if (stage < 5) Assert.IsTrue(flow.ReturnToStageSelection());
        }
    }

    static IEnumerator HoldToSkip(string canvasName)
    {
        var settings = InputSystem.settings;
        var editorInput = settings.editorInputBehaviorInPlayMode;
        var background = settings.backgroundBehavior;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();
        try
        {
            string ringPath = canvasName + "/HoldToSkip/SkipProgress/Fill";
            yield return Until(() => GameObject.Find(ringPath) != null);
            var fill = GameObject.Find(ringPath).GetComponent<Image>();
            Assert.AreEqual(Image.FillMethod.Radial360, fill.fillMethod);
            yield return null;

            SetSpace(keyboard, true);
            yield return Until(() => fill != null && fill.fillAmount > .12f);
            Assert.Less(fill.fillAmount, 1f, canvasName);
            SetSpace(keyboard, false);
            yield return null;
            yield return null;
            Assert.IsTrue(fill.isActiveAndEnabled, canvasName);
            Assert.AreEqual(0f, fill.fillAmount, canvasName);

            double started = Time.unscaledTimeAsDouble;
            SetSpace(keyboard, true);
            yield return Until(() => fill == null || !fill.isActiveAndEnabled || fill.fillAmount == 1f);
            Assert.That(Time.unscaledTimeAsDouble - started, Is.InRange(1.5, 3.0), canvasName);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            settings.editorInputBehaviorInPlayMode = editorInput;
            settings.backgroundBehavior = background;
        }
    }

    static void SetSpace(Keyboard keyboard, bool held)
    {
        InputSystem.QueueStateEvent(keyboard, held ? new KeyboardState(Key.Space) : new KeyboardState());
        InputSystem.Update();
    }

    static IEnumerator Until(Func<bool> condition)
    {
        float end=Time.realtimeSinceStartup+45;
        while(!condition() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(condition(),"미리보기 초기화/종료 대기 초과: "+SceneManager.GetActiveScene().name+", stage="+Flow.Instance?.Session.ChapterNumber+", ending="+Flow.Instance?.IsEndingPending+", loading="+Flow.Instance?.Session.LoadingDepth);
    }
}

internal static class StagePortraitAssertions
{
    internal static void Shows(string labelName, string speakerName, string textureName)
    {
        var label = GameObject.Find(labelName);
        Assert.IsNotNull(label);
        var panel = label.transform.parent;
        Assert.AreEqual(0f, ((RectTransform)panel).anchorMin.y);
        Assert.AreEqual(speakerName, panel.Find("Speaker").GetComponent<UnityEngine.UI.Text>().text);
        var portrait = panel.Find("ChefPortrait").GetComponent<UnityEngine.UI.RawImage>();
        Assert.IsTrue(portrait.isActiveAndEnabled);
        Assert.IsNotNull(portrait.texture);
        Assert.AreEqual(textureName.Normalize(), portrait.texture.name.Normalize());
    }
}
