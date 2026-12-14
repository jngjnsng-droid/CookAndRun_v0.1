using System.Collections;
using System.Reflection;
using CookAndRun.Audio;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class FirstPersonAudioTests
{
    static object Read(object target,string field) => target.GetType().GetField(field,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(target);
    [UnityTest] public IEnumerator AcceptedDeliverySpeaksOnlyForVisibleNpcAndStopsOnClose()
    {
        yield return new EnterPlayMode();
        yield return Exercise();
        yield return new ExitPlayMode();
    }
    static IEnumerator Exercise()
    {
        foreach(bool hand in new[]{true,false}) {
            var load=SceneManager.LoadSceneAsync("Tutorial_delivery");while(!load.isDone)yield return null;
            yield return null;yield return null;
            var c=Object.FindFirstObjectByType<TutorialDeliveryController>();
            c.playerBody.simulated=false;c.player.position=c.doorstep.position;
            c.SendMessage("OpenOrder");yield return null;
            if(hand) {
                Assert.IsTrue(c.ExecuteCall(DeliveryAction.Bell));
                float end=Time.realtimeSinceStartup+15;
                while(c.CustomerState!=DeliveryCustomerState.Available && Time.realtimeSinceStartup<end)yield return null;
                Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);
            }
            c.ChooseDelivery(hand?DeliveryAction.Hand:DeliveryAction.Door);
            c.SelectBag(c.data.practiceBags[2].id);c.OpenConfirmation();int before=c.RemainingBags;
            c.Confirm();c.Confirm();Assert.NotNull(c.LastResult);Assert.AreEqual(before-1,c.RemainingBags);
            var p=c.firstPerson;float deadline=Time.realtimeSinceStartup+20;
            while(p.Phase!=DeliveryPresentationPhase.Reacting && Time.realtimeSinceStartup<deadline)yield return null;
            Assert.AreEqual(DeliveryPresentationPhase.Reacting,p.Phase);
            if(!hand) {
                Assert.AreSame(Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork").Food("bag"),p.envelope.sprite,"튜토리얼도 지정한 온전한 공용 봉투 원화를 사용한다.");
                var bag=p.envelope.rectTransform;
                Assert.AreEqual(bag.rect.width/p.envelope.sprite.rect.width,bag.rect.height/p.envelope.sprite.rect.height,.001f);
                Assert.IsTrue(p.BagGrounded);Assert.Less(p.GroundProjectionError,.01f);
            }
            Assert.AreEqual(hand?DeliveryAction.Hand:DeliveryAction.Door,c.LastResult.Actions & (DeliveryAction.Hand|DeliveryAction.Door));
            Assert.AreEqual(c.customerVoice,Read(p,"reactionVoice"));
            var audio=Object.FindFirstObjectByType<GameAudio>();var source=(AudioSource)Read(audio,"speech");
            if(hand) Assert.GreaterOrEqual(((int[])Read(audio,"playedFrames"))[(int)SoundCue.DoorOpen],0,"실제 문 열림에 한 번 연결");
            yield return null;
            var audit=System.Array.Find(System.AppDomain.CurrentDomain.GetAssemblies(),a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")!=null);
            audit.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit").GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/FeedbackValidation/"+(hand?"NpcReaction":"DoorContactResult")+".png",1280,720});
            if(hand) {
                float audioDeadline=Time.realtimeSinceStartup+3;
                while(source.clip==null && p.Phase==DeliveryPresentationPhase.Reacting && Time.realtimeSinceStartup<audioDeadline)yield return null;
                Assert.AreSame(GameAudio.ReactionClip(c.customerVoice,c.LastResult.Success),source.clip,
                    "phase="+p.Phase+", routine="+(Read(audio,"voiceRoutine")!=null)+", owner="+Read(audio,"voiceOwner"));
            }
            else Assert.IsNull(source.clip,"문 앞 배달은 보이지 않는 NPC 음성을 재생하지 않는다");
            if(Application.isBatchMode) Assert.IsTrue(source.mute,"자동 검증 실제 출력 음소거");
            Assert.AreEqual(0,GameAudio.PlayDelivery(c.LastResult,c.LastResult.Success,c.customerVoice,c),"같은 결과 재생 금지");
            if(hand) {
                Time.timeScale=0;yield return null;float time=source.time;
                yield return new WaitForSecondsRealtime(.12f);Assert.AreEqual(time,source.time,.02f);Time.timeScale=1;
            }
            c.gameObject.SetActive(false);Assert.IsNull(source.clip,"연출 중단 시 옹알이 중단");
        }
    }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        Time.timeScale=1;if(Application.isPlaying)yield return new ExitPlayMode();
    }
}
