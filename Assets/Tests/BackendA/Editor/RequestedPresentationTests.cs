using System;
using System.Collections;
using System.Linq;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class RequestedPresentationTests
{
    [SetUp] public void PrepareSavedProfile()=>TutorialTestActions.BeginSavedProfile(nameof(RequestedPresentationTests),1);
    [TearDown] public void RestoreSavedProfile()=>TutorialTestActions.EndSavedProfile(nameof(RequestedPresentationTests));
    [Test] public void GuideRequiresRealActionsAndRemembersFoodAlreadyMoved()
    {
        var guide=new TutorialGuideState();
        Assert.AreEqual(TutorialGuideStep.ReadOrder,guide.Step);
        Assert.IsTrue(guide.Observe(new TutorialGuideObservation {orderChecked=true}));
        Assert.IsFalse(guide.Observe(new TutorialGuideObservation()));
        Assert.IsFalse(guide.Observe(new TutorialGuideObservation {walkedDistance=double.NaN}));
        Assert.IsTrue(guide.Observe(new TutorialGuideObservation {walkedDistance=1}));
        Assert.AreEqual(TutorialGuideStep.Run,guide.Step);
        Assert.IsFalse(guide.Observe(new TutorialGuideObservation {walkedDistance=100}));
        Assert.IsTrue(guide.Observe(new TutorialGuideObservation {ranDistance=1}));
        Assert.AreEqual(TutorialGuideStep.StageRules,guide.Step);
        Assert.IsFalse(guide.Observe(new TutorialGuideObservation {cookedPatties=1}));
        Assert.IsTrue(guide.Observe(new TutorialGuideObservation {rulesRead=true}));
        Assert.IsFalse(guide.Observe(new TutorialGuideObservation {cookedPatties=1,holdCurrentCard=true}));
        // 안내 읽는 사이 패티를 트레이로 옮겨도 이미 수행한 굽기/회수 기록은 보존한다.
        Assert.IsTrue(guide.Observe(new TutorialGuideObservation {trayPatties=1}));
        Assert.IsTrue(guide.Observe(new TutorialGuideObservation()));
        Assert.IsFalse(guide.Observe(new TutorialGuideObservation()));
        Assert.IsFalse(guide.Observe(new TutorialGuideObservation {fries=1,drinks=1}));
        Assert.IsTrue(guide.Observe(new TutorialGuideObservation {friesStarted=true}));
        Assert.IsTrue(guide.Observe(new TutorialGuideObservation {drinks=1}));
        Assert.AreEqual(TutorialGuideStep.ReturnToFryer,guide.Step);
        Assert.IsFalse(guide.Observe(new TutorialGuideObservation {atFryer=true}));
        Assert.IsFalse(guide.Observe(new TutorialGuideObservation {friesBurnt=true}));
        Assert.IsTrue(guide.Observe(new TutorialGuideObservation {atFryer=true,friesBurnt=true}));
        Assert.AreEqual(TutorialGuideStep.RetryFries,guide.Step);
        Assert.IsTrue(guide.Observe(new TutorialGuideObservation {fries=1}));
        Assert.IsTrue(guide.Observe(new TutorialGuideObservation {burgers=1}));
        Assert.IsFalse(guide.Observe(new TutorialGuideObservation {packingFoods=2}));
        Assert.IsTrue(guide.Observe(new TutorialGuideObservation {packingFoods=3}));
        Assert.IsTrue(guide.Observe(new TutorialGuideObservation {packedBags=1}));
        Assert.IsFalse(guide.Observe(new TutorialGuideObservation()));
        Assert.IsTrue(guide.Observe(new TutorialGuideObservation {deliverySucceeded=true}));
        Assert.AreEqual(TutorialGuideStep.Complete,guide.Step);
        guide.RestartCooking();Assert.AreEqual(TutorialGuideStep.CookPatty,guide.Step);
        Assert.IsFalse(guide.Observe(new TutorialGuideObservation()));
        guide.Reset();Assert.AreEqual(TutorialGuideStep.ReadOrder,guide.Step);
    }
    [Test] public void SavedPauseButtonsHaveOneActionAndFitInsideWindow()
    {
        var prefab=Resources.Load<GameObject>("GlobalPauseMenu");
        var choices=prefab.transform.Find("PausePanel/Choices");
        var window=(RectTransform)choices.Find("Window");
        string[] actions={"ResumeGame","RetryCurrentStage","SelectStage","OpenSettings","MainMenu","QuitGame"};
        RectTransform previous=null;
        for(int i=0;i<actions.Length;i++)
        {
            var button=choices.Find("PauseChoice"+i).GetComponent<Button>();
            Assert.AreEqual(1,button.onClick.GetPersistentEventCount());
            Assert.AreEqual(actions[i],button.onClick.GetPersistentMethodName(0));
            var rect=(RectTransform)button.transform;
            Assert.Greater(rect.anchoredPosition.y-rect.sizeDelta.y/2,-window.sizeDelta.y/2);
            Assert.Less(rect.anchoredPosition.y+rect.sizeDelta.y/2,window.sizeDelta.y/2);
            Assert.Less(rect.sizeDelta.x,window.sizeDelta.x);
            Assert.That(rect.sizeDelta.x/rect.sizeDelta.y,Is.EqualTo(444f/68f).Within(.02f));
            if(previous!=null)Assert.Greater(previous.anchoredPosition.y-previous.sizeDelta.y/2,rect.anchoredPosition.y+rect.sizeDelta.y/2);
            previous=rect;
        }
    }
    static Type Type(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Presentation."+name)).First(t=>t!=null);
    static Component Find(string name)=>(Component)Object.FindFirstObjectByType(Type(name));
    static object Get(object obj,string name)=>obj.GetType().GetField(name).GetValue(obj);
    static object Call(object obj,string name)=>obj.GetType().GetMethod(name).Invoke(obj,null);
    [UnityTest] public IEnumerator FullHeightMapPansUnderFixedControlsAndPausePreservesClock()
    {
        yield return new EnterPlayMode();
        yield return Journey();
        yield return new ExitPlayMode();
    }
    static void Capture(string name)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        type.GetMethod("CaptureScene").Invoke(null,new object[]{System.IO.Path.Combine(System.IO.Path.GetTempPath(),"CookAndRun-RequestedPresentation",name+".png"),1920,1080});
        Canvas.ForceUpdateCanvases();
        var scroll=Find("StageMapScroller");if(scroll!=null)scroll.SendMessage("Update");
    }
    static void Escape(Component menu)
    {
        var settings=InputSystem.settings;var previousBackground=settings.backgroundBehavior;var previousEditor=settings.editorInputBehaviorInPlayMode;
        var previousKeyboard=Keyboard.current;var keyboard=InputSystem.AddDevice<Keyboard>();
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.EnableDevice(keyboard);keyboard.MakeCurrent();
        try
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));InputSystem.Update();
            Assert.IsTrue(keyboard.escapeKey.wasPressedThisFrame);menu.SendMessage("Update");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);if(previousKeyboard!=null&&previousKeyboard.added)previousKeyboard.MakeCurrent();
            settings.backgroundBehavior=previousBackground;settings.editorInputBehaviorInPlayMode=previousEditor;
        }
    }
    static IEnumerator Journey()
    {
        Application.runInBackground=true;
        GameplayLoadingBridge.SceneLoader=DirectLoad;
        var flow=GameFlowController.EnsureExists();
        Assert.IsTrue(flow.ReturnToStageSelection());yield return Ready("Stage_Select");
        Canvas.ForceUpdateCanvases();yield return null;
        Assert.IsNull(GameObject.Find("BackToMenu"));Assert.IsNull(GameObject.Find("Hint"));Assert.IsNull(GameObject.Find("StageAvailability"));
        Assert.IsNotNull(GameObject.Find("Stage0Button"));
        Capture("MapLeft");
        var scroller=Find("StageMapScroller");Assert.IsNotNull(scroller);
        var map=(RectTransform)Get(scroller,"map");var viewport=(RectTransform)Get(scroller,"viewport");
        Assert.AreEqual(viewport.rect.height,map.rect.height,.1f);Assert.Greater(map.rect.width,viewport.rect.width);
        var title=GameObject.Find("StageSelectionTitle").GetComponent<RectTransform>();Vector3 titlePosition=title.position;
        var shop=GameObject.Find("ShopButton").GetComponent<RectTransform>();Vector3 shopPosition=shop.position;
        Assert.AreEqual(Vector2.zero,shop.anchorMin);
        for(int i=0;i<5;i++)Call(scroller,"MoveRight");
        yield return new WaitForSecondsRealtime(1);
        float max=(float)scroller.GetType().GetProperty("MaximumOffset").GetValue(scroller);
        Assert.That(map.anchoredPosition.x,Is.EqualTo(-max).Within(2));
        Assert.AreEqual(titlePosition,title.position);Assert.AreEqual(shopPosition,shop.position);
        Capture("MapRight");
        for(int i=0;i<5;i++)Call(scroller,"MoveLeft");yield return new WaitForSecondsRealtime(1);
        Assert.That(map.anchoredPosition.x,Is.EqualTo(0).Within(2));
        var menu=Find("GlobalPauseMenu");Assert.IsNotNull(menu);
        Escape(menu);yield return null;
        Assert.IsFalse(flow.IsSystemMenuOpen,"스테이지 선택 화면에서는 ESC 메뉴를 열지 않는다.");
        Assert.IsTrue(flow.TrySelectStage(0));yield return TutorialTestActions.AcceptBriefing();yield return Ready("Kitchen");yield return Until(()=>flow.CanAcceptActions);
        Escape(menu);yield return Until(()=>((GameObject)Get(menu,"panel")).activeSelf);
        Assert.IsTrue(flow.IsSystemMenuOpen);Assert.AreEqual(0,Time.timeScale);
        var choices=(GameObject)Get(menu,"choices");
        CollectionAssert.AreEquivalent(new[]{"게임 재개","스테이지 재도전","스테이지 선택","환경설정","메인메뉴","게임 종료"},choices.GetComponentsInChildren<Button>().Select(b=>b.GetComponentInChildren<Text>().text).ToArray());
        Assert.IsNotNull(Get(menu,"blurMaterial"));
        Capture("PauseMenu");
        choices.transform.Find("PauseChoice3").GetComponent<Button>().onClick.Invoke();Assert.IsTrue(((GameObject)Get(menu,"settingsPanel")).activeSelf);
        Capture("EnvironmentSettings");
        Call(menu,"CloseSettings");choices.transform.Find("PauseChoice0").GetComponent<Button>().onClick.Invoke();Assert.IsFalse(flow.IsSystemMenuOpen);Assert.AreEqual(1,Time.timeScale);
        Assert.IsTrue(flow.TutorialMode);Assert.AreEqual(TutorialGuideStep.ReadOrder,flow.TutorialGuide.Step);
        yield return Until(()=>((GameObject)Get(Find("GuidedKitchenTutorial"),"panel")).activeSelf);
        Capture("TutorialGuide");
        double elapsed=flow.Session.ElapsedSeconds;Escape(menu);yield return Until(()=>((GameObject)Get(menu,"panel")).activeSelf);
        yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(elapsed,flow.Session.ElapsedSeconds,.001);
        Call(menu,"ResumeGame");yield return new WaitForSecondsRealtime(.2f);Assert.Greater(flow.Session.ElapsedSeconds,elapsed);
        Assert.IsNotNull(Find("GuidedKitchenTutorial"));
        int oldRun=flow.Session.RunId;
        Escape(menu);yield return Until(()=>((GameObject)Get(menu,"panel")).activeSelf);
        choices.transform.Find("PauseChoice1").GetComponent<Button>().onClick.Invoke();
        Assert.IsFalse(flow.IsSystemMenuOpen);
        yield return Until(()=>flow.Session.RunId!=oldRun && SceneManager.GetActiveScene().name=="Kitchen");
        yield return TutorialTestActions.AcceptBriefing();yield return Ready("Kitchen");
        Assert.IsTrue(flow.TutorialMode);
        Assert.AreEqual(TutorialGuideStep.ReadOrder,flow.TutorialGuide.Step);
        Assert.AreEqual(1,Time.timeScale);
        flow.ReturnToStageSelection();yield return Ready("Stage_Select");
        Assert.IsTrue(flow.TrySelectStage(1));yield return Ready("Kitchen");yield return Until(()=>flow.CanAcceptActions);
        var oldBatch=CookAndRun.Delivery.Stage1Run.Instance.Batch;
        oldRun=flow.Session.RunId;
        long wallet=flow.Session.Wallet;
        Escape(menu);yield return Until(()=>((GameObject)Get(menu,"panel")).activeSelf);
        choices.transform.Find("PauseChoice1").GetComponent<Button>().onClick.Invoke();
        Assert.IsFalse(flow.IsSystemMenuOpen);
        yield return Until(()=>flow.Session.RunId!=oldRun && SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
        Assert.AreEqual(1,flow.Session.ChapterNumber);
        Assert.AreEqual(wallet,flow.Session.Wallet);
        Assert.AreEqual(0,flow.Session.CompletedOrders);
        Assert.AreNotSame(oldBatch,CookAndRun.Delivery.Stage1Run.Instance.Batch);
        Assert.AreEqual(1,Time.timeScale);
        flow.ReturnToStageSelection();yield return Ready("Stage_Select");
    }
    static IEnumerator DirectLoad(string name){var op=SceneManager.LoadSceneAsync(name);while(!op.isDone)yield return null;}
    static IEnumerator Ready(string scene){yield return Until(()=>SceneManager.GetActiveScene().name==scene&&!GameFlowController.EnsureExists().IsSwitchingScene&&!GameplayLoadingBridge.IsTransitionActive);yield return null;}
    static IEnumerator Until(Func<bool> check){float end=Time.realtimeSinceStartup+40;while(!check()&&Time.realtimeSinceStartup<end)yield return null;Assert.IsTrue(check(),"시점/화면 준비 시간 초과");}
}
