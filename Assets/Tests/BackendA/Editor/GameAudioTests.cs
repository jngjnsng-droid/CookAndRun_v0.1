using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Audio;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Flow = CookAndRun.Progression.GameFlowController;

public sealed class GameAudioTests
{
    static object Field(object target, string name) => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    static IEnumerator Load(string scene)
    {
        var loading=SceneManager.LoadSceneAsync(scene);
        while(!loading.isDone) yield return null;
        yield return null; yield return null;
    }
    static GameAudio Audio => Object.FindFirstObjectByType<GameAudio>();

    [Test] public void AllEffectsAndFourBabbleReactionsContainAudio()
    {
        var clips = Resources.LoadAll<AudioClip>("Audio/CookAndRun");
        Assert.AreEqual(Enum.GetValues(typeof(SoundCue)).Length + 7, clips.Length, "효과음별 클립과 NPC 반응 4개·스테이지3 대사 3개");
        foreach(var clip in clips)
        {
            Assert.That(clip.length, Is.InRange(.05f, 10f), clip.name);
            Assert.IsTrue(clip.LoadAudioData(), clip.name);
            var samples = new float[clip.samples * clip.channels];
            Assert.IsTrue(clip.GetData(samples, 0));
            Assert.Greater(samples.Max(x => Mathf.Abs(x)), .01f, clip.name + " 무음 금지");
        }
        foreach(bool success in new[]{true,false})
        {
            var female = GameAudio.ReactionClip(NpcVoice.Female, success);
            var male = GameAudio.ReactionClip(NpcVoice.Male, success);
            Assert.IsNotNull(female); Assert.IsNotNull(male); Assert.AreNotSame(female,male);
            Assert.AreNotEqual(female.length,male.length, "성별 별도 렌더 음성");
        }
        Assert.IsNull(GameAudio.ReactionClip(NpcVoice.None,true));
        Assert.AreEqual("배달의 황족이군요!!",GameAudio.ReactionLine(true));
        Assert.AreEqual("지금 장난해요?!",GameAudio.ReactionLine(false));
    }

    [UnityTest] public IEnumerator DeliveryAudioIsOncePerResultAndStopsWithoutChangingSession()
    {
        yield return new EnterPlayMode(); yield return Load("MainPlay");
        var a=Audio; Assert.IsNotNull(a);
        var owner=a.gameObject; var receipt=new object(); var session=Flow.Instance.Session;
        long wallet=session.Wallet; double seconds=session.RemainingSeconds; var state=session.State;
        Assert.Greater(GameAudio.PlayDelivery(receipt,true,NpcVoice.Male,owner),1);
        Assert.AreEqual(0,GameAudio.PlayDelivery(receipt,true,NpcVoice.Male,owner),"창 재열기 중복 재생 금지");
        Assert.AreEqual(wallet,session.Wallet);Assert.AreEqual(seconds,session.RemainingSeconds);Assert.AreEqual(state,session.State);
        yield return new WaitForSecondsRealtime(.4f);
        var source=(AudioSource)Field(a,"speech");
        Assert.AreSame(GameAudio.ReactionClip(NpcVoice.Male,true),source.clip);
        GameAudio.StopVoice(owner);Assert.IsNull(source.clip);
        Assert.AreEqual(0,GameAudio.PlayDelivery(receipt,true,NpcVoice.Male,owner),"중단 후 재활성화에도 같은 결과는 반복하지 않는다");
        yield return null;
        Assert.Greater(GameAudio.PlayDelivery(new object(),false,NpcVoice.Female,owner),1,"재도전 결과는 재생");
        yield return new WaitForSecondsRealtime(.4f);
        Assert.AreSame(GameAudio.ReactionClip(NpcVoice.Female,false),source.clip);
        yield return Load("MainPlay");Assert.IsNull(source.clip,"씬 전환 시 대사 중단");
        yield return new ExitPlayMode();
    }

    [UnityTest] public IEnumerator ExistingButtonFeedbackSurvivesOnClickReplacementAndSkipsDisabledButtons()
    {
        yield return new EnterPlayMode();yield return Load("MainPlay");
        var a=Audio;
        var button=Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b=>b.IsInteractable());
        var sound=button.GetComponent<ButtonSound>();Assert.IsNotNull(sound);
        var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
        button.onClick.RemoveAllListeners(); // 화면이 기존 콜백을 교체해도 효과음은 EventSystem을 사용한다.
        sound.OnPointerDown(pointer);sound.OnPointerClick(pointer);
        Assert.AreEqual(Time.frameCount,Field(a,"queuedClickFrame"));
        GameAudio.Play(SoundCue.Packed);a.SendMessage("LateUpdate");
        Assert.AreNotEqual(Time.frameCount,((int[])Field(a,"playedFrames"))[(int)SoundCue.Click],"전용음에 클릭음 중첩 금지");
        yield return null;
        button.interactable=false;sound.OnPointerDown(pointer);sound.OnPointerClick(pointer);
        Assert.AreNotEqual(Time.frameCount,Field(a,"queuedClickFrame"));
        button.interactable=true;sound.OnSubmit(new BaseEventData(EventSystem.current));a.SendMessage("LateUpdate");
        Assert.AreEqual(Time.frameCount,((int[])Field(a,"playedFrames"))[(int)SoundCue.Click]);
        yield return new ExitPlayMode();
    }

    [UnityTest] public IEnumerator VoiceFollowsActualCustomerEvenWithDifferentSelectedReceipt()
    {
        yield return new EnterPlayMode(); yield return Load("Stage1_Start");
        float deadline=Time.realtimeSinceStartup+40;
        while((Stage1Run.Instance==null || !Flow.Instance.CanAcceptActions || SceneManager.GetActiveScene().name!="Kitchen") && Time.realtimeSinceStartup<deadline)yield return null;
        Assert.IsNotNull(Stage1Run.Instance);Assert.IsTrue(Flow.Instance.CanAcceptActions);
        var run=Stage1Run.Instance;
        // 연결 검증용으로 기존 아파트 씬을 로드한다. 새 테스트용 화면/에셋은 만들지 않는다.
        yield return Load("Stage1_Delivery");
        var controller=Object.FindFirstObjectByType<Stage1DeliveryController>();
        Assert.IsNotNull(controller);
        var target=typeof(Stage1DeliveryController).GetField("targetRoom",BindingFlags.Instance|BindingFlags.NonPublic);
        run.SelectedOrder=0;
        for(int i=0;i<3;i++)
        {
            target.SetValue(controller,run.Batch.Rooms[i]);
            Assert.AreEqual(i==1?NpcVoice.Male:NpcVoice.Female,controller.CurrentCustomerVoice);
        }
        // EnterPlayMode 도메인 재로드 전에 만들어지는 캡처 클로저를 피한다.
        int empty=101;
        while(Array.IndexOf(run.Batch.Rooms,empty)>=0) empty++;
        target.SetValue(controller,empty);Assert.AreEqual(NpcVoice.None,controller.CurrentCustomerVoice);
        var flow=Flow.Instance;
        Assert.IsTrue(flow.TrySettleStage1Order(new CookAndRun.Progression.OrderOutcome(
            flow.Session.RunId,flow.Session.ChapterNumber,"audio-stage-clear",run.revenueTarget)));
        TutorialTestActions.FinishStage1Ending();
        int endedFrame=Time.frameCount;
        Assert.AreEqual(endedFrame,((int[])Field(Audio,"playedFrames"))[(int)SoundCue.StageSuccess]);
        yield return null;yield return null;
        Assert.AreEqual(endedFrame,((int[])Field(Audio,"playedFrames"))[(int)SoundCue.StageSuccess],"결과 표시 갱신으로 종료음 반복 금지");
        yield return new ExitPlayMode();
    }
}
