using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace CookAndRun.Delivery.Editor
{
    /// <summary>제공 글꼴의 실제 참조를 기존 씬/프리팹/스타일에 저장한다. 그림/배치/이벤트/판정은 변경하지 않는다.</summary>
    public static class DeliveryGameFontSetup
    {
        public const string FontPath="Assets/Resources/Fonts/Cafe24Ssurround-v2.0.ttf";
        [Serializable] sealed class Entry {public string path;public int texts;}
        [Serializable] sealed class Report {public string font;public Entry[] saved;}
        static void Backup(string path)
        {
            string saved="Library/Deliver2FontIntegration/BeforeFont/"+path;
            if(File.Exists(saved))return;
            Directory.CreateDirectory(Path.GetDirectoryName(saved));File.Copy(path,saved);
        }
        static int Apply(GameObject root,Font font)
        {
            int count=0;
            foreach(var text in root.GetComponentsInChildren<Text>(true)) {
                if(text.font==font && text.fontStyle==FontStyle.Normal)continue;
                text.font=font;text.fontStyle=FontStyle.Normal;EditorUtility.SetDirty(text);
                if(PrefabUtility.IsPartOfPrefabInstance(text))PrefabUtility.RecordPrefabInstancePropertyModifications(text);
                count++;
            }
            return count;
        }
        /// <summary>프론트 설치 담당: 에디터/배치에서 한 번 실행해 글꼴 연결을 저장한다. 미저장 씬이 있으면 덮어쓰지 않고 실패한다.</summary>
        [MenuItem("CookAndRun/Delivery/Save Cafe24 Game Font")]
        public static void Build()
        {
            if(EditorSceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("미저장 씬을 먼저 보존해야 합니다.");
            AssetDatabase.Refresh();var font=AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if(font==null)throw new InvalidOperationException("제공 카페24 글꼴을 찾을 수 없습니다.");
            var saved=new List<Entry>();
            foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs","Assets/Resources"})) {
                string path=AssetDatabase.GUIDToAssetPath(guid);Backup(path);
                var root=PrefabUtility.LoadPrefabContents(path);
                try {int count=Apply(root,font);if(count>0){PrefabUtility.SaveAsPrefabAsset(root,path);saved.Add(new Entry{path=path,texts=count});}}
                finally {PrefabUtility.UnloadPrefabContents(root);}
            }
            foreach(string guid in AssetDatabase.FindAssets("t:DeliveryTextStyle")) {
                string path=AssetDatabase.GUIDToAssetPath(guid);var style=AssetDatabase.LoadAssetAtPath<DeliveryTextStyle>(path);
                if(style.font==font)continue;Backup(path);style.font=font;EditorUtility.SetDirty(style);saved.Add(new Entry{path=path,texts=1});
            }
            foreach(var item in EditorBuildSettings.scenes.Where(s=>s.enabled)) {
                Backup(item.path);var scene=EditorSceneManager.OpenScene(item.path);int count=0;
                foreach(var root in scene.GetRootGameObjects())count+=Apply(root,font);
                if(count>0){EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);saved.Add(new Entry{path=item.path,texts=count});}
            }
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Documentation/Deliver2FontIntegration");
            File.WriteAllText("Documentation/Deliver2FontIntegration/FontSetup.json",JsonUtility.ToJson(new Report{font=FontPath,saved=saved.ToArray()},true));
            EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
            Debug.Log("CAFE24_GAME_FONT_SAVED: "+saved.Count+" assets/scenes, "+saved.Sum(e=>e.texts)+" text references");
        }
    }
}
