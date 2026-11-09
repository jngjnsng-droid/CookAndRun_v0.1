using System;
using System.Collections;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class TutorialCompletionAndKnockTests
{
    [SetUp] public void PrepareSavedProfile()=>TutorialTestActions.BeginSavedProfile(nameof(TutorialCompletionAndKnockTests),0);
    [TearDown] public void RestoreSavedProfile()=>TutorialTestActions.EndSavedProfile(nameof(TutorialCompletionAndKnockTests));
    static IEnumerator Load(string scene){var op=SceneManager.LoadSceneAsync(scene);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> condition)
    {
        float end=Time.realtimeSinceStartup+40;
        while(!condition() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(condition(),"진행/씬 준비 시간 초과");
    }
    [UnityTest] public IEnumerator ClearBadgeRequiresAcceptedSuccessAndSurvivesRepeatVisit()
    {
        yield return new EnterPlayMode();yield return ClearJourney();yield return new ExitPlayMode();
    }
    static IEnumerator ClearJourney()
    {
        GameplayLoadingBridge.SceneLoader=Load;var flow=GameFlowController.EnsureExists();
        Assert.IsFalse(flow.TutorialCleared);Assert.IsTrue(flow.StartTutorialGame());yield return TutorialTestActions.AcceptBriefing();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
        int token=flow.Session.RunId;long wallet=flow.Session.Wallet;
        Assert.IsFalse(flow.CompleteTutorialStage(token,0));Assert.IsFalse(flow.TutorialCleared);
        Assert.IsTrue(flow.ReportTutorialDelivery(token,false));Assert.IsTrue(flow.TryFinishCustomerReaction());
        Assert.IsFalse(flow.CompleteTutorialStage(token,0));Assert.IsFalse(flow.TutorialCleared);
        Assert.IsTrue(flow.PrepareTutorialRetry(token));Assert.IsTrue(flow.ReportTutorialDelivery(token,true));
        Assert.IsFalse(flow.CompleteTutorialStage(token,0),"반응 확인 전 미완료");
        Assert.IsTrue(flow.TryFinishCustomerReaction());Assert.IsFalse(flow.CompleteTutorialStage(token+1,0));
        Assert.IsTrue(flow.CompleteTutorialStage(token,0));Assert.IsTrue(flow.TutorialCleared);
        Assert.IsFalse(flow.IsStageCleared(1),"튜토리얼 성공은 Stage1 클리어를 저장하지 않는다.");
        Assert.IsFalse(flow.CompleteTutorialStage(token,0),"완료 중복 거부");
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        yield return null;
        var screen=Object.FindFirstObjectByType<StageSelectionScreen>();
        Assert.IsNotNull(screen.tutorialClearBadge);Assert.IsTrue(screen.tutorialClearBadge.activeSelf);
        Assert.IsTrue(GameObject.Find("Stage0Button").GetComponent<Button>().interactable);
        var badge=(RectTransform)screen.tutorialClearBadge.transform;
        var stage=(RectTransform)GameObject.Find("Stage0Button").transform;
        Assert.Greater(badge.position.y,stage.position.y,"clear ribbon is above the stage number");
        Assert.AreEqual(new Vector2(150,58),badge.sizeDelta,"Stage1 브랜치의 작은 리본 크기를 사용한다.");
        Assert.AreEqual(.56f,stage.GetComponent<Button>().colors.normalColor.r,.001f);
        Assert.AreEqual(1f,GameObject.Find("Stage1Button").GetComponent<Button>().colors.normalColor.r,.001f,"미클리어 Stage1은 기본 밝기다.");
        Assert.IsTrue(badge.GetComponentsInChildren<Graphic>().All(g=>!g.raycastTarget),"clear badge cannot block stage selection");
        Assert.AreEqual(wallet,flow.Session.Wallet);
        Capture("TutorialCleared");
        yield return TutorialTestActions.AcceptStageIntroduction();
        Assert.IsTrue(flow.TrySelectStage(0));yield return TutorialTestActions.AcceptBriefing();
        yield return Until(()=>SceneManager.GetActiveScene().name=="Kitchen" && flow.CanAcceptActions);
        Assert.IsTrue(flow.TutorialCleared,"튜토리얼 재플레이는 기존 클리어 기록을 지우지 않음");
        Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene);
        yield return null;Assert.IsTrue(Object.FindFirstObjectByType<StageSelectionScreen>().tutorialClearBadge.activeSelf);
    }
    [Test] public void KnockActionContainsTwoSeparatedDryTaps()
    {
        var pair=Resources.Load<AudioClip>("Audio/CookAndRun/14-knock");
        var tap=Resources.Load<AudioClip>("Audio/CookAndRun/21-knock-tap");
        Assert.IsNotNull(pair);Assert.IsNotNull(tap);
        Assert.That(pair.length,Is.EqualTo(.39f).Within(.01f));Assert.That(tap.length,Is.EqualTo(.15f).Within(.01f));
        Assert.IsTrue(pair.LoadAudioData());var data=new float[pair.samples*pair.channels];Assert.IsTrue(pair.GetData(data,0));
        Func<float,float,float> peak=(from,to)=>data.Skip((int)(from*pair.frequency)).Take((int)((to-from)*pair.frequency)).Max(x=>Mathf.Abs(x));
        Assert.Greater(peak(0,.08f),.3f);Assert.Less(peak(.16f,.23f),.001f);Assert.Greater(peak(.24f,.32f),.3f);
    }
    [UnityTest] public IEnumerator FirstPersonKnockUsesOneTapAtEachOfTwoContacts()
    {
        yield return new EnterPlayMode();yield return KnockJourney();yield return new ExitPlayMode();
    }
    static IEnumerator KnockJourney()
    {
        yield return Load("Tutorial_delivery");yield return null;yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();
        Assert.IsNotNull(c);Assert.IsNotNull(c.playerBody);
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;
        c.SendMessage("OpenOrder");yield return null;
        Assert.IsTrue(c.ExecuteCall(DeliveryAction.Knock));Assert.IsFalse(c.ExecuteCall(DeliveryAction.Knock));
        yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
        var p=c.firstPerson;
        Assert.AreEqual(2,p.KnockContacts);Assert.AreSame(Resources.Load<AudioClip>("Audio/CookAndRun/21-knock-tap"),p.knockSound);
        if(Application.isBatchMode)Assert.IsTrue(p.audioSource.mute);
    }
    static void Capture(string name)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        type.GetMethod("CaptureScene").Invoke(null,new object[]{"UserSettings/TutorialCompletionValidation/"+name+".png",1280,720});
    }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        GameplayLoadingBridge.SceneLoader=null;
        if(Application.isPlaying)yield return new ExitPlayMode();
    }
}
