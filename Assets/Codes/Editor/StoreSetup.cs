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
    static readonly string[] MachineArtwork = {
        "PattySpeedMachine", "FrySpeedMachine", "AutoPattyTrayMachine",
        "PattyBurnGuard", "AutoFryPackingMachine", "FryBurnGuard"
    };
    [MenuItem("CookAndRun/Store/Build Store And Connections")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Play 종료 후 열린 씬의 미저장 변경을 먼저 저장하세요.");
        var previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (string name in new[] { "StoreFrame", "FryerBooster", "AutomaticPattyMachine", "SpatulaUpgrade", "MerchantSpeechBubble" }) ImportArt(name);
            foreach (string name in MachineArtwork) ImportArt(name);
            ImportArt("StoreInterior_Spacious");
            ImportArt("StoreInterior_MerchantNear");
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
        importer.maxTextureSize = (name.StartsWith("StoreInterior", StringComparison.Ordinal) || name == "MerchantSpeechBubble") ? 4096 : 2048;
        if (name == "StoreFrame") importer.spriteBorder = new Vector4(130, 130, 130, 200);
        importer.SaveAndReimport();
    }
    static void PrepareOffers()
    {
        const string path = "Assets/Resources/ProgressionSettings.asset";
        var settings = AssetDatabase.LoadAssetAtPath<ProgressionSettings>(path);
        if (settings == null) { settings = ScriptableObject.CreateInstance<ProgressionSettings>(); AssetDatabase.CreateAsset(settings, path); }
        var defaults = ScriptableObject.CreateInstance<ProgressionSettings>();
        var offers = (settings.shopItems ?? Array.Empty<ShopItemDefinition>()).ToList();
        foreach (var item in defaults.shopItems)
        {
            var existing = offers.FirstOrDefault(x => x != null && x.id == item.id);
            if (existing == null) offers.Add(item); else { existing.price = 0; existing.maxLevel = item.maxLevel; }
        }
        settings.shopItems = offers.ToArray(); EditorUtility.SetDirty(settings); Object.DestroyImmediate(defaults);
    }
    static void PrepareData()
    {
        PrepareOffers();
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
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
        var canvas = new GameObject("StoreCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
        var window = Rect("StoreWindow", canvas.transform, new Vector2(1440, 1100));
        var frame = window.gameObject.AddComponent<Image>(); frame.sprite = Art("StoreFrame"); frame.type = Image.Type.Sliced; frame.raycastTarget = false;
        var store = canvas.AddComponent<StoreScreen>(); store.window = window;
        store.cooking = Resources.Load<KitchenCookingConfig>("KitchenCookingConfig");
        store.heading = Label("StoreTitle", window, "주방 기계 상점", 64);
        store.wallet = Label("Wallet", window, "보유 금액  0원", 32);
        store.message = Label("StoreMessage", window, "기계는 한 번 구매하면 계속 사용할 수 있어요.", 24);
        store.back = DeliveryReadableStyle.CreateButton(window, "BackToStageSelection", "스테이지 선택으로");
        Center((RectTransform)store.back.transform); UnityEventTools.AddPersistentListener(store.back.onClick, store.BackToSelection);
        store.products = new[] {
            Product(window, ProgressionSettings.FryerSpeedMachineId, "FryerBooster"),
            Product(window, ProgressionSettings.AutoPattyMachineId, "AutomaticPattyMachine"),
            Product(window, ProgressionSettings.SpatulaId, "SpatulaUpgrade")
        };
        var settings = Resources.Load<ProgressionSettings>("ProgressionSettings");
        foreach (var product in store.products)
        {
            var offer = settings.shopItems.Single(x => x.id == product.id);
            product.title.text = offer.displayName; product.description.text = offer.effectDescription;
        }
        UnityEventTools.AddPersistentListener(store.products[0].buy.onClick, store.BuyFryer);
        UnityEventTools.AddPersistentListener(store.products[1].buy.onClick, store.BuyPattyMachine);
        UnityEventTools.AddPersistentListener(store.products[2].buy.onClick, store.BuySpatula);
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        var music = new GameObject("BGMPlayer").AddComponent<AudioSource>();
        music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sprites/Audio/BGM/MainBGM.mp3");
        music.loop = music.playOnAwake = true; music.volume = .2f;
        // 편집 화면에도 완성된 배치를 저장한다. 런타임은 같은 함수로 화면 비율에 맞춰 갱신한다.
        ConfigureCounterPresentation(store);
        Canvas.ForceUpdateCanvases(); store.SendMessage("Layout"); Canvas.ForceUpdateCanvases(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }
    [MenuItem("CookAndRun/Store/Apply Counter Background And Catalog")]
    public static void ApplyCounterBackground()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Play 종료 후 열린 씬의 미저장 변경을 먼저 저장하세요.");
        var previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            ImportArt("StoreInterior_Spacious");
            ImportArt("StoreInterior_MerchantNear");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var store = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<StoreScreen>(true)).Single();
            ConfigureCounterPresentation(store);
            var camera = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)).Single();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            Canvas.ForceUpdateCanvases(); store.SendMessage("Layout"); Canvas.ForceUpdateCanvases();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }
        finally
        {
            if (previous.Any(x => x.isActive && x.isLoaded)) EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
        Debug.Log("Only Store background and counter catalog presentation saved.");
    }
    [MenuItem("CookAndRun/Store/Apply Merchant Dialogue And Spatula")]
    public static void ApplyMerchantUpgrades()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Play 종료 후 열린 씬의 미저장 변경을 먼저 저장하세요.");
        var previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            ImportArt("SpatulaUpgrade"); ImportArt("MerchantSpeechBubble"); PrepareOffers();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var store = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<StoreScreen>(true)).Single();
            if (!store.products.Any(x => x.id == ProgressionSettings.SpatulaId))
            {
                var product = Product(store.window, ProgressionSettings.SpatulaId, "SpatulaUpgrade");
                UnityEventTools.AddPersistentListener(product.buy.onClick, store.BuySpatula);
                store.products = store.products.Concat(new[] { product }).ToArray();
            }
            var spatula = store.products.Single(x => x.id == ProgressionSettings.SpatulaId);
            spatula.title.text = "뒤집개 강화  Lv.0/5";
            spatula.description.text = $"현재 {store.cooking.PattyCookSeconds(0):0.#}초 · 다음 Lv.1: {store.cooking.PattyCookSeconds(1):0.#}초\n레벨당 1초 단축 · 최대 5레벨";
            ConfigureMerchantDialogue(store); ConfigureCatalogPages(store);
            Canvas.ForceUpdateCanvases(); store.SendMessage("Layout"); Canvas.ForceUpdateCanvases();
            EditorUtility.SetDirty(store); EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }
        finally
        {
            if (previous.Any(x => x.isActive && x.isLoaded)) EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
        Debug.Log("Store merchant dialogue and five-level spatula applied without rebuilding existing buttons.");
    }
    static void ConfigureMerchantDialogue(StoreScreen store)
    {
        var bubble = store.transform.Find("MerchantDialogue")?.GetComponent<Image>();
        if (bubble == null) bubble = Rect("MerchantDialogue", store.transform, new Vector2(600, 200)).gameObject.AddComponent<Image>();
        bubble.sprite = Art("MerchantSpeechBubble"); bubble.preserveAspect = true; bubble.raycastTarget = false;
        var text = bubble.transform.Find("DialogueText")?.GetComponent<Text>() ?? Label("DialogueText", bubble.transform, "어서 오세요! 필요한 조리도구가 있나요?", 28);
        text.rectTransform.anchorMin = new Vector2(.10f, .27f); text.rectTransform.anchorMax = new Vector2(.90f, .84f);
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        text.raycastTarget = false; text.lineSpacing = 1.1f;
        store.dialogueBubble = bubble; store.dialogueText = text;
    }
    static void ConfigureCounterPresentation(StoreScreen store)
    {
        ConfigureMerchantDialogue(store);
        var root = store.transform;
        var backdrop = root.Find("StoreBackground")?.GetComponent<Image>();
        if (backdrop == null) backdrop = Rect("StoreBackground", root, Vector2.zero).gameObject.AddComponent<Image>();
        backdrop.sprite = Art("StoreInterior_Spacious"); backdrop.preserveAspect = true; backdrop.raycastTarget = false; backdrop.transform.SetAsFirstSibling();
        if (backdrop.sprite == null) throw new InvalidOperationException("StoreInterior 배경 Sprite가 없습니다.");
        store.shopBackdrop = backdrop;
        var original = backdrop.transform.Find("OriginalShopComposition")?.GetComponent<Image>();
        if (original == null) original = Rect("OriginalShopComposition", backdrop.transform, Vector2.zero).gameObject.AddComponent<Image>();
        original.sprite = Art("StoreInterior_MerchantNear"); original.preserveAspect = true; original.raycastTarget = false;
        original.transform.SetAsFirstSibling(); store.originalComposition = original;
        var layer = root.Find("ProductCatalog") as RectTransform;
        if (layer == null) layer = Rect("ProductCatalog", root, Vector2.zero);
        layer.anchorMin = Vector2.zero; layer.anchorMax = Vector2.one; layer.offsetMin = layer.offsetMax = Vector2.zero;
        var shade = layer.GetComponent<Image>(); if (shade == null) shade = layer.gameObject.AddComponent<Image>();
        shade.color = new Color(0, 0, 0, .18f); shade.raycastTarget = true;
        store.catalogLayer = layer.gameObject;
        store.window.SetParent(layer, false); Center(store.window);
        store.window.GetComponent<Image>().pixelsPerUnitMultiplier = 3;
        store.closeCatalog = ExistingButton(store.window, "CloseCatalog", "목록 닫기");
        store.closeCatalog.onClick = new Button.ButtonClickedEvent(); UnityEventTools.AddPersistentListener(store.closeCatalog.onClick, store.CloseCatalog);
        store.openShop = ExistingButton(backdrop.transform, "OpenStoreCatalog", "상점 열기");
        store.openShop.onClick = new Button.ButtonClickedEvent(); UnityEventTools.AddPersistentListener(store.openShop.onClick, store.OpenCatalog);
        var badge = root.Find("StoreWallet") as RectTransform;
        if (badge == null) badge = Rect("StoreWallet", root, new Vector2(500, 74));
        DeliveryReadableStyle.FramePanel(badge.gameObject); store.walletBadge = badge;
        store.wallet.rectTransform.SetParent(badge, false);
        store.wallet.rectTransform.anchorMin = Vector2.zero; store.wallet.rectTransform.anchorMax = Vector2.one;
        store.wallet.rectTransform.offsetMin = new Vector2(18, 8); store.wallet.rectTransform.offsetMax = new Vector2(-18, -8);
        store.back.transform.SetParent(root, false); store.back.transform.SetAsLastSibling();
        store.message.transform.SetParent(root, false); store.message.transform.SetAsLastSibling();
        store.message.color = new Color(1, .95f, .79f);
        ConfigureCatalogPages(store);
        foreach (var button in new[] { store.openShop, store.closeCatalog, store.back }.Concat(store.products.Select(x => x.buy)))
        {
            var label = button.GetComponentInChildren<Text>(true); label.resizeTextMinSize = 20; label.resizeTextMaxSize = label.fontSize = 28;
        }
        store.catalogLayer.SetActive(true); store.openShop.gameObject.SetActive(false); EditorUtility.SetDirty(store);
    }
    [MenuItem("CookAndRun/Store/Apply Initial UI Display")]
    public static void ApplyInitialUI()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Play 종료 후 열린 씬의 미저장 변경을 먼저 저장하세요.");
        var previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var store = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<StoreScreen>(true)).Single();
            store.catalogLayer.SetActive(true); store.openShop.gameObject.SetActive(false);
            Canvas.ForceUpdateCanvases(); store.SendMessage("Layout"); Canvas.ForceUpdateCanvases();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (previous.Any(x => x.isActive && x.isLoaded)) EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
        Debug.Log("Only Store initial visibility, compact return button and larger title saved.");
    }
    [MenuItem("CookAndRun/Store/Apply Six Product Pages")]
    public static void ApplyCatalogPages()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Play 종료 후 열린 씬의 미저장 변경을 먼저 저장하세요.");
        var previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (string name in MachineArtwork) ImportArt(name);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var store = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<StoreScreen>(true)).Single();
            ConfigureCatalogPages(store);
            Canvas.ForceUpdateCanvases(); store.SendMessage("Layout"); Canvas.ForceUpdateCanvases();
            EditorUtility.SetDirty(store); EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }
        finally
        {
            if (previous.Any(x => x.isActive && x.isLoaded)) EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
        Debug.Log("Only Store six-product pages, artwork and wallet-aligned back button saved.");
    }
    static void ConfigureCatalogPages(StoreScreen store)
    {
        string[] ids = { ProgressionSettings.SpatulaId, ProgressionSettings.FryerSpeedMachineId, ProgressionSettings.AutoPattyMachineId,
            "catalog.patty-burn-guard", "catalog.auto-fry-packing", "catalog.fry-burn-guard" };
        string[] titles = { "패티 조리 시간 단축 기계", "감자튀김 조리 시간 단축 기계", "패티 자동 조리·트레이 이송 기계",
            "패티 탐 방지 시간 연장 장치", "감자튀김 자동 조리·포장대 이송 기계", "감자튀김 탐 방지 시간 연장 장치" };
        string[] descriptions = { "", "", "",
            "익은 패티가 타기까지의\n여유 시간을 늘려주는 장치",
            "감자튀김을 자동으로 조리하고\n완성 후 포장대로 옮기는 기계",
            "익은 감자튀김이 타기까지의\n여유 시간을 늘려주는 장치" };
        var existing = store.products.ToDictionary(x => x.id);
        var catalog = new StoreScreen.Product[ids.Length];
        for (int i = 0; i < ids.Length; i++)
        {
            if (!existing.TryGetValue(ids[i], out var product))
                product = Product(store.window, ids[i], MachineArtwork[i]);
            product.catalogTitle = titles[i]; product.catalogDescription = descriptions[i]; product.previewOnly = i >= 3;
            product.artwork.sprite = Art(MachineArtwork[i]); product.artwork.preserveAspect = true; product.artwork.raycastTarget = false;
            product.title.text = titles[i] + (i == 0 ? "\n뒤집개 Lv.0/5" : "");
            if (product.previewOnly)
            {
                // 아직 등록된 구매 효과가 없는 상품은 표시만 하며 임의 가격/효과를 만들지 않는다.
                product.buy.onClick = new Button.ButtonClickedEvent(); product.buy.interactable = false;
                product.buy.GetComponentInChildren<Text>().text = "준비 중";
                product.price.text = "가격 미정"; product.description.text = descriptions[i];
            }
            product.card.gameObject.SetActive(i < 2);
            catalog[i] = product;
        }
        store.products = catalog;
        // 선택 씬은 읽기만 한다. 화살표 Sprite와 Button 색상만 복사하고 씬 저장은 하지 않는다.
        var reference = EditorSceneManager.OpenScene("Assets/Scenes/Stage_Select.unity", OpenSceneMode.Additive);
        try
        {
            var navigator = reference.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<StageMapScroller>(true)).Single();
            store.previousPage = PageArrow(store.window, "PreviousStorePage", navigator.left, store.PreviousPage);
            store.nextPage = PageArrow(store.window, "NextStorePage", navigator.right, store.NextPage);
            Debug.Log("Store arrows reuse Stage_Select asset: " + AssetDatabase.GetAssetPath(navigator.left.GetComponent<Image>().sprite));
        }
        finally { EditorSceneManager.CloseScene(reference, true); }
        store.pageIndicator = store.window.Find("StorePageIndicator")?.GetComponent<Text>() ?? Label("StorePageIndicator", store.window, "1 / 3", 28);
        store.pageIndicator.raycastTarget = false; store.pageIndicator.text = "1 / 3";
        store.previousPage.gameObject.SetActive(false); store.nextPage.gameObject.SetActive(true);
    }
    static Button PageArrow(Transform parent, string name, Button source, UnityEngine.Events.UnityAction action)
    {
        var button = parent.Find(name)?.GetComponent<Button>();
        if (button == null)
        {
            var rect = Rect(name, parent, new Vector2(96, 104));
            rect.gameObject.AddComponent<Image>(); button = rect.gameObject.AddComponent<Button>();
        }
        var image = button.GetComponent<Image>(); image.sprite = source.GetComponent<Image>().sprite;
        image.preserveAspect = true; image.raycastTarget = true;
        Center((RectTransform)button.transform); button.targetGraphic = image; button.colors = source.colors; button.transition = source.transition;
        button.onClick = new Button.ButtonClickedEvent(); UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }
    static Button ExistingButton(Transform parent, string name, string caption)
    {
        var button = parent.Find(name)?.GetComponent<Button>() ?? DeliveryReadableStyle.CreateButton(parent, name, caption);
        Center((RectTransform)button.transform); button.GetComponentInChildren<Text>(true).text = caption; return button;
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
