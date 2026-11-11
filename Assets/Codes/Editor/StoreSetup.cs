using System;
using System.Collections.Generic;
using System.Linq;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Presentation;
using CookAndRun.Progression;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>상점 씬/선택 화면의 기존 상점 버튼과 필요한 데이터만 저장한다. 기존 조리/배달 씬은 저장하지 않는다.</summary>
public static class StoreSetup
{
    const string ScenePath = "Assets/Scenes/Store.unity", ArtPath = "Assets/Sprites/Store/";
    [MenuItem("CookAndRun/Store/Build Store And Connections")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Play 종료 후 열린 씬의 미저장 변경을 먼저 저장하세요.");
        var previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (string name in new[] { "StoreFrame", "FryerBooster", "AutomaticPattyMachine" }) ImportArt(name);
            PrepareData(); BuildStore(); ConnectSelection();
            var scenes = EditorBuildSettings.scenes.ToList();
            int index = scenes.FindIndex(x => x.path == ScenePath);
            if (index < 0) scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); else scenes[index].enabled = true;
            EditorBuildSettings.scenes = scenes.ToArray(); AssetDatabase.SaveAssets();
        }
        finally
        {
            if (previous.Any(x => x.isActive && x.isLoaded)) EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
        Debug.Log("Store scene, 0-won machine offers, stage-selection connection saved.");
    }
    static void ImportArt(string name)
    {
        string path = ArtPath + name + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100; importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point; importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
        if (name == "StoreFrame") importer.spriteBorder = new Vector4(130, 130, 130, 200);
        importer.SaveAndReimport();
    }
    static void PrepareData()
    {
        const string path = "Assets/Resources/ProgressionSettings.asset";
        var settings = AssetDatabase.LoadAssetAtPath<ProgressionSettings>(path);
        if (settings == null) { settings = ScriptableObject.CreateInstance<ProgressionSettings>(); AssetDatabase.CreateAsset(settings, path); }
        var defaults = ScriptableObject.CreateInstance<ProgressionSettings>();
        var offers = (settings.shopItems ?? Array.Empty<ShopItemDefinition>()).ToList();
        foreach (var item in defaults.shopItems)
        {
            var existing = offers.FirstOrDefault(x => x != null && x.id == item.id);
            if (existing == null) offers.Add(item); else { existing.price = 0; existing.maxLevel = 1; }
        }
        settings.shopItems = offers.ToArray(); EditorUtility.SetDirty(settings); Object.DestroyImmediate(defaults);
        var cooking = AssetDatabase.LoadAssetAtPath<KitchenCookingConfig>("Assets/Resources/KitchenCookingConfig.asset");
        cooking.purchasedFryerTimeMultiplier = .5f; EditorUtility.SetDirty(cooking);
    }
    static void ConnectSelection()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Stage_Select.unity", OpenSceneMode.Single);
        var selection = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<StageSelectionScreen>(true)).Single();
        var button = selection.GetComponentsInChildren<Button>(true).Single(b => b.name == "ShopButton");
        button.interactable = true; button.GetComponent<Image>().raycastTarget = true;
        button.onClick = new Button.ButtonClickedEvent(); UnityEventTools.AddPersistentListener(button.onClick, selection.OpenStore);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }
    static void BuildStore()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "StoreCanvas" || root.name == "EventSystem" || root.name == "BGMPlayer") Object.DestroyImmediate(root);
        var camera = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)).Single();
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.11f, .065f, .035f);
        var canvas = new GameObject("StoreCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
        var window = Rect("StoreWindow", canvas.transform, new Vector2(1440, 1100));
        var frame = window.gameObject.AddComponent<Image>(); frame.sprite = Art("StoreFrame"); frame.type = Image.Type.Sliced; frame.raycastTarget = false;
        var store = canvas.AddComponent<StoreScreen>(); store.window = window;
        store.cooking = Resources.Load<KitchenCookingConfig>("KitchenCookingConfig");
        store.heading = Label("StoreTitle", window, "주방 기계 상점", 48);
        store.wallet = Label("Wallet", window, "보유 금액  0원", 32);
        store.message = Label("StoreMessage", window, "기계는 한 번 구매하면 계속 사용할 수 있어요.", 24);
        store.back = DeliveryReadableStyle.CreateButton(window, "BackToStageSelection", "스테이지 선택으로");
        Center((RectTransform)store.back.transform); UnityEventTools.AddPersistentListener(store.back.onClick, store.BackToSelection);
        store.products = new[] {
            Product(window, ProgressionSettings.FryerSpeedMachineId, "FryerBooster"),
            Product(window, ProgressionSettings.AutoPattyMachineId, "AutomaticPattyMachine")
        };
        var settings = Resources.Load<ProgressionSettings>("ProgressionSettings");
        foreach (var product in store.products)
        {
            var offer = settings.shopItems.Single(x => x.id == product.id);
            product.title.text = offer.displayName; product.description.text = offer.effectDescription;
        }
        UnityEventTools.AddPersistentListener(store.products[0].buy.onClick, store.BuyFryer);
        UnityEventTools.AddPersistentListener(store.products[1].buy.onClick, store.BuyPattyMachine);
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        var music = new GameObject("BGMPlayer").AddComponent<AudioSource>();
        music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sprites/Audio/BGM/MainBGM.mp3");
        music.loop = music.playOnAwake = true; music.volume = .2f;
        // 편집 화면에도 완성된 배치를 저장한다. 런타임은 같은 함수로 화면 비율에 맞춰 갱신한다.
        Canvas.ForceUpdateCanvases(); store.SendMessage("Layout"); Canvas.ForceUpdateCanvases(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }
    static StoreScreen.Product Product(Transform parent, string id, string artwork)
    {
        var card = Rect(artwork + "Product", parent, new Vector2(600, 550));
        DeliveryReadableStyle.FramePanel(card.gameObject);
        var image = Rect("MachineArtwork", card, new Vector2(280, 250)).gameObject.AddComponent<Image>();
        image.sprite = Art(artwork); image.preserveAspect = true; image.raycastTarget = false;
        var product = new StoreScreen.Product { id = id, card = card, artwork = image,
            title = Label("ProductName", card, "", 28), description = Label("EffectDescription", card, "", 24),
            price = Label("Price", card, "0원", 30), buy = DeliveryReadableStyle.CreateButton(card, "BuyMachine", "구매하기") };
        Center((RectTransform)product.buy.transform); return product;
    }
    static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + name + ".png");
    static RectTransform Rect(string name, Transform parent, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
        Center(rect); rect.sizeDelta = size; return rect;
    }
    static void Center(RectTransform rect) { rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f; rect.localScale = Vector3.one; }
    static Text Label(string name, Transform parent, string value, int size)
    {
        var text = Rect(name, parent, Vector2.zero).gameObject.AddComponent<Text>();
        DeliveryReadableStyle.TextStyle(text, size); text.text = value; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
        text.resizeTextForBestFit = true; text.resizeTextMinSize = size - 4; text.resizeTextMaxSize = size; return text;
    }
}
