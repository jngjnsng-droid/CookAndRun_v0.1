using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Audio;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Feedback;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Flow = CookAndRun.Progression.GameFlowController;

public sealed class GameplayFeedbackTests
{
    [SetUp] public void PreserveProfile()=>TutorialTestActions.BeginSavedProfile(nameof(GameplayFeedbackTests));
    [TearDown] public void RestoreProfile()=>TutorialTestActions.EndSavedProfile(nameof(GameplayFeedbackTests));
    const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Cooking."+name)).First(t=>t!=null);
    static Component Find(string name) => Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(c=>c.GetType().Name==name);
    static object Get(object value,string name) => value.GetType().GetField(name,Fields).GetValue(value);
    static object Call(object value,string name,params object[] args) => value.GetType().GetMethod(name,Fields).Invoke(value,args);
    static int Played(SoundCue cue) => ((int[])Get(Object.FindFirstObjectByType<GameAudio>(),"playedFrames"))[(int)cue];
    static IEnumerator Load(string scene) { var op=SceneManager.LoadSceneAsync(scene);while(!op.isDone)yield return null;yield return null; }
    static IEnumerator Kitchen()
    {
        yield return Load("MainPlay");yield return Load("Stage1_Start");
        float end=Time.realtimeSinceStartup+40;
        while((SceneManager.GetActiveScene().name!="Kitchen"||!Flow.Instance.CanAcceptActions)&&Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(Flow.Instance.CanAcceptActions);Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name);
        if(Stage1HUD.OpeningOrderPending)Call(Find("KitchenOpening"),"CheckOrder");
        Stage1Run.Instance.hud.CloseOrders();yield return null;
    }
    static void Capture(string name,int width=1280,int height=720)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        type.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/FeedbackValidation/"+name+".png",width,height});
    }

    [Test] public void NewEffectsAreShortAudibleAndQuieterThanCookingStarts()
    {
        var names=(string[])typeof(GameAudio).GetField("Files",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        Assert.AreEqual(Enum.GetValues(typeof(SoundCue)).Length,names.Length);
        for(int i=(int)SoundCue.CookingReady;i<=(int)SoundCue.MenuOpen;i++) {
            var clip=Resources.Load<AudioClip>("Audio/CookAndRun/"+names[i]);Assert.IsNotNull(clip,names[i]);
            Assert.That(clip.length,Is.InRange(.08f,.8f));clip.LoadAudioData();
            var samples=new float[clip.samples*clip.channels];Assert.IsTrue(clip.GetData(samples,0));
            float peak=samples.Max(Mathf.Abs);Assert.That(peak,Is.InRange(.08f,.28f),names[i]);
            if(i>=(int)SoundCue.FootstepKitchen&&i<=(int)SoundCue.NpcStep)Assert.Less(peak,.15f);
        }
    }

    [Test] public void WarningClipsAreDistinctWithRoomForTheBackgroundMix()
    {
        var names=(string[])typeof(GameAudio).GetField("Files",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        var warnings=new[]{SoundCue.TeacherApproach7,SoundCue.TeacherApproach5,SoundCue.TimeWarning30};
        Assert.AreEqual(3,warnings.Select(cue=>names[(int)cue]).Distinct().Count());
        var lengths=warnings.Select(cue=>{
            var clip=Resources.Load<AudioClip>("Audio/CookAndRun/"+names[(int)cue]);
            Assert.IsNotNull(clip,cue.ToString());
            clip.LoadAudioData();
            var samples=new float[clip.samples*clip.channels];
            Assert.IsTrue(clip.GetData(samples,0));
            var peakRange=cue==SoundCue.TimeWarning30?Is.InRange(.28f,.40f):Is.InRange(.42f,.52f);
            Assert.That(samples.Max(Mathf.Abs),peakRange);
            Assert.AreEqual(1,clip.channels);
            return clip.length;
        }).ToArray();
        Assert.That(lengths[0],Is.InRange(.84f,.93f));
        Assert.That(lengths[1],Is.InRange(.47f,.60f));
        Assert.That(lengths[2],Is.InRange(.27f,.31f));
    }

    [UnityTest] public IEnumerator AssemblyLandingPausesAndDraftRestoreDoesNotReplay()
    { yield return new EnterPlayMode();yield return AssemblyJourney();yield return new ExitPlayMode(); }
    static IEnumerator AssemblyJourney()
    {
        yield return Kitchen();
        // Create the persistent feedback canvas before the overlay opens; it must not be hidden by HideKitchen.
        GameFeedback.Pulse(Stage1Run.Instance.hud.TimerRect);yield return null;
        Assert.IsTrue((bool)Runtime("BurgerAssemblyOverlay").GetMethod("TryOpen").Invoke(null,null));yield return null;
        var assembly=Find("BurgerAssemblyController");
        // 직접 API 호출도 Start의 초안 복원이 끝난 뒤 실행한다. 생성 직후 추가한 표시가 초기 복원으로 교체되는 경합을 피한다.
        float initializedUntil=Time.realtimeSinceStartup+10;
        while(((IList)Get(assembly,"draftButtons")).Count==0 && Time.realtimeSinceStartup<initializedUntil)yield return null;
        Assert.AreEqual(3,((IList)Get(assembly,"draftButtons")).Count);
        int before=Played(SoundCue.Ingredient);
        Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));
        Assert.AreEqual(1,assembly.GetType().GetProperty("LayerCount").GetValue(assembly));
        Assert.AreEqual(before,Played(SoundCue.Ingredient),"I4 is delayed until contact");
        // 짧은 착지 효과는 에디터의 한 프레임 지연만으로 끝날 수 있다. 생성 프레임에 정지를 확정한다.
        var flight=Find("IngredientLandingFeedback");Vector3 point=flight.transform.position;
        // 일반 정지는 조립 화면을 닫는 기존 계약이다. 화면 보존을 검증할 때는 A의 시스템 메뉴 정지 계약을 사용한다.
        Assert.IsTrue(Flow.Instance.SetSystemMenuOpen(true));Assert.IsTrue(Flow.Instance.Session.IsPaused);Assert.AreEqual(0,GameFeedback.Delta);
        yield return new WaitForSecondsRealtime(.15f);
        Assert.IsTrue(flight!=null,"정지 중에는 재료 착지 효과가 종료되지 않는다.");
        Assert.Less(Vector3.Distance(point,flight.transform.position),.001f);Assert.AreEqual(before,Played(SoundCue.Ingredient));
        Assert.IsTrue(Flow.Instance.SetSystemMenuOpen(false));yield return null;
        var feedback=Object.FindFirstObjectByType<GameFeedback>();
        var group=feedback.GetComponentInChildren<CanvasGroup>();Assert.IsTrue(group==null||group.alpha>0);
        Capture("AssemblyFlight");
        yield return new WaitForSecondsRealtime(.4f);
        int landed=Played(SoundCue.Ingredient);Assert.Greater(landed,before);
        Assert.IsFalse(Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Any(x=>x.GetType().Name=="IngredientLandingFeedback"));
        Capture("AssemblyLanded",960,540);
        Assert.IsTrue((bool)Call(assembly,"TryPlaceSelectedIngredient"));
        Assert.IsTrue((bool)Call(assembly,"SelectDraft",1));
        yield return new WaitForSecondsRealtime(.45f);Assert.AreEqual(landed,Played(SoundCue.Ingredient),"cancelled flight stays silent");
        Assert.IsTrue((bool)Call(assembly,"SelectDraft",0));yield return new WaitForSecondsRealtime(.45f);
        Assert.AreEqual(landed,Played(SoundCue.Ingredient),"restoring saved layers is silent");
        var inventory=Find("KitchenPattyInventory");int count=(int)Call(inventory,"CountOf",FoodItem.Burger);
        Assert.IsTrue((bool)Call(assembly,"TryCompleteBurger"));Assert.IsFalse((bool)Call(assembly,"TryCompleteBurger"));
        Assert.AreEqual(count+1,Call(inventory,"CountOf",FoodItem.Burger));yield return null;Capture("BurgerComplete");
        Assert.IsTrue(feedback.GetComponentsInChildren<Graphic>().All(g=>!g.raycastTarget));
        Assert.IsTrue(feedback.GetComponentsInChildren<Graphic>().All(g=>g.GetComponent<CanvasRenderer>()!=null),"procedural pixels need a CanvasRenderer");
    }

    [UnityTest] public IEnumerator PackingAnimationConsumesOnceAndCancelsWhenClosed()
    { yield return new EnterPlayMode();yield return PackingJourney();yield return new ExitPlayMode(); }
    static IEnumerator PackingJourney()
    {
        yield return Kitchen();
        var packing=Find("PackingController");var state=(PackingState)packing.GetType().GetProperty("State").GetValue(packing);
        var source=new KitchenInventoryState(5);source.TryAdd(FoodItem.FrenchFries);source.TryAdd(FoodItem.ColaCan);state.Deposit(source);
        var player=Find("PlayerMovement");var table=(Vector3)Get(packing,"table");player.transform.position=new Vector3(table.x,player.transform.position.y,0);
        yield return null;Assert.IsTrue((bool)Call(packing,"SetOpen",true));Assert.AreEqual(Time.frameCount,Played(SoundCue.BagOpen));yield return null;
        Assert.IsTrue((bool)Call(packing,"ToggleSelection",0));Assert.IsTrue((bool)Call(packing,"ToggleSelection",1));
        int count=state.Bags.Count;Assert.IsTrue((bool)Call(packing,"TryPackSelected"));
        var bagButtons=(System.Collections.Generic.List<Button>)Get(Find("PackingView"),"bagSlots");
        var bagIcon=bagButtons[count].GetComponent<Image>();Assert.AreEqual(0,bagIcon.color.a,"도착 전 봉투를 중복 표시하지 않는다.");
        Assert.AreEqual(count+1,state.Bags.Count);Assert.AreEqual(0,state.Count);
        Assert.IsFalse((bool)Call(packing,"TryPackSelected"));Assert.AreEqual(count+1,state.Bags.Count);
        yield return new WaitForSecondsRealtime(.15f);Assert.IsNotNull(Find("PackingFeedback"));Capture("PackingCollect");
        var packet=Find("PackingFeedback");float age=(float)Get(packet,"age");Flow.Instance.SetPaused(true);
        yield return new WaitForSecondsRealtime(.15f);Assert.AreEqual(age,Get(packet,"age"));Flow.Instance.SetPaused(false);
        yield return new WaitForSecondsRealtime(.4f);Capture("PackingBagFlight",960,540);
        Assert.IsTrue((bool)Call(packing,"SetOpen",false));yield return null;yield return null;
        Assert.AreEqual(1,bagIcon.color.a,"닫기 중단에도 확정된 봉투 그림은 복원한다.");
        Assert.IsFalse(Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Any(x=>x.GetType().Name=="PackingFeedback"));
        Assert.AreEqual(count+1,state.Bags.Count);Assert.AreEqual(2,state.Bags.Last().Contents.Count);
    }

    [UnityTest] public IEnumerator WarningsAreOncePerThresholdAndSettlementUsesActualRevenue()
    { yield return new EnterPlayMode();yield return ClockJourney();yield return new ExitPlayMode(); }
    static IEnumerator ClockJourney()
    {
        yield return Kitchen();var flow=Flow.Instance;var session=flow.Session;var feedback=Object.FindFirstObjectByType<SessionFeedback>();
        long wallet=session.Wallet;
        session.AdvanceTime(session.RemainingSeconds-30);Call(feedback,"LateUpdate");
        int first=Played(SoundCue.TimeWarning30);Assert.AreEqual(Time.frameCount,first);
        yield return new WaitForSecondsRealtime(.25f);Assert.AreEqual(first,Played(SoundCue.TimeWarning30));
        session.AdvanceTime(session.RemainingSeconds-10);Call(feedback,"LateUpdate");
        int second=Played(SoundCue.TimeWarning);Assert.Greater(second,first);
        flow.SetPaused(true);double seconds=session.RemainingSeconds;session.AdvanceTime(4);Call(feedback,"LateUpdate");
        Assert.AreEqual(seconds,session.RemainingSeconds);Assert.AreEqual(second,Played(SoundCue.TimeWarning));flow.SetPaused(false);
        Assert.AreEqual(wallet,session.Wallet);
        Assert.IsTrue(flow.TrySettleStage1Order(new CookAndRun.Progression.OrderOutcome(session.RunId,session.ChapterNumber,"feedback-payout",1234)));
        flow.PublishStage1Settlement();
        Call(feedback,"LateUpdate");
        yield return null;
        Assert.AreEqual(wallet+1234,session.Wallet);
        Assert.AreEqual(1234,session.ChapterRevenue);Assert.AreEqual(1,session.CompletedOrders);
        Assert.IsNull(Get(feedback,"wallet"),"사용자 선택: Stage1의 작은 타이머 UI는 떠오르는 금액을 생략한다.");
        Assert.IsFalse(Object.FindObjectsByType<GameFeedback>(FindObjectsSortMode.None)
            .SelectMany(f=>f.GetComponentsInChildren<Text>(true)).Any(t=>t.text=="+1,234원"));
        Capture("Stage1SettlementWithoutFloatingAmount");
        session.AdvanceTime(20);yield return null;Assert.IsTrue(flow.RetryStage1());
        float end=Time.realtimeSinceStartup+40;
        while((!flow.CanAcceptActions||SceneManager.GetActiveScene().name!="Kitchen")&&Time.realtimeSinceStartup<end)yield return null;
        yield return null;Stage1Run.Instance.hud.CloseOrders();yield return null;
        session=flow.Session;session.AdvanceTime(session.RemainingSeconds-30);Call(feedback,"LateUpdate");
        Assert.AreEqual(Time.frameCount,Played(SoundCue.TimeWarning30),"new attempt resets warning latch");
        Assert.IsTrue(flow.TrySettleStage1Order(new CookAndRun.Progression.OrderOutcome(session.RunId,session.ChapterNumber,"feedback-clear",session.CurrentRules.RevenueTarget)));
        flow.PublishStage1Settlement();TutorialTestActions.FinishStage1Ending();
        yield return null;yield return null;Capture("StageClear");
        Assert.IsTrue(session.LastResult.Passed);
        Assert.IsTrue(Object.FindFirstObjectByType<GameFeedback>().GetComponentsInChildren<Image>().Any(i=>i.sprite==Stage1Run.Instance.hud.passed),"clear stamp reuses actual passed artwork");
        Assert.IsTrue(Object.FindFirstObjectByType<GameFeedback>().GetComponentsInChildren<Image>().Where(i=>i.sprite==Stage1Run.Instance.hud.passed).All(i=>i.color.a<=.3f),"도장 효과가 실제 정산 텍스트를 덮지 않는다.");
        Assert.AreEqual("20,000원",Stage1Run.Instance.hud.revenueValue.text);
    }

    [UnityTest] public IEnumerator ThirtySecondCueReachesEachTimedStageAndRespectsEffectsMixer()
    {
        yield return new EnterPlayMode();
        var keys=new[]{"Master","Effects"};
        var volumes=keys.Select(GamePreferences.Volume).ToArray();
        var mutes=keys.Select(GamePreferences.Muted).ToArray();
        try {
            GamePreferences.SetVolume("Master",1);
            GamePreferences.SetMuted("Master",false);
            GamePreferences.SetVolume("Effects",.4f);
            GamePreferences.SetMuted("Effects",false);
            var effects=(AudioSource)Get(Object.FindFirstObjectByType<GameAudio>(),"effects");
            Assert.AreEqual("Effects",effects.outputAudioMixerGroup.name);
            Assert.IsTrue(effects.outputAudioMixerGroup.audioMixer.GetFloat("EffectsVolume",out float db));
            Assert.AreEqual(20*Mathf.Log10(.4f),db,.01f);

            yield return Load("Stage_Select");
            var flow=Flow.Instance;
            for(int stage=1;stage<=4;stage++) {
                Assert.IsTrue(flow.BeginEditorStagePlay(stage));
                float end=Time.realtimeSinceStartup+40;
                while((!flow.CanAcceptActions || SceneManager.GetActiveScene().name!="Kitchen") && Time.realtimeSinceStartup<end) {
                    if(SceneManager.GetActiveScene().name=="Kitchen") {
                        GameObject.Find("KitchenOpening")?.SendMessage("Skip",SendMessageOptions.DontRequireReceiver);
                        GameObject.Find("Stage2Opening")?.SendMessage("Skip",SendMessageOptions.DontRequireReceiver);
                        GameObject.Find("Stage3Opening")?.SendMessage("Skip",SendMessageOptions.DontRequireReceiver);
                        TutorialTestActions.ClickBriefingIfVisible();
                    }
                    yield return null;
                }
                Assert.IsTrue(flow.CanAcceptActions);
                Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name);
                var session=flow.Session;
                Assert.AreEqual(stage,session.ChapterNumber);
                Assert.IsTrue(session.CurrentRules.HasTimeLimit);
                int before=Played(SoundCue.TimeWarning30);
                if(stage==1)yield return CheckCountdownFreeze(flow);
                session.AdvanceTime(session.RemainingSeconds-30);
                yield return null;
                Assert.Greater(Played(SoundCue.TimeWarning30),before,$"Stage {stage}");
                int warned=Played(SoundCue.TimeWarning30);
                GamePreferences.SetMuted("Effects",true);
                Assert.AreEqual(0,GameAudio.Play(SoundCue.TimeWarning30));
                GamePreferences.SetMuted("Effects",false);
                GamePreferences.SetVolume("Effects",0);
                Assert.AreEqual(0,GameAudio.Play(SoundCue.TimeWarning30));
                GamePreferences.SetVolume("Effects",.4f);
                yield return null;
                Assert.AreEqual(warned,Played(SoundCue.TimeWarning30));
                if(stage==1)yield return CheckWarningAfterRetry(flow,warned);
                if(stage==4)break;
                Assert.IsTrue(flow.ReturnToStageSelection());
                end=Time.realtimeSinceStartup+25;
                while((flow.IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive || SceneManager.GetActiveScene().name!="Stage_Select") &&
                    Time.realtimeSinceStartup<end)yield return null;
                Assert.AreEqual("Stage_Select",SceneManager.GetActiveScene().name);
            }
        }
        finally {
            for(int i=0;i<keys.Length;i++) {
                GamePreferences.SetVolume(keys[i],volumes[i]);
                GamePreferences.SetMuted(keys[i],mutes[i]);
            }
        }
        yield return new ExitPlayMode();
    }

    static IEnumerator CheckCountdownFreeze(Flow flow)
    {
        var session=flow.Session;
        session.AdvanceTime(session.RemainingSeconds-30.15);
        int before=Played(SoundCue.TimeWarning30);
        double frozen=session.RemainingSeconds;
        flow.SetPaused(true);
        yield return new WaitForSecondsRealtime(.3f);
        Assert.AreEqual(frozen,session.RemainingSeconds);
        Assert.AreEqual(before,Played(SoundCue.TimeWarning30));
        flow.SetPaused(false);
        int token=flow.BeginLoading();
        yield return new WaitForSecondsRealtime(.3f);
        Assert.AreEqual(frozen,session.RemainingSeconds);
        Assert.AreEqual(before,Played(SoundCue.TimeWarning30));
        flow.EndLoading(token);
    }

    static IEnumerator CheckWarningAfterRetry(Flow flow,int warned)
    {
        var run=Stage1Run.Instance;
        var session=flow.Session;
        int attempt=session.RunId;
        int legacy=Played(SoundCue.TimeWarning);
        session.AdvanceTime(session.RemainingSeconds-10);
        yield return null;
        Assert.Greater(Played(SoundCue.TimeWarning),legacy,"기존 10초 경고도 재생한다.");
        Assert.AreEqual(warned,Played(SoundCue.TimeWarning30));
        session.AdvanceTime(session.RemainingSeconds-.025);
        float end=Time.realtimeSinceStartup+10;
        while(!run.Ended && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(run.Ended,"재도전 전에 실제 시간 초과 결과가 열린다.");
        run.Retry();
        end=Time.realtimeSinceStartup+25;
        while((!flow.CanAcceptActions || SceneManager.GetActiveScene().name!="Kitchen") && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(flow.CanAcceptActions);
        Assert.AreNotEqual(attempt,flow.Session.RunId);
        Assert.Greater(flow.Session.RemainingSeconds,30);
        yield return null;
        flow.Session.AdvanceTime(flow.Session.RemainingSeconds-30);
        yield return null;
        Assert.Greater(Played(SoundCue.TimeWarning30),warned,"새 회차가 30초에 다시 경고한다.");
    }

    [UnityTest] public IEnumerator TutorialHasNoCountdownWarningAndMovementIsSilentWhenBlocked()
    { yield return new EnterPlayMode();yield return TutorialJourney();yield return new ExitPlayMode(); }
    static IEnumerator TutorialJourney()
    {
        yield return Load("MainPlay");var flow=Flow.Instance;Assert.IsTrue(flow.StartTutorialGame());yield return TutorialTestActions.AcceptBriefing();
        float end=Time.realtimeSinceStartup+40;
        while((SceneManager.GetActiveScene().name!="Kitchen"||!flow.CanAcceptActions)&&Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(flow.TutorialMode);Assert.IsTrue(flow.CanAcceptActions);Stage1Run.Instance.hud.CloseOrders();yield return null;
        var feedback=Object.FindFirstObjectByType<SessionFeedback>();int warning=Played(SoundCue.TimeWarning30);
        long wallet=flow.Session.Wallet;flow.Session.AdvanceTime(200);Call(feedback,"LateUpdate");
        Assert.AreEqual(warning,Played(SoundCue.TimeWarning30));Assert.AreEqual(wallet,flow.Session.Wallet);
        yield return new WaitForSecondsRealtime(.25f);
        Assert.IsTrue(flow.ObserveTutorialGuide(new CookAndRun.Progression.TutorialGuideObservation { orderChecked=true, walkedDistance=2, ranDistance=2 }));
        Call(feedback,"LateUpdate");Assert.AreEqual(Time.frameCount,Played(SoundCue.TutorialStep));
        int achieved=Played(SoundCue.TutorialStep);yield return new WaitForSecondsRealtime(.25f);
        Call(feedback,"LateUpdate");Assert.AreEqual(achieved,Played(SoundCue.TutorialStep));
        var player=Find("PlayerMovement");var motion=Find("PlayerMotionFeedback");var body=player.GetComponent<Rigidbody2D>();body.simulated=false;
        int step=Played(SoundCue.FootstepKitchen);Call(motion,"LateUpdate");Assert.AreEqual(step,Played(SoundCue.FootstepKitchen));
        body.linearVelocity=new Vector2(5,0);
        for(int i=0;i<4;i++){player.transform.position+=Vector3.right*.7f;Call(motion,"LateUpdate");}
        Assert.AreEqual(Time.frameCount,Played(SoundCue.FootstepKitchen));
        var audio=Object.FindFirstObjectByType<GameAudio>();GameAudio.QueueClick();audio.SendMessage("LateUpdate");
        Assert.AreEqual(Time.frameCount,Played(SoundCue.Click),"footsteps must not suppress an unrelated UI click");
        step=Played(SoundCue.FootstepKitchen);yield return new WaitForSecondsRealtime(.2f);
        player.transform.position+=Vector3.right*10;Call(motion,"LateUpdate");Assert.AreEqual(step,Played(SoundCue.FootstepKitchen),"teleport is silent");
        flow.SetSystemMenuOpen(true);player.transform.position+=Vector3.right;Call(motion,"LateUpdate");Assert.AreEqual(step,Played(SoundCue.FootstepKitchen));
        flow.SetSystemMenuOpen(false);
    }

    [UnityTest] public IEnumerator CookingCompletionAndFullStorageGiveOneFeedbackWithoutChangingFood()
    { yield return new EnterPlayMode();yield return CookingJourney();yield return new ExitPlayMode(); }
    static IEnumerator CookingJourney()
    {
        yield return Kitchen();var grill=Find("GrillSystem");var player=Find("PlayerMovement");
        var slot=((Array)Get(grill,"slots")).GetValue(0);var model=(GrillSlotState)Get(slot,"model");
        player.transform.position=((Transform)Get(slot,"interactionPoint")).position;yield return null;
        Assert.IsTrue((bool)Call(grill,"TryInteract"));float cook=(float)Get(grill,"cookSeconds"),burn=(float)Get(grill,"burnAfterSeconds");
        model.Tick(cook-model.ElapsedSeconds-.01,cook,burn);yield return new WaitForSecondsRealtime(.08f);
        Assert.AreEqual(PattyState.Cooked,model.State);int ready=Played(SoundCue.CookingReady);Assert.GreaterOrEqual(ready,0);Capture("CookingReady");
        yield return new WaitForSecondsRealtime(.25f);Assert.AreEqual(ready,Played(SoundCue.CookingReady));
        var inventory=Find("KitchenPattyInventory");while((bool)Call(inventory,"TryAddCookedPatty")){}
        Assert.IsFalse((bool)Call(grill,"TryInteract"));Assert.AreEqual(Time.frameCount,Played(SoundCue.Rejected));Assert.AreEqual(PattyState.Cooked,model.State);
        model.Tick(cook+burn*.8-model.ElapsedSeconds,cook,burn);yield return null;Capture("CookingWarning");
        model.Tick(burn,cook,burn);yield return null;Assert.AreEqual(PattyState.Burnt,model.State);Capture("CookingBurnt");
        Assert.AreEqual(ready,Played(SoundCue.CookingReady));
    }
}
