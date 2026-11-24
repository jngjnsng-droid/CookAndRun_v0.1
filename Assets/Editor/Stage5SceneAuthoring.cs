using System;
using System.IO;
using System.Linq;
using CookAndRun.Delivery;
using CookAndRun.Stage5;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>5번 두 씬만 저장한다. 공통 Kitchen/Stage1_Start와 원화는 읽기만 한다.</summary>
public static class Stage5SceneAuthoring
{
    static string ArtPath(string name) => AssetDatabase.GetAssetPath(Resources.Load<Texture2D>("Stage5/" + name));
    [MenuItem("CookAndRun/Stage5/Save Duel Kitchen Scenes")]
    public static void Build()
    {
        foreach (string run in new[] { "ProtagonistKitchenRun", "RivalKitchenRun" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(ArtPath(run));
            if (importer != null) { importer.npotScale = TextureImporterNPOTScale.None; importer.SaveAndReimport(); }
        }
        PrepareSprites("DuelKitchen", false);
        PrepareSprites("ProtagonistKitchenIdleWalk", true);
        PrepareSprites("RivalKitchenIdleWalk", true);
        EditorSceneManager.OpenScene("Assets/Scenes/Stage1_Start.unity");
        var session = Object.FindFirstObjectByType<Stage1Run>();
        if (session == null || session.hud == null) throw new InvalidOperationException("공통 Run/HUD 누락");
        Directory.CreateDirectory("Assets/Prefabs/Stage5"); AssetDatabase.Refresh();
        var sessionPrefab = PrefabUtility.SaveAsPrefabAsset(session.gameObject, "Assets/Prefabs/Stage5/Stage5Session.prefab");
        foreach (string name in new[] { "Stage5_Start", "Stage5_Kitchen" })
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Kitchen.unity");
            var map = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).First(r => r.name == "Kitchen");
            var old = map.bounds;
            map.sprite = Sprites("DuelKitchen").First(s => s.name == "DuelKitchenLeft");
            map.transform.localScale *= old.size.x / map.bounds.size.x;
            map.transform.position += old.center - map.bounds.center;
            var runtime = new GameObject("Stage5 Duel Kitchen", typeof(Stage5Entry), typeof(Stage5KitchenPresentation));
            var right = new GameObject("Boss Kitchen", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            right.transform.SetParent(runtime.transform, false);
            right.sprite = Sprites("DuelKitchen").First(s => s.name == "DuelKitchenRight");
            right.sharedMaterial = map.sharedMaterial;
            right.sortingLayerID = map.sortingLayerID; right.sortingOrder = map.sortingOrder;
            right.transform.localScale = map.transform.lossyScale;
            right.transform.position = map.transform.position + Vector3.right * old.size.x;
            var walkBounds = map.bounds; walkBounds.Encapsulate(right.bounds);
            var player = Object.FindFirstObjectByType<PlayerMovement>();
            var source = player.GetComponent<SpriteRenderer>();
            float height = source.bounds.size.y * 245f / 295;
            float feet = map.bounds.min.y + map.bounds.size.y * (132f / 682f) + .02f;
            player.transform.position = new Vector3(map.bounds.max.x - 1.7f, player.transform.position.y, player.transform.position.z);
            source.forceRenderingOff = true;
            source.enabled = false; // 편집 상태에서도 기본 주인공이 겹쳐 보이지 않게 저장한다.
            var white = Preview("Stage5 Editor Player", Sprites("ProtagonistKitchenIdleWalk").Single(),
                new Vector3(player.transform.position.x, feet, 0), height, map);
            white.transform.SetParent(player.transform, true);
            var black = Preview("Boss Chef", Sprites("RivalKitchenIdleWalk").Single(),
                new Vector3(map.bounds.max.x + 1.7f, feet, 0), height * Stage5KitchenPresentation.RivalVisualScale, map);
            black.transform.SetParent(runtime.transform, true);
            var camera = Camera.main;
            camera.transform.position = new Vector3(map.bounds.max.x, camera.transform.position.y, camera.transform.position.z);
            var runObject = (GameObject)PrefabUtility.InstantiatePrefab(sessionPrefab);
            runObject.name = "Stage5 Session";
            foreach (var component in runObject.GetComponents<MonoBehaviour>())
                if (component.GetType().Name == "Stage1Entry") Object.DestroyImmediate(component);
            var run = runObject.GetComponent<Stage1Run>(); run.stageData = null; run.practiceMode = false;
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/" + name + ".unity");
            Stage5KitchenPresentation.ConfigureWalkableArea(scene, walkBounds);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("STAGE5_SCENES_SAVED");
    }

    /// <summary>프론트 에셋 담당이 원화 교체 후 편집 메뉴/배치 모드에서 호출한다.
    /// 저장된 Stage5_Start/Stage5_Kitchen의 두 표시자만 교체하며 위치와 월드 키는 유지한다.
    /// 누락된 표시자는 예외로 중단한다. 진행도·시간·재화에는 접근하지 않는다.</summary>
    [MenuItem("CookAndRun/Stage5/Refresh Kitchen Costumes")]
    public static void RefreshKitchenCostumes()
    {
        AssetDatabase.Refresh();
        PrepareSprites("ProtagonistKitchenIdleWalk", true);
        PrepareSprites("RivalKitchenIdleWalk", true);
        foreach (string name in new[] { "Stage5_Start", "Stage5_Kitchen" })
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
            var renderers = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SpriteRenderer>(true)).ToArray();
            foreach (var pair in new[] {
                (actor: "Stage5 Editor Player", sheet: "ProtagonistKitchenIdleWalk"),
                (actor: "Boss Chef", sheet: "RivalKitchenIdleWalk") })
            {
                var renderer = renderers.Single(r => r.name == pair.actor);
                float height = renderer.bounds.size.y;
                renderer.sprite = Sprites(pair.sheet).Single();
                renderer.transform.localScale *= height / renderer.bounds.size.y;
            }
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("STAGE5_KITCHEN_COSTUMES_SAVED");
    }

    static SpriteRenderer Preview(string name, Sprite sprite, Vector3 position, float height, SpriteRenderer map)
    {
        var renderer = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        renderer.sprite = sprite; renderer.sharedMaterial = map.sharedMaterial;
        renderer.sortingLayerID = map.sortingLayerID; renderer.sortingOrder = 15;
        renderer.transform.position = position; renderer.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
        return renderer;
    }
    static Sprite[] Sprites(string name) => AssetDatabase.LoadAllAssetsAtPath(ArtPath(name)).OfType<Sprite>().ToArray();
    static void PrepareSprites(string name, bool crop)
    {
        string path = ArtPath(name);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 100;
        Rect rect = new Rect(0, 0, texture.width, texture.height);
        if (crop)
        {
            var pixels = texture.GetPixels32(); int l = texture.width, r = -1, b = texture.height, t = -1;
            bool sheet = name == "ProtagonistIdleWalkV4" || name.EndsWith("KitchenIdleWalk");
            int top = texture.height, bottom = sheet ? texture.height * 2 / 3 : 0;
            int right = sheet ? texture.width / 6 : texture.width;
            for (int y = bottom; y < top; y++) for (int x = 0; x < right; x++)
                if (pixels[y * texture.width + x].a >= 64)
                { l = Math.Min(l,x); r = Math.Max(r,x); b = Math.Min(b,y); t = Math.Max(t,y); }
            rect = new Rect(l,b,r-l+1,t-b+1);
        }
        var rects = crop ? new[] { new SpriteRect { name = name + "Idle", rect = rect, alignment = SpriteAlignment.Custom, pivot = new Vector2(.5f,0), spriteID = GUID.Generate() } } :
            new[] {
                new SpriteRect { name = name + "Left", rect = new Rect(0,0,texture.width/2,texture.height), alignment = SpriteAlignment.Center, pivot = Vector2.one*.5f, spriteID = GUID.Generate() },
                new SpriteRect { name = name + "Right", rect = new Rect(texture.width/2,0,texture.width/2,texture.height), alignment = SpriteAlignment.Center, pivot = Vector2.one*.5f, spriteID = GUID.Generate() }
            };
        var factory = new SpriteDataProviderFactories(); factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
        var previous = provider.GetSpriteRects();
        foreach (var item in rects) { var old = previous.FirstOrDefault(p => p.name == item.name); if (old != null) item.spriteID = old.spriteID; }
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
    }
}
