using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CookAndRun.Delivery;
public sealed class DeliveryRigidPoseTests
{
    [Test] public void SavedTutorialUsesOriginalPixelsAndOutwardDoor()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
        var p=Object.FindFirstObjectByType<TutorialDeliveryController>().firstPerson;
        Assert.IsTrue(p.motionPack.preservePosePixels);Assert.IsTrue(p.doorProjection.opensOutward);Assert.IsFalse(p.registeredArms.enabled);Assert.IsFalse(p.npcDoorReach.enabled);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab").GetComponent<DeliveryFirstPersonPresentation>();
        Assert.AreSame(p.motionPack,prefab.motionPack);Assert.IsTrue(prefab.doorProjection.opensOutward);
        p.doorProjection.SetAngle(p.motionPack.doorOpenAngle);var q=p.doorProjection.Face;
        Assert.AreEqual(p.doorProjection.hingeBottom,q[0]);
        Assert.Greater(q[2].y-q[3].y,p.doorProjection.size.y,"문 자유단이 플레이어 쪽으로 가까워지는 투영");
        foreach(var point in q){Assert.Less(point.y,360);Assert.Greater(point.y,-360);}
        Assert.Greater(p.door.transform.parent.GetSiblingIndex(),p.frontFrame.transform.GetSiblingIndex(),"바깥 문은 문틀보다 앞에서 움직인다");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    }
}
