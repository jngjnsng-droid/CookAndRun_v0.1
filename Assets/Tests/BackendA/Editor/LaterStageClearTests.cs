using System.Collections;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class LaterStageClearTests
{
    [SetUp] public void Save() => TutorialTestActions.BeginSavedProfile(nameof(LaterStageClearTests), 15);
    [TearDown] public void Restore() => TutorialTestActions.EndSavedProfile(nameof(LaterStageClearTests));
    [UnityTearDown] public IEnumerator Leave() { if (Application.isPlaying) yield return new ExitPlayMode(); }

    [UnityTest]
    public IEnumerator OpeningStageFourPlaceholderReturnsWithoutRecordingAClear()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return SceneManager.LoadSceneAsync("Stage4_Start");
        var flow = GameFlowController.Instance;
        Assert.NotNull(flow);
        Assert.IsFalse(flow.HasRun);
        Assert.IsFalse(flow.IsStageCleared(4));
        StringAssert.Contains("준비 중", GameObject.Find("Pending").GetComponent<Text>().text);

        var back = GameObject.Find("BackToSelection").GetComponent<Button>();
        Assert.IsTrue(back.isActiveAndEnabled && back.interactable);
        float deadline = Time.realtimeSinceStartup + 15;
        while (GameplayLoadingBridge.IsTransitionActive && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsFalse(GameplayLoadingBridge.IsTransitionActive);
        back.onClick.Invoke();
        deadline = Time.realtimeSinceStartup + 30;
        while ((SceneManager.GetActiveScene().name != "Stage_Select" || flow.IsSwitchingScene ||
            GameplayLoadingBridge.IsTransitionActive) && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.AreEqual("Stage_Select", SceneManager.GetActiveScene().name);
        Assert.IsFalse(flow.IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive);
        Assert.IsFalse(flow.HasRun);
        Assert.IsFalse(flow.IsStageCleared(4));
        Assert.IsTrue(flow.IsStageUnlocked(5));
        yield return new ExitPlayMode();
    }
}
