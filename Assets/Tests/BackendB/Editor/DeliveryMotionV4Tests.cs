using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
public sealed class DeliveryMotionV4Tests
{
    const string Output="Documentation/AnimationPackV4";
    [Serializable] class Manifest {public Entry[] assets;}
    [Serializable] class Entry {public string path;public Frame[] frames;}
    [Serializable] class Frame {public int[] unity_rect_bottom_left;}
    [Serializable] class Sample {public int frame,hand,npc,door,bags;public string phase,poseSet;public float pitch,groundError,handleError;public bool grounded,npcVisible,bagVisible,handleContact;}
    [UnityTearDown] public IEnumerator Cleanup(){Time.timeScale=1;Time.captureDeltaTime=0;if(Application.isPlaying)yield return new ExitPlayMode();EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);}
    static void Open(TutorialDeliveryController c)=>typeof(TutorialDeliveryController).GetMethod("OpenOrder",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c,null);
    static IEnumerator Load()
    {
        var operation=EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));while(!operation.isDone)yield return null;yield return null;yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();Assert.NotNull(c,"loaded controller");Assert.NotNull(c.playerBody,"saved body");Assert.NotNull(c.doorstep,"saved doorstep");c.playerBody.simulated=false;c.player.position=c.doorstep.position;c.playerMovement.enabled=true;
    }
    static void Capture(TutorialDeliveryController c,string name,int w=1280,int h=720)=>DeliveryPlayTests.Capture(c.view,"../AnimationPackV4/Captures/"+name,w,h);
    static void LogFrame(TutorialDeliveryController c,string label,int frame)
    {
        var p=c.firstPerson;var row=new Sample{frame=frame,hand=p.VisibleHandFrame,npc=p.VisibleNpcFrame,door=p.VisibleDoorFrame,bags=c.RemainingBags,phase=p.Phase.ToString(),poseSet=p.NpcPoseSet.ToString(),pitch=p.LookPitch,groundError=p.GroundProjectionError,handleError=p.DoorHandleError,grounded=p.BagGrounded,npcVisible=p.npc.gameObject.activeSelf,bagVisible=p.envelope.gameObject.activeSelf,handleContact=p.DoorHandleContacted};
        File.AppendAllText(Output+"/"+label+"-Timeline.jsonl",JsonUtility.ToJson(row)+"\n");
    }
    [Test] public void ExactV4CellsSavedSceneAndReusableProfileRemainTutorialScoped()
    {
        const string root="Assets/Sprites/Tutorial/Delivery/AnimationPackV4/";var profile=AssetDatabase.LoadAssetAtPath<DeliveryFirstPersonMotionPack>(root+"TutorialMotion.asset");Assert.NotNull(profile);Assert.NotNull(profile.manifest);
        var m=JsonUtility.FromJson<Manifest>(profile.manifest.text);Assert.AreEqual(7,m.assets.Length);
        foreach(var e in m.assets){var sprites=AssetDatabase.LoadAllAssetsAtPath(root+e.path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();Assert.AreEqual(e.frames.Length,sprites.Length);for(int i=0;i<sprites.Length;i++){var r=e.frames[i].unity_rect_bottom_left;Assert.AreEqual(new Rect(r[0],r[1],r[2],r[3]),sprites[i].rect);}}
        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");var p=Object.FindFirstObjectByType<TutorialDeliveryController>().firstPerson;Assert.IsTrue(p.motionPack.continuousV41);Assert.AreEqual(.90f,p.motionPack.openingWidth);Assert.NotNull(p.roomRoot);Assert.NotNull(p.groundAnchor);Assert.NotNull(p.handleGrip);Assert.NotNull(p.worldGroundBag);
        Assert.AreEqual("Assets/Sprites/Tutorial/tutorial_map.png",AssetDatabase.GetAssetPath(p.porchFloor.texture));Assert.AreEqual("Assets/Sprites/Tutorial/Delivery/AnimationPackV3/Environment/porch_open_base.png",AssetDatabase.GetAssetPath(p.animationPack.porch.texture));
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab").GetComponent<DeliveryFirstPersonPresentation>();Assert.AreSame(p.motionPack,prefab.motionPack);Assert.NotNull(prefab.handleGrip);Assert.NotNull(prefab.porchFloor);
        EditorSceneManager.OpenScene("Assets/Scenes/Stage1_Delivery.unity");Assert.IsNull(Object.FindFirstObjectByType<DeliveryFirstPersonPresentation>());
    }
    [UnityTest] public IEnumerator DoorstepPlacesBeforeReleaseAndGroundRemainsDuringLookReturn()
    {
        yield return new EnterPlayMode();
        {
        yield return Load();var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var p=c.firstPerson;Directory.CreateDirectory(Output);File.WriteAllText(Output+"/Door-Timeline.jsonl","");
        Open(c);Capture(c,"00-WiderClosed");Assert.IsFalse(c.ActivateInteractionSlot(3));c.Close();Assert.IsTrue(c.playerMovement.enabled);Open(c);yield return null;Assert.IsTrue(c.ActivateInteractionSlot(3));
        c.SelectBag(c.data.practiceBags[2].id);c.OpenConfirmation();c.OpenBag();c.SelectBag(c.data.practiceBags[2].id);c.OpenConfirmation();int before=c.RemainingBags,events=0;c.DeliveryCompleted+=r=>events++;
        Time.captureDeltaTime=.05f;c.Confirm();c.Confirm();Assert.NotNull(c.LastResult);Assert.IsTrue(c.LastResult.Success);Assert.AreEqual(before-1,c.RemainingBags);
        int frame=0;bool contact=false,release=false,lookReturn=false;var poses=new HashSet<int>();float deadline=Time.realtimeSinceStartup+100;
        while(!c.ReactionFinished && Time.realtimeSinceStartup<deadline){
            Assert.IsFalse(p.npc.gameObject.activeSelf);Assert.IsFalse(p.EnvelopeOwnedByNpc);Assert.AreNotEqual(DeliveryPresentationPhase.WalkingInside,p.Phase);
            if(p.hands.gameObject.activeSelf && poses.Add(p.VisibleHandFrame))Capture(c,"Place-"+p.VisibleHandFrame);
            if(p.BagGrounded){if(!contact){Capture(c,"GroundContact-BeforeRelease");Capture(c,"GroundContact-720x1280",720,1280);Capture(c,"GroundContact-1280x900",1280,900);}contact=true;Assert.AreSame(p.groundAnchor,p.envelope.transform.parent);Assert.AreEqual(p.motionPack.bagViews[3],p.envelope.sprite);Assert.Less(p.GroundTransferError,.1f);Assert.Less(p.GroundProjectionError,.1f);
                float factor=p.envelope.rectTransform.rect.width/p.envelope.sprite.rect.width;var b=p.motionPack.bagOpaque[3];float bagLeft=p.composition.InverseTransformPoint(p.envelope.rectTransform.TransformPoint((new Vector2(b.xMin,b.center.y)-p.envelope.sprite.pivot)*factor)).x;
                float leafRight=p.motionPack.continuousV41?p.doorProjection.Face.Max(v=>v.x):p.composition.InverseTransformPoint(p.door.rectTransform.TransformPoint(new Vector2((p.motionPack.doorRightPixels[0]-p.door.sprite.pivot.x)*p.doorPixelScale,0))).x;
                Assert.Greater(bagLeft,leafRight+8,"봉투는 최대 문짝 폭 바깥의 바닥에 놓는다");}
            if(p.GroundReleaseTick>=0){if(!release)Capture(c,"GroundRelease");release=true;Assert.IsTrue(contact);Assert.Greater(p.GroundReleaseTick,p.GroundContactTick);}
            if(p.Phase==DeliveryPresentationPhase.LookingUp){lookReturn=true;Assert.IsFalse(p.hands.gameObject.activeSelf);Assert.IsTrue(p.BagGrounded);}
            if(p.Phase==DeliveryPresentationPhase.Reacting){Assert.Less(p.LookPitch,.001f);Assert.IsTrue(p.envelope.gameObject.activeSelf);}
            Capture(c,"DoorSequence/"+frame.ToString("D4"),960,540);LogFrame(c,"Door",frame++);yield return null;
        }
        Assert.IsTrue(c.ReactionFinished);Assert.IsTrue(contact && release && lookReturn);CollectionAssert.AreEquivalent(Enumerable.Range(0,8),poses);Assert.AreEqual(1,events);Assert.AreEqual(before-1,c.RemainingBags);Assert.IsTrue(p.worldGroundBag.enabled);Assert.IsTrue(c.playerMovement.enabled);Assert.IsTrue(p.DoorIsClosed);Assert.AreEqual("Tutorial_delivery",UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        Capture(c,"Door-WorldReturn");Capture(c,"DoorSequence/"+frame.ToString("D4"),960,540);LogFrame(c,"Door",frame++);File.WriteAllText(Output+"/DoorSequenceInfo.json","{\"frames\":"+frame+",\"fps\":20}");
        }
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator CorrectHandoffIdleAndCalmHandleClosure()=>Direct(false);
    [UnityTest] public IEnumerator WrongDeliveryKeepsAngryThroughHandleClosure()=>Direct(true);
    static IEnumerator Direct(bool wrong)
    {
        yield return new EnterPlayMode();
        {
        yield return Load();var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var p=c.firstPerson;string label=wrong?"Angry":"Calm";Directory.CreateDirectory(Output);File.WriteAllText(Output+"/"+label+"-Timeline.jsonl","");
        // 성공하는 직접 전달은 기존 판정기가 읽는 복제 주문으로만 준비한다. 저장된 튜토리얼의 문 앞 요청은 보존한다.
        if(!wrong){c.data=Object.Instantiate(c.data);c.data.order.required=DeliveryAction.Hand;var session=new DeliverySession();session.AddOrder(c.data.order);foreach(var b in c.data.practiceBags)session.AddBag(b);typeof(TutorialDeliveryController).GetField("session",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(c,session);}
        Open(c);yield return null;Assert.IsTrue(c.ActivateInteractionSlot(1));Time.captureDeltaTime=.05f;float end=Time.realtimeSinceStartup+20;
        while(c.CustomerState!=DeliveryCustomerState.Available && Time.realtimeSinceStartup<end)yield return null;Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);yield return null;Assert.IsTrue(c.ActivateInteractionSlot(1));
        var idle=new HashSet<int>();Vector2 foot=p.npc.rectTransform.anchoredPosition;
        for(int i=0;i<85;i++){
            Assert.AreEqual(DeliveryNpcPoseSet.Idle,p.NpcPoseSet);Assert.AreEqual(foot,p.npc.rectTransform.anchoredPosition);Assert.AreEqual(Vector3.one,p.npc.rectTransform.localScale);
            if(idle.Add(p.VisibleNpcFrame))Capture(c,label+"-Idle-"+p.VisibleNpcFrame);yield return null;
            if(!wrong)Capture(c,"IdleSequence/"+i.ToString("D4"),960,540);
        }
        if(!wrong)File.WriteAllText(Output+"/IdleSequenceInfo.json","{\"frames\":85,\"fps\":20}");
        CollectionAssert.IsSubsetOf(new[]{0,1,2,3,4,5,6},idle);c.SelectBag(c.data.practiceBags[wrong?0:2].id);c.OpenConfirmation();int before=c.RemainingBags,events=0;c.DeliveryCompleted+=r=>events++;c.Confirm();c.Confirm();Assert.NotNull(c.LastResult);Assert.AreEqual(!wrong,c.LastResult.Success);
        int frame=0;bool received=false,gripped=false,closed=false;var closePoses=new HashSet<int>();var phases=new HashSet<DeliveryPresentationPhase>();end=Time.realtimeSinceStartup+100;
        while(!c.ReactionFinished && Time.realtimeSinceStartup<end){
            phases.Add(p.Phase);Assert.AreNotEqual(DeliveryPresentationPhase.WalkingInside,p.Phase);Assert.AreEqual(before-1,c.RemainingBags);Assert.AreEqual(1,events);
            if(p.Phase==DeliveryPresentationPhase.Receiving){received=true;Assert.IsTrue(p.EnvelopeOwnedByNpc);Assert.IsFalse(p.envelope.gameObject.activeSelf);Assert.IsTrue(p.NpcBagVisible);Assert.Less(p.TransferContinuityError,1.5f);}
            if(p.Phase==DeliveryPresentationPhase.Reacting)Assert.AreEqual(p.animationPack.npc[wrong?6:5],p.npc.sprite);
            if(p.Phase==DeliveryPresentationPhase.Turning || p.Phase==DeliveryPresentationPhase.ClosingDoor){
                Assert.AreEqual(wrong?DeliveryNpcPoseSet.AngryClose:DeliveryNpcPoseSet.CalmClose,p.NpcPoseSet);Assert.IsFalse(p.hands.gameObject.activeSelf);Assert.IsFalse(p.envelope.gameObject.activeSelf);closePoses.Add(p.VisibleNpcFrame);
                if(p.VisibleNpcFrame<4)Assert.AreEqual(7,p.VisibleDoorFrame,"접촉 전 문은 열림 유지");
                if(p.DoorHandleContacted){gripped=true;Assert.IsFalse(p.handleGrip.gameObject.activeSelf);Assert.AreEqual(!p.motionPack.preservePosePixels,p.npcDoorReach.enabled);}
                if(p.VisibleDoorFrame<7)Assert.IsTrue(gripped,"4번 잡기 뒤 문 움직임");
                if(p.ExitFullyOccluded)Assert.IsFalse(p.npc.gameObject.activeSelf);
                c.Confirm();Assert.AreEqual(1,events);
            }
            if(p.DoorIsClosed)closed=true;
            Capture(c,label+"Sequence/"+frame.ToString("D4"),960,540);LogFrame(c,label,frame++);yield return null;
        }
        Assert.IsTrue(received && gripped);Assert.IsTrue(c.ReactionFinished);Assert.IsTrue(p.DoorIsClosed);Assert.IsTrue(p.ExitFullyOccluded);Assert.AreEqual(0,p.CompletedWalkSteps);Assert.IsFalse(p.IsOpen);Assert.IsFalse(c.npcRenderer.enabled);Assert.IsFalse(p.worldGroundBag.enabled);Assert.IsTrue(c.playerMovement.enabled);Assert.AreEqual(before-1,c.RemainingBags);Assert.AreEqual(1,events);CollectionAssert.AreEquivalent(Enumerable.Range(0,8),closePoses);
        Capture(c,label+"-WorldReturn");Capture(c,label+"Sequence/"+frame.ToString("D4"),960,540);LogFrame(c,label,frame++);File.WriteAllText(Output+"/"+label+"SequenceInfo.json","{\"frames\":"+frame+",\"fps\":20}");
        }
        yield return new ExitPlayMode();
    }
}
