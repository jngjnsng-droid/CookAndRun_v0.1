using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class StartGameChoiceTests
{
    [SetUp] public void SaveProfile()
    {
        TutorialTestActions.BeginSavedProfile(nameof(StartGameChoiceTests), 3);
        new PlayerProgressStore().Save(12345, 3, new Dictionary<string, int> { { "grill-upgrade", 2 } });
    }
    [TearDown] public void RestoreProfile() => TutorialTestActions.EndSavedProfile(nameof(StartGameChoiceTests));

    [UnityTest]
    public IEnumerator MenuSeparatesFreshAndContinueAndOnlyConfirmedFreshResetsProgress()
    {
        yield return new EnterPlayMode();
        yield return Journey();
        yield return new ExitPlayMode();
    }
    static IEnumerator Journey()
    {
        var operation = SceneManager.LoadSceneAsync("MainPlay");
        while (!operation.isDone) yield return null;
        yield return null;
        var flow = GameFlowController.EnsureExists();
        Assert.IsFalse(flow.HasRun);
        Assert.IsTrue(flow.CanContinueGame);
        var managerType = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("MainPlayMenuManager")).First(t => t != null);
        var manager = Object.FindFirstObjectByType(managerType);
        Assert.IsNotNull(manager, "MainPlay의 MenuManager가 로드되어야 한다.");
        managerType.GetMethod("GameStart").Invoke(manager, null);
        var fresh = GameObject.Find("StartGameChoices/Choices/Fresh").GetComponent<Button>();
        var resume = GameObject.Find("StartGameChoices/Choices/Continue").GetComponent<Button>();
        var back = GameObject.Find("StartGameChoices/Choices/Back").GetComponent<Button>();
        Assert.IsTrue(resume.interactable);
        fresh.onClick.Invoke();
        Assert.AreEqual(12345, flow.Session.Wallet, "초기화 확인 전에는 저장을 보존한다.");
        Assert.IsFalse(resume.gameObject.activeSelf);
        var name = GameObject.Find("StartGameChoices/Choices/PlayerName").GetComponent<InputField>();
        Assert.IsFalse(fresh.interactable);
        fresh.onClick.Invoke();
        Assert.IsFalse(flow.HasRun);
        Assert.AreEqual(12345, flow.Session.Wallet);
        Assert.AreEqual("버거 셰프", flow.PlayerName);
        name.text = "취소할 이름";
        back.onClick.Invoke();
        Assert.IsTrue(resume.gameObject.activeSelf);
        Assert.AreEqual("버거 셰프", flow.PlayerName);
        Assert.AreEqual(12345, flow.Session.Wallet);
        var loader = GameplayLoadingBridge.SceneLoader;
        string requested = null;
        GameplayLoadingBridge.SceneLoader = scene => Remember(scene, s => requested = s);
        try
        {
            Assert.IsTrue(flow.ContinueSavedGame());
            Assert.AreEqual("Stage_Select", requested);
            Assert.AreEqual(12345, flow.Session.Wallet);
            Assert.IsTrue(flow.IsStageCleared(1));
            Assert.IsFalse(flow.StartFreshTutorial(), "전환 중에는 저장을 초기화하지 않는다.");
            while (flow.IsSwitchingScene) yield return null;
            fresh.onClick.Invoke(); // 다시 초기화 확인
            name.text = "  하늘  ";
            Assert.IsTrue(fresh.interactable);
            fresh.onClick.Invoke(); // 확정
            Assert.AreEqual("Stage1_Start", requested);
            Assert.IsTrue(flow.TutorialMode);
            Assert.AreEqual(flow.Settings.initialWallet, flow.Session.Wallet);
            Assert.IsFalse(flow.IsStageCleared(0));
            Assert.AreEqual(0, flow.Session.PurchaseLevels.Count);
            var saved = new PlayerProgressStore().Load(-1, PlayerPrefs.GetInt("CookAndRun.ClearedStages", 0));
            Assert.AreEqual(flow.Settings.initialWallet, saved.Wallet);
            Assert.AreEqual(0, saved.ClearedStages);
            Assert.AreEqual(0, saved.Purchases.Count);
            Assert.AreEqual("하늘", saved.PlayerName);
            Assert.AreEqual("하늘", flow.PlayerName);
            while (flow.IsSwitchingScene) yield return null;
            Assert.IsTrue(flow.ContinueSavedGame());
            Assert.AreEqual("Kitchen", requested, "실행 중 회차는 재개한다.");
            while (flow.IsSwitchingScene) yield return null;
            Object.Destroy(flow.gameObject); yield return null;
            flow = GameFlowController.EnsureExists();
            Assert.IsTrue(flow.ContinueSavedGame());
            Assert.AreEqual("Stage1_Start", requested, "저장된 튜토리얼이 미완료면 튜토리얼로 돌아간다.");
            Assert.AreEqual("하늘", flow.PlayerName);
            while (flow.IsSwitchingScene) yield return null;
            Object.Destroy(flow.gameObject); yield return null;
            PlayerPrefs.DeleteKey(PlayerProgressStore.DefaultKey); PlayerPrefs.DeleteKey("CookAndRun.ClearedStages");
            flow = GameFlowController.EnsureExists();
            Assert.IsFalse(flow.CanContinueGame);
            Assert.IsFalse(flow.ContinueSavedGame());
        }
        finally { GameplayLoadingBridge.SceneLoader = loader; }
    }
    static IEnumerator Remember(string scene, Action<string> capture) { capture(scene); yield return null; }
}
