using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Audio;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Flow = CookAndRun.Progression.GameFlowController;

public sealed class CookingStartAudioTests
{
    static Component Find(string name) => Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(c=>c.GetType().Name==name);
    static object Get(object target,string name) => target.GetType().GetField(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(target);
    static object Call(object target,string name,params object[] args) => target.GetType().GetMethod(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).Invoke(target,args);
    static int LastPlayed(SoundCue cue) => ((int[])Get(Object.FindFirstObjectByType<GameAudio>(),"playedFrames"))[(int)cue];
    static IEnumerator Load(string name)
    {
        var operation=SceneManager.LoadSceneAsync(name);
        while(!operation.isDone)yield return null;
        yield return null;
    }
    [UnityTest] public IEnumerator StartSoundsOnlyOnAcceptedEmptyToCookingTransitions()
    {
        yield return new EnterPlayMode();
        yield return Exercise(); // Play Mode 도메인 재로드 뒤에 지역 변수/클로저 생성.
        yield return new ExitPlayMode();
    }
    static IEnumerator Exercise()
    {
        yield return Load("MainPlay");yield return Load("Stage1_Start");
        float deadline=Time.realtimeSinceStartup+40;
        while((SceneManager.GetActiveScene().name!="Kitchen" || !Flow.Instance.CanAcceptActions) && Time.realtimeSinceStartup<deadline)yield return null;
        Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name);Assert.IsTrue(Flow.Instance.CanAcceptActions);
        yield return null;Stage1Run.Instance.hud.CloseOrders();
        var player=Find("PlayerMovement");var grill=Find("GrillSystem");var fryer=Find("FryerSystem");
        var slot=((Array)Get(grill,"slots")).GetValue(0);
        var model=(GrillSlotState)Get(slot,"model");
        player.transform.position=((Transform)Get(slot,"interactionPoint")).position;
        yield return null;
        long wallet=Flow.Instance.Session.Wallet;
        int completed=Flow.Instance.Session.CompletedOrders;
        Assert.IsTrue((bool)Call(grill,"TryInteract"));
        Assert.AreEqual(PattyState.Cooking,model.State);
        int first=Time.frameCount;
        Assert.AreEqual(first,LastPlayed(SoundCue.GrillStart));
        yield return null;
        Assert.IsFalse((bool)Call(grill,"TryInteract"));Assert.AreEqual(first,LastPlayed(SoundCue.GrillStart));
        model.Tick((float)Get(grill,"cookSeconds"), (float)Get(grill,"cookSeconds"), (float)Get(grill,"burnAfterSeconds"));
        Assert.AreEqual(PattyState.Cooked,model.State);
        Assert.IsTrue((bool)Call(grill,"TryInteract"));Assert.AreEqual(first,LastPlayed(SoundCue.GrillStart),"회수 시 시작음 금지");
        Flow.Instance.SetPaused(true);yield return null;
        Assert.IsFalse((bool)Call(grill,"TryInteract"));Assert.AreEqual(PattyState.Empty,model.State);
        Assert.AreEqual(first,LastPlayed(SoundCue.GrillStart));Flow.Instance.SetPaused(false);yield return null;
        Call(grill,"SetInputBlocked",true);
        Assert.IsFalse((bool)Call(grill,"TryInteract"));Call(grill,"SetInputBlocked",false);
        var frySlot=((Array)Get(fryer,"slots")).GetValue(0);
        var fryModel=(FryerSlotState)Get(frySlot,"state");
        player.transform.position=((Transform)Get(frySlot,"point")).position;yield return null;
        Assert.IsTrue((bool)Call(fryer,"TryInteract"));Assert.AreEqual(PattyState.Cooking,fryModel.State);
        first=Time.frameCount;Assert.AreEqual(first,LastPlayed(SoundCue.FryerStart));
        yield return null;
        Assert.IsFalse((bool)Call(fryer,"TryInteract"));Assert.AreEqual(first,LastPlayed(SoundCue.FryerStart));
        fryModel.Tick(fryModel.CookSeconds);Assert.AreEqual(PattyState.Cooked,fryModel.State);
        Assert.IsTrue((bool)Call(fryer,"TryInteract"));Assert.AreEqual(first,LastPlayed(SoundCue.FryerStart),"튀김 회수 시 시작음 금지");
        yield return null;
        Assert.IsTrue((bool)Call(fryer,"TryInteract"));first=Time.frameCount;
        fryModel.Tick(fryModel.CookSeconds+fryModel.BurnAfterSeconds+1);Assert.AreEqual(PattyState.Burnt,fryModel.State);
        yield return null;
        Assert.IsTrue((bool)Call(fryer,"TryInteract"));Assert.AreEqual(first,LastPlayed(SoundCue.FryerStart),"폐기 시 시작음 금지");
        player.transform.position=new Vector3(1000,1000,0);yield return null;
        Assert.IsFalse((bool)Call(fryer,"TryInteract"));Assert.IsFalse((bool)Call(grill,"TryInteract"));
        Assert.AreEqual(wallet,Flow.Instance.Session.Wallet);Assert.AreEqual(completed,Flow.Instance.Session.CompletedOrders);
    }
}
