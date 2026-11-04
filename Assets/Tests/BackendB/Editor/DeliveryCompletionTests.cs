using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

public sealed class DeliveryCompletionTests
{
    static readonly string Output="Documentation/DeliveryValidation/Closeup";
    static void Open(TutorialDeliveryController c)=>typeof(TutorialDeliveryController).GetMethod("OpenOrder",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c,null);
    [UnityTearDown] public IEnumerator Cleanup(){Time.timeScale=1;Time.captureDeltaTime=0;if(Application.isPlaying)yield return new ExitPlayMode();EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);}
    static AsyncOperation Load()
    {
        return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
    }
    static void Prepare()
    {
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();Assert.NotNull(c,"loaded controller");Assert.NotNull(c.data,"saved tutorial data");
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;c.playerMovement.enabled=true;
    }
    static IEnumerator Until(Func<bool> condition,float seconds=14)
    {
        float end=Time.realtimeSinceStartup+seconds;while(!condition()&&Time.realtimeSinceStartup<end)yield return null;Assert.IsTrue(condition(),"연출 단계 제한 시간");
    }
    static IEnumerator Call(TutorialDeliveryController c)
    {
        Open(c);yield return null;Assert.IsTrue(c.ActivateInteractionSlot(1));yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);yield return null;
    }
    static void Capture(TutorialDeliveryController c,string name,int width=1280,int height=720)=>DeliveryPlayTests.Capture(c.view,"Closeup/"+name,width,height);
    static Vector3[] Corners(RectTransform r){var a=new Vector3[4];r.GetWorldCorners(a);return a;}
    [UnityTest] public IEnumerator FullHandoffExitAndClosedDoorPrecedeWorldReturn()
    {
        yield return new EnterPlayMode();
        { // EnterPlayMode 도메인 재로드 뒤에만 캡처되는 로컬/클로저를 생성한다.
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        yield return null;
        Directory.CreateDirectory(Output+"/Sequence");
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();
        Assert.IsNotNull(c,"controller in "+UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;c.playerMovement.enabled=true;
        var p=c.firstPerson;
        yield return new WaitForSeconds(.8f);Capture(c,"WorldBefore");Assert.IsFalse(c.entrance.gameObject.activeSelf,"원본 맵에 월드 문 덧그림을 겹치지 않음");
        Open(c);Capture(c,"00-Closed");c.Close();Open(c);yield return null;Assert.IsTrue(c.ActivateInteractionSlot(1));
        float ready=Time.realtimeSinceStartup+12;while(c.CustomerState!=DeliveryCustomerState.Available&&Time.realtimeSinceStartup<ready)yield return null;
        Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);yield return null;Capture(c,"01-FullBody");
        Assert.IsFalse(c.npcRenderer.enabled,"호출 후에도 월드 NPC는 표시하지 않음");
        var feet=p.npc.rectTransform.TransformPoint(new Vector3(p.npc.rectTransform.rect.xMin+p.npc.sprite.pivot.x*p.npcPixelScale,p.npc.rectTransform.rect.yMin,0));
        var clip=(RectTransform)p.npc.transform.parent;var local=clip.InverseTransformPoint(feet);Assert.GreaterOrEqual(local.y,clip.rect.yMin,"발이 개구부 마스크 안에 서 있어야 함");
        Assert.NotNull(c);Assert.NotNull(c.data);Assert.NotNull(c.data.practiceBags[2]);
        c.ChooseDelivery(DeliveryAction.Hand);
        c.SelectBag(c.data.practiceBags[2].id);
        c.OpenConfirmation();int bags=c.RemainingBags,events=0;c.DeliveryCompleted+=r=>events++;
        Time.captureDeltaTime=.05f;Assert.DoesNotThrow(()=>c.Confirm(),"최종 전달 확정");Assert.NotNull(c.LastResult);c.Confirm();Assert.AreEqual(bags-1,c.RemainingBags);
        var phases=new List<DeliveryPresentationPhase>();int frame=0;bool checkedTransfer=false;Vector3[] offered=null;
        float deadline=Time.realtimeSinceStartup+120;
        while(!c.ReactionFinished && Time.realtimeSinceStartup<deadline) {
            var phase=p.Phase;
            if(!phases.Contains(phase)){phases.Add(phase);Capture(c,"Phase-"+phase);}
            if(phase==DeliveryPresentationPhase.Offering)offered=Corners(p.envelope.rectTransform);
            if(phase==DeliveryPresentationPhase.Receiving && !checkedTransfer){
                checkedTransfer=true;Assert.IsTrue(p.EnvelopeOwnedByNpc);Assert.AreSame(p.npcGrip,p.envelope.transform.parent);Assert.IsTrue(p.envelope.gameObject.activeSelf);
                Assert.IsNotNull(offered);Assert.Less(p.TransferContinuityError,.01f,"같은 프레임에서 부모 이관 전/후 위치·크기가 유지되어야 함");
                Assert.IsTrue(p.rightHand.gameObject.activeSelf);Assert.IsTrue(p.hands.gameObject.activeSelf);
                foreach(var arm in new[]{p.hands,p.rightHand}) {
                    var bottom=p.armViewport.InverseTransformPoint(Corners(arm.rectTransform)[0]);
                    Assert.LessOrEqual(bottom.y,p.armViewport.rect.yMin+10,"짧은 팔 뿌리가 현관 뷰포트 밖으로 이어짐");
                }
                Capture(c,"Arms-1280x900",1280,900);Capture(c,"Arms-720x1280",720,1280);
                Assert.LessOrEqual(p.hands.rectTransform.anchoredPosition.y,0,"팔 뿌리는 뷰포트 하단 바깥");
            }
            if(phase==DeliveryPresentationPhase.Reacting){Assert.IsFalse(p.hands.gameObject.activeSelf);Assert.IsTrue(p.envelope.gameObject.activeSelf);Assert.IsTrue(p.noticeBubble.gameObject.activeSelf);}
            if(phase==DeliveryPresentationPhase.Turning)Assert.IsFalse(p.hands.gameObject.activeSelf);
            if(phase==DeliveryPresentationPhase.ClosingDoor)Assert.IsFalse(p.npc.gameObject.activeSelf);
            if(phase!=DeliveryPresentationPhase.Closed)Assert.IsTrue(p.IsOpen,"닫힘 완료까지 1인칭 유지");
            Capture(c,"Sequence/"+frame.ToString("D4"),960,540);frame++;yield return null;
        }
        Time.captureDeltaTime=0;Assert.IsTrue(c.ReactionFinished);Assert.IsTrue(checkedTransfer);
        var expected=new[]{DeliveryPresentationPhase.Offering,DeliveryPresentationPhase.Receiving,DeliveryPresentationPhase.Retracting,DeliveryPresentationPhase.Reacting,DeliveryPresentationPhase.Turning,DeliveryPresentationPhase.WalkingInside,DeliveryPresentationPhase.ClosingDoor};
        CollectionAssert.AreEqual(expected,phases.Where(x=>x!=DeliveryPresentationPhase.Finished&&x!=DeliveryPresentationPhase.Closed).ToArray());
        Assert.IsTrue(p.DoorIsClosed);Assert.IsFalse(p.IsOpen);Assert.IsFalse(c.npcRenderer.enabled);Assert.IsTrue(c.playerMovement.enabled);Assert.AreEqual(1,events);Assert.AreEqual(bags-1,c.RemainingBags);
        Capture(c,"08-WorldReturn");Assert.AreEqual("Tutorial_delivery",UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        Capture(c,"Sequence/"+frame.ToString("D4"),960,540);frame++;
        File.WriteAllText(Output+"/SequenceInfo.json","{\"frames\":"+frame+",\"fps\":20,\"order\":\""+string.Join(",",phases)+"\"}");
        }
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator PauseInterruptAndResponsiveSpeechPreserveOneDelivery()
    {
        yield return new EnterPlayMode();
        {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();Assert.NotNull(c);c.playerBody.simulated=false;c.player.position=c.doorstep.position;c.playerMovement.enabled=true;var p=c.firstPerson;
        Open(c);yield return null;Assert.IsTrue(c.ActivateInteractionSlot(1));float ready=Time.realtimeSinceStartup+12;
        while(c.CustomerState!=DeliveryCustomerState.Available&&Time.realtimeSinceStartup<ready)yield return null;Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);
        c.ChooseDelivery(DeliveryAction.Hand);c.SelectBag(c.data.practiceBags[0].id);c.OpenConfirmation();int before=c.RemainingBags,events=0;c.DeliveryCompleted+=r=>events++;c.Confirm();Assert.NotNull(c.LastResult);
        ready=Time.realtimeSinceStartup+12;while(p.Phase!=DeliveryPresentationPhase.Reacting&&Time.realtimeSinceStartup<ready)yield return null;Assert.AreEqual(DeliveryPresentationPhase.Reacting,p.Phase);
        foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1280,900),new Vector2Int(720,1280)}){
            Capture(c,"Speech-"+size.x+"x"+size.y,size.x,size.y);
            var head=p.composition.InverseTransformPoint(p.npcHead.position);Assert.Greater(p.noticeBubble.rectTransform.anchoredPosition.x,head.x,"말풍선은 머리 오른쪽");
        }
        ready=Time.realtimeSinceStartup+12;while(p.Phase!=DeliveryPresentationPhase.Turning&&Time.realtimeSinceStartup<ready)yield return null;Assert.AreEqual(DeliveryPresentationPhase.Turning,p.Phase);
        Time.timeScale=0;var position=p.npc.rectTransform.anchoredPosition;var sprite=p.npc.sprite;
        yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(position,p.npc.rectTransform.anchoredPosition);Assert.AreEqual(sprite,p.npc.sprite);Time.timeScale=1;
        c.gameObject.SetActive(false);Assert.IsFalse(p.IsOpen);Assert.IsTrue(c.playerMovement.enabled);Assert.IsFalse(c.npcRenderer.enabled);c.gameObject.SetActive(true);c.Confirm();
        ready=Time.realtimeSinceStartup+14;while(!c.ReactionFinished&&Time.realtimeSinceStartup<ready)yield return null;Assert.IsTrue(c.ReactionFinished);Assert.IsTrue(p.DoorIsClosed);Assert.IsFalse(p.IsOpen);Assert.AreEqual(before-1,c.RemainingBags);Assert.AreEqual(1,events);
        }
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator RejectedStaleBagNeverTransfersAndUncalledDoorHasNoExit()
    {
        yield return new EnterPlayMode();yield return Load();yield return null;yield return null;Prepare();var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var p=c.firstPerson;
        Open(c);yield return null;c.ActivateInteractionSlot(3);string id=c.data.practiceBags[2].id;c.SelectBag(id);c.OpenConfirmation();c.TryRemoveBag(id);c.Confirm();
        Assert.IsNull(c.LastResult);Assert.IsFalse(p.EnvelopeOwnedByNpc);Assert.IsFalse(p.envelope.gameObject.activeSelf);Assert.IsFalse(p.npc.gameObject.activeSelf);
        c.Close();Open(c);yield return null;c.ActivateInteractionSlot(3);c.SelectBag(c.data.practiceBags[0].id);c.OpenConfirmation();c.Confirm();
        while(!c.ReactionFinished){Assert.IsFalse(p.npc.gameObject.activeSelf);Assert.IsFalse(p.EnvelopeOwnedByNpc);Assert.AreNotEqual(DeliveryPresentationPhase.WalkingInside,p.Phase);yield return null;}
        Assert.IsTrue(p.DoorIsClosed);Assert.IsTrue(c.playerMovement.enabled);yield return new ExitPlayMode();
    }
}
