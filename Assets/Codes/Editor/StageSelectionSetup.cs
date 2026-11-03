using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>사용자가 요청한 선택 화면/준비 씬만 생성한다. 기존 씬과 원본 이미지의 Import 설정은 보존한다.</summary>
public static class StageSelectionSetup
{
    static Sprite[] atlas;
    static Font font;
    static Sprite Part(int index) => atlas.Single(s => s.name.EndsWith("_" + index, StringComparison.Ordinal));

    [MenuItem("CookAndRun/Stage Selection/Create Missing Scenes")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("플레이 종료 후 실행하세요.");
        if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("열린 씬의 미저장 변경을 먼저 저장하세요.");
        var previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites/Stage_Select" })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            string atlasPath = paths.Single(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().Count() > 1);
            atlas = AssetDatabase.LoadAllAssetsAtPath(atlasPath).OfType<Sprite>().ToArray();
            var map = AssetDatabase.LoadAllAssetsAtPath(paths.Single(p => p != atlasPath)).OfType<Sprite>().Single();
            font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Common/neodgm.ttf");
            if (font == null) throw new InvalidOperationException("한글 폰트가 없습니다.");
            if (!File.Exists("Assets/Scenes/Stage_Select.unity"))
            {
                var scene = NewScene(out var root, out var screen);
                Picture(root, "StageMap", map, 0, 0, 1800, 600);
                Picture(root, "StageSelectionTitle", Part(22), 0, 425, 440, 162);
                Label(root, "Hint", "플레이할 스테이지를 선택하세요 · 언제든 다시 도전할 수 있어요", 0, 340, 1600, 48, 26);
                int[] numberParts = { 1, 2, 3, 5, 6 };
                float[] positions = { -450, -150, 150, 460, 750 };
                for (int i = 0; i < 5; i++)
                {
                    var image = Picture(root, "Stage" + (i + 1) + "Button", Part(numberParts[i]), positions[i], -55, 106, 106);
                    var button = image.gameObject.AddComponent<Button>();
                    button.targetGraphic = image;
                    UnityEventTools.AddIntPersistentListener(button.onClick, screen.SelectStage, i + 1);
                    Picture(root, "Stage" + (i + 1) + "Label", Part(new[] { 13, 14, 15, 16, 18 }[i]), positions[i], -145, 220, 102);
                }
                Picture(root, "FinalStageQuestion", Part(29), 750, 135, 76, 96);
                var shop = Picture(root, "ShopButton", Part(19), -756, -55, 230, 118).gameObject.AddComponent<Button>();
                var shopColors = shop.colors; shopColors.disabledColor = Color.white; shop.colors = shopColors;
                shop.interactable = false; // 상점 기능은 후속 요청 전까지 연결하지 않는다.
                Label(root, "ShopPending", "준비 중", -756, -145, 300, 48, 24).color = new Color(.22f, .12f, .06f);
                Label(root, "StageAvailability", "스테이지 1 플레이 가능  |  스테이지 2~5 준비 중", 0, -360, 1500, 56, 30);
                Label(root, "FinalStagePlan", "최종장은 여러 맵을 합친 도전 스테이지로 준비할 예정이에요.", 0, -420, 1500, 48, 25);
                var back = TextButton(root, "BackToMenu", "← 메인 메뉴", -700, 440, 260, 68);
                UnityEventTools.AddPersistentListener(back.onClick, screen.ReturnToMenu);
                EditorSceneManager.SaveScene(scene, "Assets/Scenes/Stage_Select.unity");
            }
            for (int i = 2; i <= 5; i++)
            {
                string path = "Assets/Scenes/Stage" + i + "_Start.unity";
                if (File.Exists(path)) continue;
                var scene = NewScene(out var root, out var screen);
                Picture(root, "StageTitle", Part(new[] { 14, 15, 16, 18 }[i - 2]), 0, 200, 440, 204);
                Label(root, "Pending", "스테이지 " + i + " · 준비 중", 0, 0, 1000, 100, 48);
                Label(root, "Description", "아직 플레이 내용이 준비되지 않았어요.", 0, -100, 1200, 70, 30);
                var back = TextButton(root, "BackToSelection", "스테이지 선택으로 돌아가기", 0, -250, 600, 86);
                UnityEventTools.AddPersistentListener(back.onClick, screen.ReturnToSelection);
                EditorSceneManager.SaveScene(scene, path);
            }
            var builds = EditorBuildSettings.scenes.ToList();
            foreach (string name in new[] { "Stage_Select", "Stage2_Start", "Stage3_Start", "Stage4_Start", "Stage5_Start" })
            {
                string path = "Assets/Scenes/" + name + ".unity";
                int index = builds.FindIndex(s => s.path == path);
                if (index < 0) builds.Add(new EditorBuildSettingsScene(path, true));
                else builds[index] = new EditorBuildSettingsScene(path, true);
            }
            EditorBuildSettings.scenes = builds.ToArray();
            AssetDatabase.SaveAssets();
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(previous); }
    }

    static Scene NewScene(out Transform root, out StageSelectionScreen screen)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camera.tag = "MainCamera"; camera.transform.position = new Vector3(0, 0, -10);
        camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
        camera.GetComponent<Camera>().backgroundColor = new Color(.09f, .18f, .14f);
        var canvas = new GameObject("StageSelectionCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(StageSelectionScreen));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1800, 1100); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        root = canvas.transform; screen = canvas.GetComponent<StageSelectionScreen>();
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        return scene;
    }
    static RectTransform Rect(Transform root, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(root, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(w, h); return rect;
    }
    static Image Picture(Transform root, string name, Sprite sprite, float x, float y, float w, float h)
    {
        var image = Rect(root, name, x, y, w, h).gameObject.AddComponent<Image>();
        image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = name.EndsWith("Button"); return image;
    }
    static Text Label(Transform root, string name, string value, float x, float y, float w, float h, int size)
    {
        var text = Rect(root, name, x, y, w, h).gameObject.AddComponent<Text>();
        text.font = font; text.text = value; text.fontSize = size; text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1, .96f, .82f); text.raycastTarget = false; return text;
    }
    static Button TextButton(Transform root, string name, string title, float x, float y, float w, float h)
    {
        var rect = Rect(root, name, x, y, w, h); var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(.98f, .89f, .65f); var button = rect.gameObject.AddComponent<Button>();
        var text = Label(rect, "Label", title, 0, 0, w, h, 30); text.color = new Color(.22f, .12f, .06f);
        button.targetGraphic = image; return button;
    }
}
