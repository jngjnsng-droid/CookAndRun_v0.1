using System;
using System.Collections;
using System.Linq;
using CookAndRun.Progression;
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
    public void SelectionHasFiveWiredStagesQuestionAndUnwiredShop()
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
            Assert.IsFalse(shop.interactable);
            Assert.AreEqual(0, shop.onClick.GetPersistentEventCount());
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
    public IEnumerator BothMenusStartTutorialAndSelectionAllowsRepeatVisits()
    {
        yield return new EnterPlayMode();
        yield return SelectionJourney();
        yield return new ExitPlayMode();
    }
    static IEnumerator SelectionJourney()
    {
        Application.runInBackground = true;
        GameplayLoadingBridge.SceneLoader = DirectLoad;
        var flow = GameFlowController.EnsureExists();
        Assert.IsNotNull(flow); Assert.IsNotNull(flow.Session);
        foreach (string name in new[] { "MainPlay", "MainMenuScene" })
        {
            yield return DirectLoad(name); yield return null;
            Type type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name == "MainPlay" ? "MainPlayMenuManager" : "MainMenuManager")).First(t => t != null);
            var menu = Object.FindFirstObjectByType(type);
            Assert.IsNotNull(menu, "메뉴 컴포넌트: " + name);
            type.GetMethod("GameStart").Invoke(menu, null);
            yield return Ready("Kitchen");
            yield return TutorialTestActions.AcceptBriefing();
            yield return Until(() => flow.CanAcceptActions);
            Assert.IsTrue(flow.HasRun); Assert.IsTrue(flow.TutorialMode);
            Assert.IsFalse(flow.Session.CurrentRules.HasTimeLimit, "주방 튜토리얼은 본편 제한 시간을 사용하지 않는다.");
            Assert.IsFalse(flow.Stage1Mode);
            Assert.IsTrue(flow.ReturnToStageSelection());
            yield return Ready("Stage_Select");
        }
        Assert.IsFalse(flow.TrySelectStage(-1)); Assert.IsFalse(flow.TrySelectStage(6));
        long wallet = flow.Session.Wallet;
        for (int pass = 0; pass < 2; pass++)
        {
            for (int stage = 2; stage <= 5; stage++)
            {
                Assert.IsTrue(flow.TrySelectStage(stage));
                Assert.IsFalse(flow.TrySelectStage(stage), "연타는 한 번만 이동한다.");
                yield return Ready("Stage" + stage + "_Start");
                Assert.IsFalse(flow.HasRun); Assert.IsFalse(flow.Stage1Mode);
                Assert.AreEqual(wallet, flow.Session.Wallet);
                Assert.IsTrue(flow.ReturnToStageSelection()); yield return Ready("Stage_Select");
            }
            Assert.IsTrue(flow.TrySelectStage(1));
            yield return Ready("Kitchen");
            Assert.IsTrue(flow.Stage1Mode); Assert.IsTrue(flow.HasRun);
            yield return Until(() => flow.CanAcceptActions);
            double time = flow.Session.RemainingSeconds;
            yield return null;
            Assert.LessOrEqual(flow.Session.RemainingSeconds, time);
            Assert.IsTrue(flow.TrySettleStage1Order(new OrderOutcome(flow.Session.RunId, 1, "selection-reward-" + pass, 8000)));
            flow.PublishStage1Settlement();
            wallet += 8000;
            Assert.AreEqual(wallet, flow.Session.Wallet);
            Assert.IsTrue(flow.ReturnToStageSelection()); yield return Ready("Stage_Select");
            Assert.IsFalse(flow.HasRun); Assert.IsFalse(flow.Stage1Mode);
            Assert.IsNull(Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(b => b.GetType().Name == "Stage1Run"));
            Assert.AreEqual(wallet, flow.Session.Wallet);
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
}
