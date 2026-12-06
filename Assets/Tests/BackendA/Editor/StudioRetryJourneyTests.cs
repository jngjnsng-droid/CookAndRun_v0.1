using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class StudioRetryJourneyTests
{
    [SetUp] public void Save() => TutorialTestActions.BeginSavedProfile(nameof(StudioRetryJourneyTests));
    [TearDown] public void Restore() => TutorialTestActions.EndSavedProfile(nameof(StudioRetryJourneyTests));
    [UnityTearDown] public IEnumerator Leave() { if (Application.isPlaying) yield return new ExitPlayMode(); }

    [UnityTest]
    public IEnumerator DirectPlayRestartsFromPauseAndWrongHandoffRetriesFromFailure()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        foreach (var frame in StudioTestSteps.Frames(ExerciseRetries())) yield return frame;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator EditorStagePlayReachesFinalKitchenAndRetriesWithoutSaving()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        foreach(var frame in StudioTestSteps.Frames(ExerciseRetries(true)))yield return frame;
        yield return new ExitPlayMode();
    }

    static IEnumerator ExerciseRetries(bool editorStagePlay = false)
    {
        string saved = PlayerPrefs.GetString(PlayerProgressStore.DefaultKey, "");
        if(editorStagePlay) {
            yield return SceneManager.LoadSceneAsync("Stage_Select");
            yield return Until(() => GameFlowController.Instance != null && !GameplayLoadingBridge.IsLoading && !GameplayLoadingBridge.IsTransitionActive);
            Assert.IsTrue(GameFlowController.Instance.BeginEditorStagePlay(5));
        } else yield return SceneManager.LoadSceneAsync("Stage5_Start");
        yield return ConfirmGuide("Stage5_Kitchen");
        var flow = GameFlowController.Instance;
        int firstAttempt = flow.Session.RunId;
        Assert.IsFalse(flow.IsStageCleared(5));

        Assert.IsTrue(GameplayLoadingBridge.SetSystemMenuOpen(true));
        Assert.IsTrue(GameplayLoadingBridge.SetSystemMenuOpen(false));
        Assert.IsTrue(GameplayLoadingBridge.RetryCurrentStage());
        yield return ConfirmGuide("Stage5_Kitchen");
        var run = Stage1Run.Instance;
        int secondAttempt = run.AttemptToken;
        Assert.AreNotEqual(firstAttempt, secondAttempt);
        Assert.AreEqual(0, flow.Session.CompletedOrders);
        Assert.IsFalse(flow.IsStageCleared(5));

        var order = run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]);
        var bag = new Bag { id = "retry-bag", contents = order.expected };
        Assert.IsTrue(run.TryReceiveCookedBag(bag, secondAttempt));
        Assert.IsTrue(run.Travel(run.DeliveryScene));
        yield return ConfirmGuide(run.DeliveryScene);
        Assert.IsTrue(flow.RecordStudioEncounter(secondAttempt, 1));
        Assert.IsTrue(flow.ResolveStudioEncounter(secondAttempt, 1, true));
        var wrongPayment = order.payment == DeliveryPayment.Prepaid ? DeliveryPayment.Cash : DeliveryPayment.Prepaid;
        var delivery = run.Batch.Delivery;
        Assert.IsTrue(delivery.TryDeliverAccepted(order.orderId, bag.id, DeliveryAction.Hand, delivery.Revision, true,
            judged => run.Settle(judged, 101, secondAttempt), null, out _, out string problem, null, wrongPayment), problem);
        flow.PublishStage1Settlement();
        Assert.IsTrue(run.Ended);
        Assert.IsFalse(flow.Session.LastResult.Passed);
        long walletAfterFailure = flow.Session.Wallet;
        Assert.IsFalse(flow.IsStageCleared(5));
        yield return Until(() => GameObject.Find("FailureCanvas") != null);
        var retry = GameObject.Find("FailureCanvas").GetComponentsInChildren<Button>().Single(b => b.name == "Retry");
        Assert.IsTrue(retry.interactable);
        retry.onClick.Invoke();
        yield return ConfirmGuide("Stage5_Kitchen");
        Assert.AreNotEqual(secondAttempt, run.AttemptToken);
        Assert.AreEqual(walletAfterFailure, flow.Session.Wallet);
        Assert.AreEqual(0, run.Batch.Delivery.BagCount);
        Assert.AreEqual(0, flow.Session.CompletedOrders);
        Assert.AreEqual(1, flow.Session.StudioRace.RoomNumber);
        Assert.IsFalse(flow.ResolveStudioEncounter(secondAttempt, 1, true));
        Assert.IsNull(GameObject.Find("FailureCanvas"));

        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(() => SceneManager.GetActiveScene().name == "Stage_Select" &&
            !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.IsFalse(flow.HasRun);
        Assert.IsTrue(flow.IsStageUnlocked(5));
        Assert.IsFalse(flow.IsStageCleared(4));
        Assert.IsFalse(flow.IsStageCleared(5));
        if(editorStagePlay)Assert.AreEqual(saved, PlayerPrefs.GetString(PlayerProgressStore.DefaultKey, ""));
    }

    static IEnumerator ConfirmGuide(string scene)
    {
        yield return Until(() => SceneManager.GetActiveScene().name == scene &&
            (scene == "Stage5_Kitchen" || GameObject.Find("StudioRulesUnderstood") != null));
        // Test의 오프닝 대화에서 규칙을 이미 설명하므로 본편 주방 진입은 안내창을 다시 열지 않는다.
        if (scene != "Stage5_Kitchen")
            GameObject.Find("StudioRulesUnderstood").GetComponent<Button>().onClick.Invoke();
        yield return Until(() => GameFlowController.Instance.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        if (scene == "Stage5_Kitchen")
        {
            var presentation = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Single(c => c.GetType().Name == "Stage5KitchenPresentation");
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var bounds = (Bounds)presentation.GetType().GetField("fullBounds", flags).GetValue(presentation);
            var player = (Component)presentation.GetType().GetField("player", flags).GetValue(presentation);
            var settings = Resources.Load<ScriptableObject>("Stage5OpeningSettings");
            float start = (float)settings.GetType().GetField("chefStartX").GetValue(settings);
            Assert.That(player.transform.position.x, Is.EqualTo(Mathf.Lerp(bounds.min.x, bounds.max.x, start)).Within(.01f),
                "최초 시작과 재도전은 Test 오프닝에서 인계한 시작 위치를 사용해야 한다.");
        }
    }

    static IEnumerator Until(Func<bool> ready)
    {
        float deadline = Time.realtimeSinceStartup + 45;
        while (!ready() && Time.realtimeSinceStartup < deadline) {
            var opening=UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(c=>c.GetType().Name=="Stage5Opening");
            if(opening!=null)opening.GetType().GetMethod("Skip").Invoke(opening,null);
            yield return null;
        }
        Assert.IsTrue(ready(), "결승 재도전 대기 시간 초과 / " + SceneManager.GetActiveScene().name);
    }
}
