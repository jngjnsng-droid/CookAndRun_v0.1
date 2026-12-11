using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class StageIntroductionTests
{
    const string Legacy="CookAndRun.ClearedStages";
    [SetUp] public void PreserveProfile()
    {
        foreach(var key in new[]{PlayerProgressStore.DefaultKey,Legacy}) {
            UnityEditor.SessionState.SetBool("StageIntro.Had."+key,PlayerPrefs.HasKey(key));
            UnityEditor.SessionState.SetString("StageIntro.Value."+key,key==Legacy?PlayerPrefs.GetInt(key).ToString():PlayerPrefs.GetString(key));
            PlayerPrefs.DeleteKey(key);
        }
        PlayerPrefs.Save();
    }
    [TearDown] public void RestoreProfile()
    {
        foreach(var key in new[]{PlayerProgressStore.DefaultKey,Legacy}) {
            if(!UnityEditor.SessionState.GetBool("StageIntro.Had."+key,false))PlayerPrefs.DeleteKey(key);
            else if(key==Legacy)PlayerPrefs.SetInt(key,int.Parse(UnityEditor.SessionState.GetString("StageIntro.Value."+key,"0")));
            else PlayerPrefs.SetString(key,UnityEditor.SessionState.GetString("StageIntro.Value."+key,""));
        }
        PlayerPrefs.Save();
    }
    static Type Runtime(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
    static Component Find(string name)=>(Component)Object.FindFirstObjectByType(Runtime(name));
    static object Read(object target,string name)=>target.GetType().GetProperty(name).GetValue(target);
    static IEnumerator Load(string scene){var op=SceneManager.LoadSceneAsync(scene);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> ready){float end=Time.realtimeSinceStartup+60;while(!ready()&&Time.realtimeSinceStartup<end)yield return null;Assert.IsTrue(ready(),"스테이지 소개/전환 준비 시간 초과");}
    static void Capture(string name,int width=1280,int height=720)
    {
        Runtime("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit").GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/StageIntroductionValidation/"+name+".png",width,height});
    }
    [Test] public void ProfilePreservesLongAmountsPurchasesAndMigratesClears()
    {
        var key="CookAndRun.StageIntroTest."+Guid.NewGuid();var store=new PlayerProgressStore(key);
        try {
            var fresh=store.Load(0,3);Assert.AreEqual(3,fresh.ClearedStages);Assert.AreEqual(0,fresh.Wallet);
            store.Save(long.MaxValue-100,7,new Dictionary<string,int>{{"grill-upgrade",2}});
            var restored=store.Load(0,0);Assert.AreEqual(long.MaxValue-100,restored.Wallet);Assert.AreEqual(7,restored.ClearedStages);Assert.AreEqual(2,restored.Purchases["grill-upgrade"]);
            store.Save(-400,1,new Dictionary<string,int>());Assert.AreEqual(-400,store.Load(0,0).Wallet);
            PlayerPrefs.SetString(key,"broken-json");Assert.AreEqual(123,store.Load(123,1).Wallet);
        } finally {PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();}
    }
    [Test] public void EarnedMoneySurvivesFailureRetryWithoutReusingSettlements()
    {
        var session=new GameSession(1000,true,new[]{new ChapterRules(1,10,20000)});
        Assert.IsTrue(session.StartChapter());int oldToken=session.RunId;
        Assert.IsTrue(session.TrySettleOrder(new OrderOutcome(oldToken,1,"earned-on-failure",8000)));
        session.AdvanceTime(10);Assert.IsFalse(session.LastResult.Passed);
        Assert.IsTrue(session.RetryChapter(true));Assert.AreEqual(9000,session.Wallet);Assert.AreEqual(0,session.ChapterRevenue);
        Assert.IsTrue(session.StartChapter());Assert.IsFalse(session.TrySettleOrder(new OrderOutcome(oldToken,1,"late-old-order",8000)));
        Assert.IsTrue(session.TrySettleOrder(new OrderOutcome(session.RunId,1,"new-order",8000)));Assert.AreEqual(17000,session.Wallet);
    }
    [UnityTest] public IEnumerator SuccessfulTutorialToursMapAndKeepsReplayWithPersistentEconomy()
    {
        yield return new EnterPlayMode();yield return Journey();yield return new ExitPlayMode();
    }
    static void Press(Component intro, Key key)
    {
        var originalSettings = InputSystem.settings;
        var settings = Object.Instantiate(originalSettings);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = settings;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();
        try
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            InputSystem.Update();
            Assert.IsTrue(keyboard[key].wasPressedThisFrame);
            intro.SendMessage("Update");
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = originalSettings;
            Object.Destroy(settings);
        }
    }
    static IEnumerator Journey()
    {
        Application.runInBackground=true;GameplayLoadingBridge.SceneLoader=Load;
        var flow=GameFlowController.EnsureExists();
        Assert.IsTrue(flow.IsStageUnlocked(0));Assert.IsTrue(flow.IsStageUnlocked(1));
        yield return Load("Stage_Select");yield return null;
        Assert.IsFalse(flow.StageIntroductionPending);Assert.IsFalse(flow.IsStageCleared(2));
        Assert.IsTrue(GameObject.Find("Stage2Button").GetComponent<Button>().interactable);
        Assert.IsTrue(flow.StartTutorialGame());yield return TutorialTestActions.AcceptBriefing();
        yield return Until(()=>flow.CanAcceptActions);
        int token=flow.Session.RunId;long before=flow.Session.Wallet;
        Assert.IsFalse(flow.CompleteTutorialStage(token,20000));
        Assert.IsTrue(flow.ReportTutorialDelivery(token,true));Assert.IsTrue(flow.TryFinishCustomerReaction());Assert.IsTrue(flow.CompleteTutorialStage(token,20000));
        Assert.IsTrue(flow.StageIntroductionPending);Assert.IsTrue(flow.IsStageUnlocked(1));Assert.IsTrue(flow.IsStageUnlocked(2));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select"&&!flow.IsSwitchingScene);
        yield return Until(()=>Find("CookAndRun.Presentation.StageSelectionIntroduction")!=null && (bool)Read(Find("CookAndRun.Presentation.StageSelectionIntroduction"),"IsTouring"));
        var intro=Find("CookAndRun.Presentation.StageSelectionIntroduction");var map=Find("CookAndRun.Presentation.StageMapScroller");
        Assert.IsFalse(GameObject.Find("Stage1Button").GetComponent<Button>().IsInteractable());
        Assert.IsFalse(flow.TrySelectStage(1));
        float maximumSeen=0;
        while((bool)Read(intro,"IsTouring")) {
            float offset=(float)Read(map,"Offset"),maximum=(float)Read(map,"MaximumOffset");
            maximumSeen=Mathf.Max(maximumSeen,maximum>0?offset/maximum:1);
            if(maximumSeen>.99f && maximumSeen<1.5f && GameObject.Find("StageIntroduction")!=null) {Capture("TourRight");maximumSeen=2;}
            yield return null;
        }
        Assert.GreaterOrEqual(maximumSeen,.99f);Assert.AreEqual(0,(float)Read(map,"Offset"),1);
        Assert.AreEqual(before,flow.Session.Wallet);Assert.IsFalse(flow.HasRun);
        Assert.AreEqual("stages",Read(intro,"CurrentPageId"));Capture("StageRules");Capture("StageRulesSmall",960,540);
        Assert.AreEqual("1~5", GameObject.Find("StageSteps").GetComponent<Text>().text);
        var button=(Button)Read(intro,"NextButton");
        var buttonRect = (RectTransform)button.transform;
        Assert.AreEqual(Vector2.right, buttonRect.anchorMin);
        Assert.Less(buttonRect.anchoredPosition.x, 0);
        Assert.Greater(buttonRect.anchoredPosition.y, 0);
        Press(intro, Key.Space);
        Assert.AreEqual("wallet",Read(intro,"CurrentPageId"));Capture("SavingsSmall",960,540);
        button.onClick.Invoke();Assert.AreEqual("shop",Read(intro,"CurrentPageId"));Capture("ShopPreviewSmall",960,540);
        StringAssert.Contains("상점 버튼을 눌러", GameObject.Find("StageIntroductionCard/Body").GetComponent<Text>().text);
        button.onClick.Invoke();Assert.AreEqual("journey",Read(intro,"CurrentPageId"));Capture("Encouragement");Capture("EncouragementSmall",960,540);
        StringAssert.Contains("계속하기",button.GetComponentInChildren<Text>().text);Press(intro, Key.Enter);yield return null;
        Assert.IsFalse(flow.StageIntroductionPending);Assert.IsTrue(GameObject.Find("Stage1Button").GetComponent<Button>().IsInteractable());
        Assert.IsFalse(flow.ConfirmStageIntroduction());
        GameObject.Find("ShopButton").GetComponent<Button>().onClick.Invoke();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Store"&&!flow.IsSwitchingScene);
        Assert.AreEqual(before, flow.Session.Wallet);
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select"&&!flow.IsSwitchingScene);
        Assert.IsTrue(flow.TrySelectStage(1));yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen"&&flow.CanAcceptActions&&flow.Stage1Mode);
        int attempt=flow.Session.RunId;var outcome=new OrderOutcome(attempt,1,"stage-intro-first",24000);
        Assert.IsTrue(flow.TrySettleStage1Order(outcome));Assert.IsFalse(flow.TrySettleStage1Order(outcome));Assert.AreEqual(before+24000,flow.Session.Wallet);
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select"&&!flow.IsSwitchingScene);
        Assert.IsTrue(flow.OpenStore());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Store"&&!flow.IsSwitchingScene);
        flow.Settings.shopItems=new[]{new ShopItemDefinition{id="intro-test-upgrade",price=1000,maxLevel=1}};
        Assert.IsTrue(flow.TryBuy("intro-test-upgrade"));Assert.IsFalse(flow.TryBuy("intro-test-upgrade"));
        long saved=flow.Session.Wallet;Assert.AreEqual(before+23000,saved);
        Assert.IsTrue(flow.ReturnToStageSelection());yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select"&&!flow.IsSwitchingScene);yield return null;
        Assert.IsFalse(flow.StageIntroductionPending);Capture("StageTwoUnlocked");
        Object.Destroy(flow.gameObject);yield return null;flow=GameFlowController.EnsureExists();
        Assert.AreEqual(saved,flow.Session.Wallet);Assert.AreEqual(1,flow.Session.GetPurchaseLevel("intro-test-upgrade"));Assert.IsTrue(flow.IsStageUnlocked(2));
        Assert.IsTrue(flow.TrySelectStage(1));yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen"&&flow.CanAcceptActions&&flow.Stage1Mode);
        Assert.AreEqual(saved,flow.Session.Wallet);Assert.AreEqual(1,flow.Session.GetPurchaseLevel("intro-test-upgrade"));
        Assert.IsTrue(flow.TrySettleStage1Order(new OrderOutcome(flow.Session.RunId,1,"stage-intro-replay",8000)));
        Assert.AreEqual(saved+8000,flow.Session.Wallet);
        Assert.IsTrue(flow.ReturnToStageSelection());yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select"&&!flow.IsSwitchingScene);
        Object.Destroy(flow.gameObject);yield return null;flow=GameFlowController.EnsureExists();Assert.AreEqual(saved+8000,flow.Session.Wallet);
        flow.ReturnToMenu();yield return Until(()=>!flow.IsSwitchingScene && SceneManager.GetActiveScene().name==flow.MenuSceneName);
        Assert.AreEqual(saved+8000,flow.Session.Wallet);Assert.IsTrue(flow.StartTutorialGame());Assert.AreEqual(saved+8000,flow.Session.Wallet);
        yield return TutorialTestActions.AcceptBriefing();
    }
}
