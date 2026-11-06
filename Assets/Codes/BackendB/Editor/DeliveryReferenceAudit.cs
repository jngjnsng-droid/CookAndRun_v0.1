using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace CookAndRun.Delivery.Editor
{
    /// <summary>정리 전후 읽기 전용 의존성 검사. 씬을 저장하거나 에셋 참조를 수정하지 않는다.</summary>
    public static class DeliveryReferenceAudit
    {
        [Serializable] class Root {public string path;public string[] dependencies;}
        [Serializable] class Report {public Root[] roots;public string[] missingScripts;public string[] missingObjectReferences;}
        static void CheckReferences(UnityEngine.Object target,string path,List<string> missing)
        {
            if(target==null)return;
            var serialized=new SerializedObject(target);var property=serialized.GetIterator();
            while(property.Next(true))if(property.propertyType==SerializedPropertyType.ObjectReference&&property.objectReferenceValue==null&&property.objectReferenceInstanceIDValue!=0)
                missing.Add(path+":"+target.name+":"+property.propertyPath);
        }
        public static void Run()
        {
            string output=Environment.GetEnvironmentVariable("CNR_DELIVERY_AUDIT_OUTPUT")??"Documentation/DeliveryCleanup/UnityBefore.json";
            var paths=AssetDatabase.GetAllAssetPaths().Where(x=>x.StartsWith("Assets/")&&(x.EndsWith(".unity")||x.EndsWith(".prefab"))).ToArray();
            var roots=paths.Select(p=>new Root{path=p,dependencies=AssetDatabase.GetDependencies(p,true)}).ToArray();var missing=new List<string>();var missingObjects=new List<string>();
            foreach(string path in paths){
                GameObject[] objects;
                if(path.EndsWith(".unity")){var scene=EditorSceneManager.OpenScene(path);objects=scene.GetRootGameObjects();}
                else objects=new[]{AssetDatabase.LoadAssetAtPath<GameObject>(path)};
                foreach(var root in objects)if(root!=null)foreach(var t in root.GetComponentsInChildren<Transform>(true)){
                    if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)missing.Add(path+":"+t.name);
                    foreach(var component in t.GetComponents<Component>())CheckReferences(component,path,missingObjects);
                }
            }
            foreach(string guid in AssetDatabase.FindAssets("t:ScriptableObject",new[]{"Assets"})){
                string path=AssetDatabase.GUIDToAssetPath(guid);CheckReferences(AssetDatabase.LoadMainAssetAtPath(path),path,missingObjects);
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(new Report{roots=roots,missingScripts=missing.ToArray(),missingObjectReferences=missingObjects.ToArray()},true));Debug.Log("DELIVERY_DEPENDENCIES_SAVED roots="+roots.Length+" missingScripts="+missing.Count+" missingObjects="+missingObjects.Count);
        }
    }
}
