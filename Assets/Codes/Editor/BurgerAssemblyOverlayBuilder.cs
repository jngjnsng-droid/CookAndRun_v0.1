using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookAndRun.Cooking.Editor
{
    /// <summary>기존 조립 씬의 화면을 그대로 묶는다. 원본 Kitchen/Making_Burger 씬은 저장하지 않는다.</summary>
    public static class BurgerAssemblyOverlayBuilder
    {
        [MenuItem("CookAndRun/Burger/Rebuild Assembly Overlay From Existing Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Making_Burger.unity", OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var root = new GameObject("BurgerAssemblyOverlay");
                SceneManager.MoveGameObjectToScene(root, scene);
                root.SetActive(false);
                root.AddComponent<BurgerAssemblyOverlay>();
                foreach (var child in roots)
                {
                    if (child.GetComponent<UnityEngine.EventSystems.EventSystem>() != null || child.name == "Global Light 2D") continue;
                    child.transform.SetParent(root.transform, true);
                    foreach (var listener in child.GetComponentsInChildren<AudioListener>(true)) listener.enabled = false;
                    foreach (var canvas in child.GetComponentsInChildren<Canvas>(true)) canvas.sortingOrder = 200;
                }
                PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/BurgerAssemblyOverlay.prefab");
                AssetDatabase.SaveAssets();
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
