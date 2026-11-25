using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
namespace CookAndRun.Delivery.Editor
{
    public static class DeliveryV42Setup
    {
        [MenuItem("CookAndRun/개발 도구/배달/이전 버전 작업/v4.2 원본 포즈 적용")]
        public static void Build()
        {
            const string folder="Assets/Sprites/Tutorial/Delivery/AnimationV42/",path=folder+"TutorialMotionV42.asset";
            Directory.CreateDirectory(folder);AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var profile=AssetDatabase.LoadAssetAtPath<DeliveryFirstPersonMotionPack>(path);
            if(profile==null){profile=Object.Instantiate(AssetDatabase.LoadAssetAtPath<DeliveryFirstPersonMotionPack>("Assets/Sprites/Tutorial/Delivery/AnimationV41/TutorialMotionV41.asset"));profile.name="TutorialMotionV42";AssetDatabase.CreateAsset(profile,path);}
            profile.preservePosePixels=true;profile.handoffScale=1.25f;profile.doorOpensOutward=true;profile.doorOpenAngle=68;profile.doorPerspective=4000;EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");var p=Object.FindFirstObjectByType<TutorialDeliveryController>().firstPerson;p.motionPack=profile;
            p.registeredArms.enabled=false;p.npcDoorReach.enabled=false;p.doorProjection.opensOutward=profile.doorOpensOutward;p.doorProjection.perspective=profile.doorPerspective;
            p.frontFrame.transform.SetAsLastSibling();p.door.transform.parent.SetAsLastSibling();p.Open(false);p.Close();EditorUtility.SetDirty(p);
            PrefabUtility.SaveAsPrefabAsset(p.gameObject,"Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("V42_SAVED original rigid handoff poses");
        }
    }
}
