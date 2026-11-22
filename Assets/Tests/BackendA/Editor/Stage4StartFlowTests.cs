using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class Stage4StartFlowTests
{
    const string Scope = nameof(Stage4StartFlowTests);
    [SetUp] public void Save() => TutorialTestActions.BeginSavedProfile(Scope, 15);
    [TearDown] public void Restore() => TutorialTestActions.EndSavedProfile(Scope);
    [UnityTearDown] public IEnumerator StopPlay() { if (Application.isPlaying) yield return new ExitPlayMode(); }

    static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
    static Component Find(string name) => (Component)Object.FindFirstObjectByType(Runtime(name));
    static object Read(object target, string name)
    {
        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var field = target.GetType().GetField(name, flags);
        return field != null ? field.GetValue(target) : target.GetType().GetProperty(name, flags).GetValue(target);
    }
    static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name,
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(target, args);
    static object Stock => Runtime("CookAndRun.Cooking.PattyTrayStock").GetProperty("Instance").GetValue(null);
    static void Deposit(int count)
    {
        var inventory = new KitchenInventoryState(8);
        for (int i = 0; i < count; i++) Assert.IsTrue(inventory.TryAdd(FoodItem.CookedPatty));
        Assert.AreEqual(count, Call(Stock, "Deposit", inventory)); Call(Stock, "NotifyChanged");
    }
    static IEnumerator Until(Func<bool> condition, float seconds = 40)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        Assert.IsTrue(condition(), "Stage 4 진입/플레이 준비 시간 초과");
    }
    static IEnumerator Direct(string scene)
    { var operation = SceneManager.LoadSceneAsync(scene); while (!operation.isDone) yield return null; }
    static IEnumerator Ready(string scene) => Until(() => SceneManager.GetActiveScene().name == scene &&
        !GameFlowController.EnsureExists().IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive && !GameplayLoadingBridge.IsSceneLoading);
    static bool IsKitchenReady() => SceneManager.GetActiveScene().name == "Kitchen" &&
        !GameplayLoadingBridge.IsTransitionActive && GameFlowController.Instance.CanAcceptActions && Stage1Run.Instance?.Batch?.OrderIds.Length == 3;

    [UnityTest] public IEnumerator Stage4ButtonUsesExistingLoadingVisitsStartAndPreservesRunIntoPlayableKitchen()
    {
        yield return new EnterPlayMode(); yield return SelectionJourney(); yield return new ExitPlayMode();
    }
    static IEnumerator SelectionJourney()
    {
        Application.runInBackground = true; Assert.IsNotNull(GameplayLoadingBridge.SceneLoader);
        yield return Direct("Stage_Select"); yield return Ready("Stage_Select");
        var flow = GameFlowController.Instance;
        foreach (string name in new[] { "Stage_Select", "Stage4_Start", "Kitchen" })
            Assert.IsTrue(Application.CanStreamedLevelBeLoaded(name), "빌드 등록: " + name);
        Assert.IsFalse(flow.HasRun); Assert.IsTrue(flow.IsStageUnlocked(4)); Assert.IsFalse(flow.IsStageUnlocked(5));
        Assert.IsFalse(flow.ContinueStage4StartToKitchen());
        long wallet = flow.Session.Wallet;
        var button = GameObject.Find("Stage4Button").GetComponent<Button>(); Assert.IsTrue(button.IsInteractable());
        var trace = new List<string> { "Stage_Select" };
        int startChapter = -1, startRun = -1, kitchenRun = -1;
        double startElapsed = -1; SessionState startState = SessionState.Playing;
        CanvasGroup loadingOverlay = null;
        bool startWindowActive = false, startSceneExposed = false;
        UnityEngine.Events.UnityAction<Scene, LoadSceneMode> observed = (scene, mode) =>
        {
            trace.Add(scene.name);
            if (scene.name == "Stage4_Start")
            {
                startChapter = flow.Session.ChapterNumber; startRun = flow.Session.RunId;
                startElapsed = flow.Session.ElapsedSeconds; startState = flow.Session.State;
                startWindowActive = scene.GetRootGameObjects().Single(root => root.name == "StageSelectionCanvas").activeInHierarchy;
                loadingOverlay = GameObject.Find("LoadingCanvas")?.GetComponent<CanvasGroup>();
            }
            if (scene.name == "Kitchen") kitchenRun = flow.Session.RunId;
        };
        SceneManager.sceneLoaded += observed;
        try
        {
            button.onClick.Invoke(); int selectedRun = flow.Session.RunId;
            Assert.AreEqual(4, flow.Session.ChapterNumber); Assert.IsTrue(flow.IsSwitchingScene);
            Assert.IsFalse(flow.TrySelectStage(4)); Assert.IsFalse(flow.ContinueStage4StartToKitchen());
            yield return Until(() =>
            {
                if (SceneManager.GetActiveScene().name == "Stage4_Start" && (loadingOverlay == null || loadingOverlay.alpha < 1))
                    startSceneExposed = true;
                return IsKitchenReady();
            });
            Assert.IsFalse(startWindowActive);
            Assert.IsFalse(startSceneExposed);
            Assert.IsNotNull(loadingOverlay); Assert.AreEqual(0f, loadingOverlay.alpha);
            CollectionAssert.AreEqual(new[] { "Stage_Select", "Stage4_Start", "Kitchen" }, trace);
            Assert.AreEqual(4, startChapter); Assert.AreEqual(SessionState.Ready, startState); Assert.AreEqual(0, startElapsed);
            Assert.AreEqual(selectedRun, startRun); Assert.AreEqual(selectedRun, kitchenRun); Assert.AreEqual(selectedRun, flow.Session.RunId);
            Assert.AreEqual(4, flow.Session.ChapterNumber); Assert.AreEqual(4, GameplayLoadingBridge.CurrentChapterNumber);
            Assert.AreEqual(wallet, flow.Session.Wallet); Assert.IsTrue(flow.Stage1Mode); Assert.IsFalse(flow.TutorialMode);
            Assert.IsFalse(flow.IsStage1OpeningPending); Assert.IsFalse(flow.IsStage2OpeningPending); Assert.IsFalse(flow.IsStage3OpeningPending);
            Assert.AreEqual(SessionState.Playing, flow.Session.State); Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(flow.ContinueStage4StartToKitchen()); Assert.AreEqual(selectedRun, flow.Session.RunId);
            Assert.AreEqual(4, Stage1Run.Instance.StageNumber);
            Assert.AreEqual(1, Object.FindObjectsByType<Stage1Run>(FindObjectsSortMode.None).Length);
            Assert.IsNull(Find("CookAndRun.Opening.Stage3Opening"));
            var movement = Find("PlayerMovement"); Assert.IsNotNull(movement); Assert.IsTrue(((Behaviour)movement).enabled);
            var work = Find("CookAndRun.Cooking.KitchenTraySabotage"); Assert.IsNotNull(work);
            Assert.IsFalse((bool)Read(work, "IsPerforming")); Deposit(2); yield return new WaitForSeconds(.15f);
            Assert.IsFalse((bool)Read(work, "IsPerforming"));
            Deposit(1); yield return Until(() => (bool)Read(work, "IsPerforming"));
            Assert.AreEqual(4, flow.Session.ChapterNumber);
            yield return Until(() => (bool)Read(work, "HasOverturned"), 12);
            Assert.AreEqual(0, Read(Stock, "Count")); Assert.AreEqual(1, Read(work, "spillsThisAttempt"));
            yield return Until(() => !(bool)Read(work, "IsPerforming"), 8);
            Assert.AreEqual(selectedRun, flow.Session.RunId);
            string directory = "UserSettings/Stage4StartVerification"; System.IO.Directory.CreateDirectory(directory);
            System.IO.File.WriteAllText(directory + "/SelectionRoute.txt", string.Join(" → ", trace) +
                "\nStage4_Start: chapter=" + startChapter + ", state=" + startState + ", elapsed=" + startElapsed +
                "\nSame run=" + selectedRun + ", Kitchen chapter=" + flow.Session.ChapterNumber +
                "\nOrders=" + Stage1Run.Instance.Batch.OrderIds.Length + ", tray spills=" + Read(work, "spillsThisAttempt"));
        }
        finally { SceneManager.sceneLoaded -= observed; }
    }

    [UnityTest] public IEnumerator DirectStage4StartPreparesOnlyStage4AndAutomaticallyContinuesOnce()
    {
        yield return new EnterPlayMode(); yield return DirectJourney(); yield return new ExitPlayMode();
    }
    static IEnumerator DirectJourney()
    {
        Application.runInBackground = true; GameplayLoadingBridge.SceneLoader = Direct;
        var flow = GameFlowController.EnsureExists(); Assert.IsFalse(flow.HasRun);
        var trace = new List<string>();
        UnityEngine.Events.UnityAction<Scene, LoadSceneMode> observed = (scene, mode) => trace.Add(scene.name);
        SceneManager.sceneLoaded += observed;
        try
        {
            yield return Direct("Stage4_Start"); yield return Until(IsKitchenReady);
            CollectionAssert.AreEqual(new[] { "Stage4_Start", "Kitchen" }, trace);
            Assert.AreEqual(4, flow.Session.ChapterNumber); Assert.AreEqual(4, Stage1Run.Instance.StageNumber);
            Assert.IsTrue(flow.CanAcceptActions); Assert.IsNotNull(Find("CookAndRun.Cooking.KitchenTraySabotage"));
            int token = flow.Session.RunId;
            Assert.IsFalse(flow.ContinueStage4StartToKitchen()); yield return null;
            Assert.AreEqual(token, flow.Session.RunId); Assert.AreEqual(2, trace.Count);
            Assert.IsTrue(flow.ReturnToStageSelection()); yield return Ready("Stage_Select");
            Assert.IsFalse(flow.HasRun); Assert.IsFalse(flow.ContinueStage4StartToKitchen());
        }
        finally { SceneManager.sceneLoaded -= observed; }
    }
}
