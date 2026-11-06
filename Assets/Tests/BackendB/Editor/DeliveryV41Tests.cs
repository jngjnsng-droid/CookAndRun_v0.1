using System;
using System.Collections;
using System.IO;
using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using Unity.Collections;
using Object=UnityEngine.Object;

public sealed class DeliveryV41Tests
{
    static string Root=>Environment.GetEnvironmentVariable("CNR_DELIVERY_REVIEW_ROOT")??"Documentation/AnimationV41";
    [UnityTearDown] public IEnumerator Cleanup(){Time.timeScale=1;Time.captureDeltaTime=0;if(Application.isPlaying)yield return new ExitPlayMode();EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);}
    static void Capture(TutorialDeliveryController c,string name,int w=832,int h=456)=>DeliveryPlayTests.Capture(c.view,"../"+Root.Substring("Documentation/".Length)+"/Captures/"+name,w,h);
    static void Press(TutorialDeliveryController c,Keyboard keyboard,params Key[] keys){InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(keys));InputSystem.Update();c.SendMessage("Update");}
    [UnityTest] public IEnumerator CalmMovie()=>Movie(false,false);
    [UnityTest] public IEnumerator AngryMovie()=>Movie(true,false);
    [UnityTest] public IEnumerator DoorstepMovie()=>Movie(false,true);
    static IEnumerator Movie(bool wrong,bool doorstep)
    {
        yield return new EnterPlayMode();
        {
        var loading=EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));while(!loading.isDone)yield return null;yield return null;yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();Assert.NotNull(c,"scene controller loaded");var p=c.firstPerson;Assert.NotNull(p);Assert.NotNull(p.motionPack);Assert.IsTrue(p.motionPack.continuousV41);var doorMask=p.door.GetComponentInParent<UnityEngine.UI.RectMask2D>();Assert.IsTrue(doorMask==null || !doorMask.enabled);
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;c.playerMovement.enabled=true;
        if(!wrong&&!doorstep){c.data=Object.Instantiate(c.data);c.data.order.required=DeliveryAction.Hand;var session=new DeliverySession();session.AddOrder(c.data.order);foreach(var b in c.data.practiceBags)session.AddBag(b);typeof(TutorialDeliveryController).GetField("session",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(c,session);}
        string label=doorstep?"Doorstep":wrong?"Angry":"Calm";Directory.CreateDirectory(Root);string timeline=Root+"/"+label+".csv";File.WriteAllText(timeline,"frame,phase,hand,npc,poseSet,angle,externalBag,npcBag,handX,handY,grounded\n");int frame=0;
        bool audioStarted=AudioRenderer.Start();var audio=new BinaryWriter(File.Create(Root+"/"+label+".f32"));int audioChannels=AudioSettings.speakerMode==AudioSpeakerMode.Mono?1:2;
        Action snap=()=>{if(audioStarted){int samples=AudioRenderer.GetSampleCountForCaptureFrame();using(var buffer=new NativeArray<float>(samples*audioChannels,Allocator.Temp)){AudioRenderer.Render(buffer);for(int j=0;j<buffer.Length;j++)audio.Write(buffer[j]);}}Capture(c,label+"/"+(frame++).ToString("D4"));File.AppendAllText(timeline,$"{frame-1},{p.Phase},{p.VisibleHandFrame},{p.VisibleNpcFrame},{p.NpcPoseSet},{p.DoorAngle:F3},{p.envelope.gameObject.activeSelf},{p.NpcBagVisible},{p.registeredArms.LeftFist.x:F2},{p.registeredArms.LeftFist.y:F2},{p.BagGrounded}\n");};
        var previous=InputSystem.settings;var settings=Object.Instantiate(previous);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings=settings;var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
        try{
            Time.captureDeltaTime=1f/30;for(int i=0;i<9;i++){snap();yield return null;}
            Press(c,keyboard,Key.F,Key.Digit1);Assert.IsTrue(p.IsOpen);Assert.AreEqual(DeliveryAction.None,c.PerformedActions(c.data.order.orderId));Press(c,keyboard);snap();yield return null;
            Capture(c,label+"-Closed-16x9",1280,720);Capture(c,label+"-Closed-16x10",1280,800);
            for(int i=0;i<9;i++){snap();yield return null;}
            Press(c,keyboard,doorstep?Key.Digit3:Key.Digit1);Press(c,keyboard);
            if(!doorstep){float deadline=Time.realtimeSinceStartup+90;while(c.CustomerState!=DeliveryCustomerState.Available&&Time.realtimeSinceStartup<deadline){snap();yield return null;}Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);Assert.AreEqual(2,p.KnockContacts);Assert.AreEqual(p.motionPack.doorOpenAngle,p.DoorAngle,.01f);for(int i=0;i<9;i++){snap();yield return null;}Press(c,keyboard,Key.Digit1);Press(c,keyboard);}
            for(int i=0;i<12;i++){snap();yield return null;}c.SelectBag(c.data.practiceBags[wrong?0:2].id);c.OpenConfirmation();for(int i=0;i<12;i++){snap();yield return null;}
            int before=c.RemainingBags,completed=0;c.DeliveryCompleted+=r=>completed++;c.Confirm();c.Confirm();Assert.NotNull(c.LastResult);Assert.AreEqual(!wrong,c.LastResult.Success);
            float until=Time.realtimeSinceStartup+180;bool sawReceive=false,sawClose=false,sawGround=false;int lastContact=-1;
            while(!c.ReactionFinished&&Time.realtimeSinceStartup<until){
                Assert.AreEqual(before-1,c.RemainingBags);Assert.AreEqual(1,completed);Assert.IsFalse(p.handleGrip.gameObject.activeSelf,"외부 손잡이의 복제 손은 그리지 않는다");
                if(p.Phase==DeliveryPresentationPhase.Receiving){sawReceive=true;Assert.IsFalse(p.envelope.gameObject.activeSelf);Assert.IsTrue(p.NpcBagVisible);}
                if(p.motionPack.preservePosePixels&&p.hands.gameObject.activeSelf&&(p.Phase==DeliveryPresentationPhase.Offering||p.Phase==DeliveryPresentationPhase.Receiving||p.Phase==DeliveryPresentationPhase.Retracting)){
                    Assert.IsFalse(p.registeredArms.enabled,"원본 양팔 셀에 관절 변형을 적용하지 않는다");
                    Vector2 factor=p.hands.rectTransform.rect.size/p.hands.sprite.rect.size;Assert.AreEqual(factor.x,factor.y,.001f);Assert.AreEqual((doorstep?p.motionPack.placeScale:p.motionPack.handoffScale)*p.composition.localScale.x,factor.x,.001f);
                    var pixels=(doorstep?p.motionPack.placeOpaque:p.motionPack.handoffOpaque)[p.VisibleHandFrame];
                    var bottom=p.armViewport.InverseTransformPoint(p.hands.rectTransform.TransformPoint((new Vector2(55,pixels.yMin)-p.hands.sprite.pivot)*factor.x));
                    Assert.LessOrEqual(bottom.y,p.armViewport.rect.yMin+3,"원본 소매 단면은 화면 바깥에 이어져야 한다");
                }
                if(p.Phase==DeliveryPresentationPhase.ClosingDoor){sawClose=true;Assert.IsTrue(p.DoorHandleContacted);Assert.AreEqual(wrong?DeliveryNpcPoseSet.AngryClose:DeliveryNpcPoseSet.CalmClose,p.NpcPoseSet);}
                if(p.motionPack.preservePosePixels){Assert.IsFalse(p.npcDoorReach.enabled,"NPC의 손/몸을 메시로 늘이지 않는다");}
                if(p.BagGrounded){sawGround=true;Assert.Less(p.GroundProjectionError,.1f);lastContact=p.GroundContactTick;}
                if(p.GroundReleaseTick>=0)Assert.Greater(p.GroundReleaseTick,lastContact);
                if(doorstep)Assert.IsFalse(p.npc.gameObject.activeSelf);
                snap();yield return null;
            }
            Assert.IsTrue(c.ReactionFinished);Assert.IsTrue(p.DoorIsClosed);Assert.IsTrue(c.playerMovement.enabled);Assert.IsFalse(c.npcRenderer.enabled);Assert.AreEqual(1,completed);Assert.AreEqual(before-1,c.RemainingBags);
            if(doorstep)Assert.IsTrue(sawGround);else{Assert.IsTrue(sawReceive&&sawClose);Assert.IsTrue(p.ExitFullyOccluded);Assert.Greater(p.SharedSupportSeconds,.10f);}
            for(int i=0;i<12;i++){snap();yield return null;}Capture(c,label+"-WorldReturn");File.WriteAllText(Root+"/"+label+"Info.json",$"{{\"frames\":{frame},\"fps\":30,\"width\":832,\"height\":456}}");
        }finally{audio.Dispose();if(audioStarted)AudioRenderer.Stop();File.WriteAllText(Root+"/"+label+"Audio.json",$"{{\"sampleRate\":{AudioSettings.outputSampleRate},\"channels\":{audioChannels}}}");InputSystem.RemoveDevice(keyboard);InputSystem.settings=previous;Object.Destroy(settings);}
        }
        yield return new ExitPlayMode();
    }
}
