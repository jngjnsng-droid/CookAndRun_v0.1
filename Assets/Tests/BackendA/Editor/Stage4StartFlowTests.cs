using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using EditorSession = UnityEditor.SessionState;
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
    const string PracticeSceneSetupKey = Scope + ".PracticeSceneSetup";

    [Serializable]
    sealed class SceneSetupSnapshot
    {
        public SceneSetup[] scenes;
    }

    [UnityTearDown]
    public IEnumerator StopPlay()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();

        string savedSetup = EditorSession.GetString(PracticeSceneSetupKey, string.Empty);
        if (string.IsNullOrEmpty(savedSetup)) yield break;

        EditorSession.EraseString(PracticeSceneSetupKey);
        var scenes = JsonUtility.FromJson<SceneSetupSnapshot>(savedSetup).scenes;
        if (scenes != null && scenes.Any(scene => scene.isLoaded && scene.isActive) &&
            scenes.All(scene => !string.IsNullOrEmpty(scene.path)))
            EditorSceneManager.RestoreSceneManagerSetup(scenes);
        else
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    }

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
        while (!condition() && Time.realtimeSinceStartup < end) {
            if(GameplayLoadingBridge.CurrentChapterNumber==4) {
                var opening=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(c=>c.GetType().Name=="Stage3Opening");
                opening?.GetType().GetMethod("Skip").Invoke(opening,null);
            }
            yield return null;
        }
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
        Assert.IsFalse(flow.HasRun); Assert.IsTrue(flow.IsStageUnlocked(4)); Assert.IsTrue(flow.IsStageUnlocked(5));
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
            Assert.AreEqual(4, startChapter); Assert.AreEqual(SessionState.Playing, startState); Assert.AreEqual(0, startElapsed);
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

    [UnityTest] public IEnumerator OpeningPracticeThenPlayingStartsStage4ChaseAndAllowsCapture()
    {
        var snapshot = new SceneSetupSnapshot { scenes = EditorSceneManager.GetSceneManagerSetup() };
        EditorSession.SetString(PracticeSceneSetupKey, JsonUtility.ToJson(snapshot));
        EditorSceneManager.OpenScene("Assets/Scenes/Practice.unity");
        yield return new EnterPlayMode();

        float previousDelta = Time.captureDeltaTime;
        try
        {
            Application.runInBackground = true;
            Time.captureDeltaTime = 1f / 60;
            yield return Until(() => SceneManager.GetActiveScene().name == "Stage4_Delivery" &&
                GameFlowController.EnsureExists().CanAcceptActions && Stage1Run.Instance?.Batch?.Delivery.BagCount == 3, 18);

            Assert.IsTrue(GameFlowController.Instance.IsDeliveryPractice);
            var delivery = Object.FindFirstObjectByType<Stage1DeliveryController>();
            var rival = Find("CookAndRun.Delivery.RivalDeliveryPursuit");
            Assert.IsNotNull(delivery);
            Assert.IsNotNull(rival);
            Camera.main.aspect = 16f / 9;
            yield return Until(() => (bool)Read(rival, "spawned"), 5);
            Assert.IsFalse((bool)Read(rival, "IsChasing"));
            var actor = (SpriteRenderer)Read(rival, "actor");
            Assert.IsTrue(actor.enabled);
            Assert.AreEqual("Park Stop 12", delivery.doors[(int)Read(Stage1Run.Instance, "RivalDeliveryStop")].name);
            delivery.Player.position = new Vector3(actor.transform.position.x - .25f, delivery.Player.position.y);
            Physics2D.SyncTransforms();
            yield return Until(() => (bool)Read(rival, "IsChasing"), 5);
            yield return Stage4RivalEventsTests.PressParkInteract(delivery, rival);
            Assert.IsTrue((bool)Read(rival, "IsBound"));
            yield return null;
            Stage3TugPlayTests.Capture("Stage4PracticeDirectCapture");
        }
        finally { Time.captureDeltaTime = previousDelta; }

        yield return new ExitPlayMode();
    }

    [UnityTest] public IEnumerator PracticeStartsStage4DeliveryWithBagsAndKeepsProgressSeparate()
    {
        yield return new EnterPlayMode();
        float previousDelta = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = .05f;
            Application.runInBackground = true;
            yield return Direct("Stage_Select");
            yield return Ready("Stage_Select");
            var flow = GameFlowController.Instance;
            var previousSession = flow.Session;
            long wallet = previousSession.Wallet;
            string saved = PlayerPrefs.GetString(PlayerProgressStore.DefaultKey);
            Assert.IsTrue(Application.CanStreamedLevelBeLoaded("Practice"));
            Assert.IsFalse(flow.IsStageCleared(4));

            var trace = new List<string>();
            void Observe(Scene scene, LoadSceneMode mode) => trace.Add(scene.name);
            SceneManager.sceneLoaded += Observe;
            try
            {
                yield return Direct("Practice");
                yield return Ready("Stage4_Delivery");
                yield return Until(() => flow.CanAcceptActions && Stage1Run.Instance?.Batch != null);
                var run = Stage1Run.Instance;
                Assert.IsTrue(flow.IsDeliveryPractice);
                Assert.IsTrue(run.practiceMode);
                Assert.AreEqual(4, flow.Session.ChapterNumber);
                Assert.AreEqual("Stage4_Delivery", run.DeliveryScene);
                Assert.AreEqual(3, run.Batch.OrderIds.Length);
                Assert.AreEqual(3, run.Batch.Delivery.BagCount);
                CollectionAssert.AreEqual(new[] { "Practice", "Stage4_Delivery" }, trace);
                StringAssert.Contains("연습 종료", run.hud.travelLabel.text);
                Assert.IsNull(GameObject.Find("LoadingCanvas"));

                Camera.main.aspect = 16f / 9;
                int firstAttempt = run.AttemptToken;
                yield return Until(() => GameplayLoadingBridge.IsStageFailure && GameObject.Find("FailureCanvas") != null);
                StringAssert.Contains($"{GameFlowController.Stage4RivalDeliverySeconds:0}초 안에", flow.Session.LastResult.FailureReason);
                var retry = GameObject.Find("FailureCanvas").GetComponentsInChildren<Button>()
                    .Single(button => button.name == "Retry");
                retry.onClick.Invoke();
                yield return Ready("Stage4_Delivery");
                Camera.main.aspect = 16f / 9;
                Assert.AreNotEqual(firstAttempt, run.AttemptToken);
                Assert.IsTrue(flow.IsDeliveryPractice);
                Assert.AreEqual(3, run.Batch.Delivery.BagCount);
                var delivery = Object.FindFirstObjectByType<Stage1DeliveryController>();
                var rival = Find("CookAndRun.Delivery.RivalDeliveryPursuit");
                Assert.IsNotNull(rival);
                yield return Until(() => (bool)Read(rival, "spawned"));
                var actor = (SpriteRenderer)Read(rival, "actor");
                int doorstep = Array.IndexOf(run.stageData.addresses, "12");
                Assert.That(actor.transform.position.x, Is.EqualTo(delivery.doors[doorstep].position.x - .5f).Within(.01f));
                delivery.Player.position = new Vector3(actor.transform.position.x - .6f, delivery.Player.position.y);
                yield return Until(() => (bool)Read(rival, "IsChasing"));

                // 주문에 맞춘 연습 봉투로 정산한 뒤 본편 저장이 유지되는지 확인한다.
                for (int i = 0; i < run.Batch.OrderIds.Length; i++)
                {
                    var order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);
                    int room = run.Batch.Rooms[i];
                    string bagId = run.Batch.Delivery.BagIds.Single(id =>
                        DeliveryJudge.CompareFood(order, run.Batch.Delivery.ReadBag(id).contents).Count == 0);
                    Assert.IsTrue(run.Batch.Delivery.TryDeliverAccepted(order.orderId, bagId, order.required,
                        run.Batch.Delivery.Revision, true, result => run.Settle(result, room, run.AttemptToken),
                        null, out var delivered, out var reason), reason);
                    Assert.IsTrue(delivered.Success);
                    flow.PublishStage1Settlement();
                }
                Assert.IsTrue(flow.Session.Stage4AwaitingCourierCapture);
                Assert.IsFalse(flow.IsStageClearPending);
                delivery.Player.position = new Vector3(actor.transform.position.x - .25f, delivery.Player.position.y);
                Physics2D.SyncTransforms();
                yield return Stage4RivalEventsTests.PressParkInteract(delivery, rival);
                yield return Until(() => flow.IsStageClearPending);
                Assert.Greater(flow.Session.Wallet, wallet);
                Assert.AreEqual(saved, PlayerPrefs.GetString(PlayerProgressStore.DefaultKey));
                yield return Until(() => run.hud.resultPanel.activeInHierarchy);
                run.hud.menu.onClick.Invoke();
                yield return Ready("Stage_Select");
                Assert.IsFalse(flow.IsDeliveryPractice);
                Assert.IsFalse(flow.IsStageCleared(4));
                Assert.AreSame(previousSession, flow.Session);
                Assert.AreEqual(wallet, flow.Session.Wallet);
                Assert.AreEqual(saved, PlayerPrefs.GetString(PlayerProgressStore.DefaultKey));
                CollectionAssert.AreEqual(new[] { "Practice", "Stage4_Delivery", "Stage4_Delivery", "Stage_Select" }, trace);
            }
            finally { SceneManager.sceneLoaded -= Observe; }
        }
        finally { Time.captureDeltaTime = previousDelta; }
        yield return new ExitPlayMode();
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
