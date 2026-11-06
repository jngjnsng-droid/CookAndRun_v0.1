using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
public sealed class DeliveryCutsceneTests
{
    [UnityTearDown] public IEnumerator Cleanup(){Time.timeScale=1;Time.captureDeltaTime=0;if(Application.isPlaying)yield return new ExitPlayMode();EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);}
    static void CheckHinge(DeliveryFirstPersonPresentation p)
    {
        var pack=p.motionPack.cutscenePack;int i=p.CutsceneDoorPose;var rt=p.door.rectTransform;float scale=rt.rect.height/p.door.sprite.rect.height;
        Vector2 bottom=p.roomRoot.InverseTransformPoint(rt.position);Assert.Less(Vector2.Distance(bottom,p.cutsceneHingeBottom),.01f);
        Vector2 top=p.roomRoot.InverseTransformPoint(rt.TransformPoint((pack.doorHingeTop[i]-pack.doorHingeBottom[i])*scale));Assert.Less(Vector2.Distance(top,p.cutsceneHingeBottom+Vector2.up*p.cutsceneHingeSpan),.01f);
        var box=pack.doorOpaque[i];foreach(var q in new[]{box.min,box.max,new Vector2(box.xMin,box.yMax),new Vector2(box.xMax,box.yMin)}){
            Vector2 v=p.armViewport.InverseTransformPoint(rt.TransformPoint((q-pack.doorHingeBottom[i])*scale));Assert.GreaterOrEqual(v.y,p.armViewport.rect.yMin-.1f);Assert.LessOrEqual(v.y,p.armViewport.rect.yMax+.1f);
        }
        Assert.IsFalse(p.doorProjection.enabled);Assert.IsFalse(p.npcDoorReach.enabled);Assert.IsFalse(p.handleGrip.gameObject.activeSelf);
    }
    [Test] public void ManifestAssetsAndSavedReferences()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");var p=Object.FindFirstObjectByType<TutorialDeliveryController>().firstPerson;var pack=p.motionPack.cutscenePack;Assert.NotNull(pack);Assert.AreEqual(5,pack.doorSequence.Length);
        StringAssert.Contains("transition_source",AssetDatabase.GetAssetPath(pack.doorSequence[3]));StringAssert.StartsWith("03_",pack.doorSequence[3].name);StringAssert.StartsWith("03_",pack.doorSequence[4].name);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab").GetComponent<DeliveryFirstPersonPresentation>();Assert.AreSame(pack,prefab.motionPack.cutscenePack);Assert.NotNull(prefab.cutsceneBell);Assert.NotNull(prefab.bellSound);
        foreach(var sheet in new[]{p.motionPack.knock,p.motionPack.handoff,p.motionPack.place})foreach(var s in sheet)StringAssert.Contains("AnimationPackV4/Player/",AssetDatabase.GetAssetPath(s));
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    }
    [UnityTest] public IEnumerator BellOpenHandoffAngryCloseReturnsOnceWithoutRecording()
    {
        yield return new EnterPlayMode();
        {
            var loading=EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));while(!loading.isDone)yield return null;yield return null;yield return null;
            var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var p=c.firstPerson;var pack=p.motionPack.cutscenePack;c.playerBody.simulated=false;c.player.position=c.doorstep.position;c.playerMovement.enabled=true;
            typeof(TutorialDeliveryController).GetMethod("OpenOrder",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c,null);yield return null;Time.captureDeltaTime=1f/30;
            c.view.actionButtons[0].onClick.Invoke();Assert.AreEqual(DeliveryAction.Bell,c.PerformedActions(c.data.order.orderId));var open=new List<int>{0};bool pressed=false;int last=0;float deadline=Time.realtimeSinceStartup+60;
            while(c.CustomerState!=DeliveryCustomerState.Available&&Time.realtimeSinceStartup<deadline){
                if(p.BellPressTick>=0&&!pressed){
                    Assert.AreSame(pack.bellStates[1],p.cutsceneBell.sprite);Assert.AreEqual(p.BellPressTick,p.BellSoundTick);Assert.AreEqual(1,p.BellSoundCount);Assert.IsTrue(p.audioSource.isPlaying);Assert.NotNull(p.bellSound);
                    DeliveryPlayTests.Capture(c.view,"../../Library/CutsceneV1/BellContact",1280,720,()=>{
                        float hs=p.hands.rectTransform.rect.height/p.hands.sprite.rect.height;
                        Vector3 a=p.hands.rectTransform.TransformPoint((pack.bellFingertips[2]-p.hands.sprite.pivot)*hs);
                        Vector3 b=p.cutsceneBell.rectTransform.TransformPoint((pack.buttonPixel-p.cutsceneBell.sprite.pivot)*pack.bellPixelScale);
                        Assert.Less(Vector2.Distance(p.armViewport.InverseTransformPoint(a),p.armViewport.InverseTransformPoint(b)),1);
                    });pressed=true;
                }
                if(last!=p.CutsceneDoorPose){last=p.CutsceneDoorPose;open.Add(last);}CheckHinge(p);yield return null;
            }
            Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);Assert.IsTrue(pressed);CollectionAssert.AreEqual(new[]{0,1,2,3,4},open);Assert.AreSame(pack.bellStates[0],p.cutsceneBell.sprite);Assert.AreEqual(5,c.RemainingBags);
            DeliveryPlayTests.Capture(c.view,"../../Library/CutsceneV1/Open",1280,720);yield return null;c.view.actionButtons[3].onClick.Invoke();c.SelectBag(c.data.practiceBags[0].id);c.OpenConfirmation();int events=0;c.DeliveryCompleted+=r=>events++;c.Confirm();c.Confirm();Assert.NotNull(c.LastResult);Assert.IsFalse(c.LastResult.Success);
            var close=new List<int>{4};last=4;bool sawGrip=false,shot=false;deadline=Time.realtimeSinceStartup+60;
            while(!c.ReactionFinished&&Time.realtimeSinceStartup<deadline){
                CheckHinge(p);Assert.AreEqual(4,c.RemainingBags);Assert.AreEqual(1,events);
                if(p.Phase==DeliveryPresentationPhase.Turning||p.Phase==DeliveryPresentationPhase.ClosingDoor){Assert.AreEqual(DeliveryNpcPoseSet.AngryClose,p.NpcPoseSet);sawGrip|=p.DoorHandleContacted;if(last!=p.CutsceneDoorPose){last=p.CutsceneDoorPose;close.Add(last);}if(last>0)Assert.IsTrue(p.IsOpen);}
                if(p.Phase==DeliveryPresentationPhase.ClosingDoor&&last==2&&!shot){DeliveryPlayTests.Capture(c.view,"../../Library/CutsceneV1/Closing",1280,720);shot=true;}
                yield return null;
            }
            CollectionAssert.AreEqual(new[]{4,3,2,1,0},close);Assert.IsTrue(sawGrip&&shot);Assert.IsTrue(c.ReactionFinished);Assert.IsTrue(p.DoorIsClosed&&p.ExitFullyOccluded);Assert.IsFalse(c.npcRenderer.enabled);Assert.IsTrue(c.playerMovement.enabled);Assert.IsFalse(p.IsOpen);Assert.AreEqual(1,events);
        }
        yield return new ExitPlayMode();
    }
}
