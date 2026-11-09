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
public sealed class DeliveryAnimationPackTests
{
    [Serializable] class Manifest {public Entry[] assets;}
    [Serializable] class Entry {public string path;public Frame[] frames;}
    [Serializable] class Frame {public int[] unity_rect_bottom_left;}
    const string Root="Assets/Sprites/Tutorial/Delivery/AnimationPackV3/";
    [UnityTearDown] public IEnumerator Cleanup(){Time.timeScale=1;Time.captureDeltaTime=0;if(Application.isPlaying)yield return new ExitPlayMode();EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);}
    [Test] public void ExactManifestRectsStableCellsAndOriginalTexturesAreSaved()
    {
        var p=AssetDatabase.LoadAssetAtPath<DeliveryAnimationAssetPack>(Root+"DeliveryAnimationPack.asset");Assert.NotNull(p);Assert.NotNull(p.manifest);
        var m=JsonUtility.FromJson<Manifest>(p.manifest.text);
        foreach(var e in m.assets.Where(e=>!e.path.StartsWith("Props/"))) {
            var saved=AssetDatabase.LoadAllAssetsAtPath(Root+e.path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();Assert.AreEqual(e.frames.Length,saved.Length);
            for(int i=0;i<saved.Length;i++){var r=e.frames[i].unity_rect_bottom_left;Assert.AreEqual(new Rect(r[0],r[1],r[2],r[3]),saved[i].rect,e.path+":"+i);}
        }
        Assert.AreEqual(1254,p.npc[3].texture.width);Assert.AreEqual(314,p.npc[3].rect.width);Assert.AreEqual(313,p.npc[1].rect.width);
        Assert.AreEqual("Assets/Sprites/Tutorial/Delivery/AnimationPackV3/NpcEnvelope.asset",AssetDatabase.GetAssetPath(p.envelope));
        Assert.AreEqual(p.npcBagPixels.size,p.envelope.rect.size);
        CollectionAssert.AreEqual(new[]{"front_idle","raise_hands","reach","ready_to_grip","hold_bag","happy_bag","annoyed_bag","blink_bag","turn_front_quarter","turn_profile","turn_rear_quarter","back_stand","back_walk_left_pass","back_walk_left_plant","back_walk_right_pass","back_walk_right_plant"},p.npcNames);
        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");var c=Object.FindFirstObjectByType<TutorialDeliveryController>();
        Assert.AreSame(p,c.firstPerson.animationPack);Assert.IsFalse(c.firstPerson.composition.Find("DarkDoorway").gameObject.activeSelf);Assert.IsFalse(c.firstPerson.composition.Find("ForegroundFrame").gameObject.activeSelf);
        Assert.AreEqual(p,AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab").GetComponent<DeliveryFirstPersonPresentation>().animationPack);
    }
    [UnityTest] public IEnumerator EightKnockPosesAndDoorFramesPlayAtFixedHinge()
    {
        yield return new EnterPlayMode();
        {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var p=c.firstPerson;c.playerBody.simulated=false;c.player.position=c.doorstep.position;
        typeof(TutorialDeliveryController).GetMethod("OpenOrder",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(c,null);yield return null;
        Time.captureDeltaTime=.04f;Assert.IsTrue(c.ActivateInteractionSlot(1));var poses=new HashSet<int>();var doors=new HashSet<int>();int frame=0;float until=Time.realtimeSinceStartup+60;
        while(c.CustomerState!=DeliveryCustomerState.Available && Time.realtimeSinceStartup<until){
            if(p.hands.gameObject.activeSelf && poses.Add(p.VisibleHandFrame))DeliveryPlayTests.Capture(c.view,"../AnimationPackV3/Knock-"+p.VisibleHandFrame,1280,720);
            if(doors.Add(p.VisibleDoorFrame))DeliveryPlayTests.Capture(c.view,"../AnimationPackV3/DoorOpen-"+p.VisibleDoorFrame,1280,720);
            Assert.AreEqual(p.doorHinge,p.door.rectTransform.anchoredPosition);Assert.AreEqual(p.animationPack.doors[p.VisibleDoorFrame].rect.size*p.doorPixelScale,p.door.rectTransform.sizeDelta);
            DeliveryPlayTests.Capture(c.view,"../AnimationPackV3/CallSequence/"+(frame++).ToString("D4"),960,540);yield return null;
        }
        CollectionAssert.AreEquivalent(Enumerable.Range(0,8),poses);CollectionAssert.AreEquivalent(Enumerable.Range(0,8),doors);Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);
        Vector2 point=p.LastKnockContact;var clip=(RectTransform)p.door.transform.parent;var local=(Vector2)clip.InverseTransformPoint(p.composition.TransformPoint(point));Assert.IsTrue(clip.rect.Contains(local),"주먹 접촉은 문 개구부 안");
        File.WriteAllText("Documentation/AnimationPackV3/CallSequenceInfo.json","{\"frames\":"+frame+",\"fps\":25}");
        }
        yield return new ExitPlayMode();
    }
}
