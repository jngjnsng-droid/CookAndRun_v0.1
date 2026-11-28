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
        "PattySpeedMachine", "FrySpeedMachine", "PattyBurnGuard",
        "FryBurnGuard", "AutoPattyTrayMachine", "AutoFryPackingMachine"
    };
    [MenuItem("CookAndRun/개발 도구/상점/상점 전체 구성 및 연결")]
    public static void Build()
    {
        WithSceneSetup(() =>
        {
            foreach (string name in new[] { "StoreFrame", "FryerBooster", "AutomaticPattyMachine", "SpatulaUpgrade", "MerchantSpeechBubble" }) ImportArt(name);
            foreach (string name in MachineArtwork) ImportArt(name);
            ImportArt("StoreInterior_Spacious"); ImportArt("StoreInterior_MerchantNear");
            PrepareData(); BuildStore(); ConnectSelection();
            var scenes = EditorBuildSettings.scenes.ToList();
            int index = scenes.FindIndex(x => x.path == ScenePath);
            if (index < 0) scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); else scenes[index].enabled = true;
            EditorBuildSettings.scenes = scenes.ToArray(); AssetDatabase.SaveAssets();
        });
        Debug.Log("Store scene, machine offers, stage-selection connection saved.");
    }
    static void WithSceneSetup(Action edit)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Play 종료 후 열린 씬의 미저장 변경을 먼저 저장하세요.");
        var previous = EditorSceneManager.GetSceneManagerSetup();
        try { edit(); }
        finally
        {
            if (previous.Any(x => x.isActive && x.isLoaded)) EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }
    static void EditStore(Action<StoreScreen> configure, Action prepare = null, bool saveAssets = false)
    {
        WithSceneSetup(() =>
        {
            prepare?.Invoke();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var store = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<StoreScreen>(true)).Single();
            configure(store); SaveStore(store, saveAssets);
        });
    }
    static void SaveStore(StoreScreen store, bool saveAssets = false)
    {
        Canvas.ForceUpdateCanvases(); store.RefreshLayout(); Canvas.ForceUpdateCanvases();
        EditorUtility.SetDirty(store);
        var scene = store.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        if (saveAssets) AssetDatabase.SaveAssets();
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
            if (existing == null) offers.Add(item); else { existing.maxLevel = item.maxLevel; if (ProgressionSettings.IsUpgradeable(item.id)) existing.effectDescription = item.effectDescription; }
        }
        settings.shopItems = offers.ToArray(); EditorUtility.SetDirty(settings); Object.DestroyImmediate(defaults);
    }
    static void PrepareData()
    {
        PrepareOffers();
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
        store.heading = Label("StoreTitle", window, "상점", 64);
        store.wallet = Label("Wallet", window, "보유 금액  0원", 32);
        store.message = Label("StoreMessage", window, "강화한 장비는 다음 조리부터 계속 사용할 수 있어요.", 24);
        store.back = DeliveryReadableStyle.CreateButton(window, "BackToStageSelection", "뒤로 가기");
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
        SaveStore(store);
    }
    [MenuItem("CookAndRun/개발 도구/상점/카운터 배경과 상품 목록 적용")]
    public static void ApplyCounterBackground()
    {
        EditStore(store =>
        {
            ConfigureCounterPresentation(store);
            var camera = store.gameObject.scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)).Single();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
        }, () => { ImportArt("StoreInterior_Spacious"); ImportArt("StoreInterior_MerchantNear"); }, true);
        Debug.Log("Only Store background and counter catalog presentation saved.");
    }
    [MenuItem("CookAndRun/개발 도구/상점/상인 대사와 뒤집개 적용")]
    public static void ApplyMerchantUpgrades()
    {
        EditStore(store =>
        {
            if (!store.products.Any(x => x.id == ProgressionSettings.SpatulaId))
            {
                var product = Product(store.window, ProgressionSettings.SpatulaId, "SpatulaUpgrade");
                UnityEventTools.AddPersistentListener(product.buy.onClick, store.BuySpatula);
                store.products = store.products.Concat(new[] { product }).ToArray();
            }
            var spatula = store.products.Single(x => x.id == ProgressionSettings.SpatulaId);
            spatula.title.text = "뒤집개 강화  Lv.0/3";
            spatula.description.text = $"현재 {store.cooking.PattyCookSeconds(0):0.#}초 · 다음 Lv.1: {store.cooking.PattyCookSeconds(1):0.#}초\n레벨당 1초 단축 · 최대 3레벨";
            ConfigureMerchantDialogue(store); ConfigureCatalogGrid(store);
        }, () => { ImportArt("SpatulaUpgrade"); ImportArt("MerchantSpeechBubble"); PrepareOffers(); }, true);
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
        ConfigureCatalogGrid(store);
        foreach (var button in new[] { store.openShop, store.back }.Concat(store.products.Select(x => x.buy)))
        {
            var label = button.GetComponentInChildren<Text>(true); label.resizeTextMinSize = 20; label.resizeTextMaxSize = label.fontSize = 28;
        }
        store.catalogLayer.SetActive(true); store.openShop.gameObject.SetActive(false); EditorUtility.SetDirty(store);
    }
    [MenuItem("CookAndRun/개발 도구/상점/초기 화면 표시 적용")]
    public static void ApplyInitialUI()
    {
        EditStore(store =>
        {
            ConfigureStoreText(store); ConfigureRoundedUi(store);
            store.catalogLayer.SetActive(true); store.openShop.gameObject.SetActive(false);
        });
        Debug.Log("Store shared font, centered title, compact back button and removed close control saved.");
    }
    [MenuItem("CookAndRun/개발 도구/상점/전체 상품과 레벨 조작 적용")]
    public static void ApplyCatalogPages()
    {
        EditStore(ConfigureCatalogGrid, () =>
        {
            foreach (string name in MachineArtwork) ImportArt(name);
            PrepareOffers();
        }, true);
        Debug.Log("Store all-product grid and owned/applied level controls saved.");
    }
    [MenuItem("CookAndRun/개발 도구/상점/상품 그림과 상인 분리 적용")]
    public static void ApplyVisualRefresh()
    {
        EditStore(store =>
        {
            string[] ids = { ProgressionSettings.SpatulaId, ProgressionSettings.FryerSpeedMachineId, ProgressionSettings.PattyBurnGuardId,
                ProgressionSettings.FryBurnGuardId, ProgressionSettings.AutoPattyMachineId, ProgressionSettings.AutoFryMachineId };
            for (int i = 0; i < ids.Length; i++)
            {
                var product = store.products.Single(p => p.id == ids[i]);
                product.artwork.sprite = Art(MachineArtwork[i]); product.artwork.preserveAspect = true;
            }
            ConfigureDescriptionPreviews(store);
            ConfigureSeparatedMerchant(store);
        }, () =>
        {
            foreach (string name in MachineArtwork) ImportArt(name);
            ImportArt("StoreInterior_LeftMerchant"); ImportArt("StoreMechanic");
        }, true);
        Debug.Log("Store visual assets, separated mechanic and calculated product descriptions saved.");
    }
    [MenuItem("CookAndRun/개발 도구/상점/상품 설명만 적용")]
    public static void ApplyDescriptionText()
    {
        WithSceneSetup(() =>
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var store = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<StoreScreen>(true)).Single();
            ConfigureDescriptionPreviews(store);
            EditorUtility.SetDirty(store);
            foreach (var product in store.products) EditorUtility.SetDirty(product.description);
            // 문구 전용 변경은 기존 배치를 다시 계산하지 않고 저장한다.
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        });
    }
    static void ConfigureDescriptionPreviews(StoreScreen store)
    {
        var settings = AssetDatabase.LoadAssetAtPath<ProgressionSettings>("Assets/Resources/ProgressionSettings.asset");
        foreach (var product in store.products)
            if (ProgressionSettings.IsUpgradeable(product.id))
                product.description.text = store.GetUpgradeDescription(product.id, 0, 0, settings.shopItems.Single(o => o.id == product.id).maxLevel);
            else if (product.id == ProgressionSettings.AutoPattyMachineId)
                product.description.text = product.catalogDescription = StoreScreen.AutoPattyDescription;
            else if (product.id == ProgressionSettings.AutoFryMachineId)
                product.description.text = product.catalogDescription = StoreScreen.AutoFryDescription;
    }
    static void ConfigureSeparatedMerchant(StoreScreen store)
    {
        ImportArt("StoreMechanic");
        var clip = store.shopBackdrop.transform.Find("MerchantBehindCounter") as RectTransform;
        if (clip == null) clip = Rect("MerchantBehindCounter", store.shopBackdrop.transform, Vector2.zero);
        if (clip.GetComponent<RectMask2D>() == null) clip.gameObject.AddComponent<RectMask2D>();
        var character = clip.Find("StoreMechanic")?.GetComponent<Image>();
        if (character == null) character = Rect("StoreMechanic", clip, Vector2.zero).gameObject.AddComponent<Image>();
        character.sprite = Art("StoreMechanic"); character.preserveAspect = true; character.raycastTarget = false;
        store.merchant = character; store.merchantOcclusion = clip;
        ConfigureMerchantDialogue(store);
    }
    static void ConfigureCatalogGrid(StoreScreen store)
    {
        string[] ids = { ProgressionSettings.SpatulaId, ProgressionSettings.FryerSpeedMachineId, ProgressionSettings.PattyBurnGuardId,
            ProgressionSettings.FryBurnGuardId, ProgressionSettings.AutoPattyMachineId, ProgressionSettings.AutoFryMachineId };
        string[] titles = { "패티 조리 단축", "감자튀김 조리 단축", "패티 탐 방지", "감자튀김 탐 방지", "패티 자동 조리", "감자튀김 자동 조리" };
        string[] descriptions = { "", "", "", "", StoreScreen.AutoPattyDescription, StoreScreen.AutoFryDescription };
        var settings = AssetDatabase.LoadAssetAtPath<ProgressionSettings>("Assets/Resources/ProgressionSettings.asset");
        var existing = store.products.ToDictionary(x => x.id);
        var catalog = new StoreScreen.Product[ids.Length];
        for (int i = 0; i < ids.Length; i++)
        {
            if (!existing.TryGetValue(ids[i], out var product))
                product = Product(store.window, ids[i], MachineArtwork[i]);
            product.catalogTitle = titles[i]; product.catalogDescription = descriptions[i]; product.previewOnly = false;
            product.artwork.sprite = Art(MachineArtwork[i]); product.artwork.preserveAspect = true; product.artwork.raycastTarget = false;
            product.title.text = product.TitleAtLevel(0);
            product.buy.onClick = new Button.ButtonClickedEvent(); product.buy.interactable = true;
            UnityEventTools.AddStringPersistentListener(product.buy.onClick, store.BuyProduct, product.id);
            product.buy.GetComponentInChildren<Text>().text = product.ActionLabel(false);
            int? price = settings.shopItems.Single(offer => offer.id == product.id).GetNextPrice(0);
            product.price.text = price.HasValue ? price.Value.ToString("N0") + "원" : "가격 미정";
            product.card.gameObject.SetActive(true);
            catalog[i] = product;
        }
        store.products = catalog;
        store.message.text = "강화하거나 설치한 장비는 다음 조리부터 사용할 수 있어요.";
        ImportArt("StoreInterior_LeftMerchant");
        store.shopBackdrop.sprite = Art("StoreInterior_LeftMerchant");
        store.shopBackdrop.preserveAspect = true;
        if (store.originalComposition != null) store.originalComposition.gameObject.SetActive(false);
        foreach (string oldName in new[] { "PreviousStorePage", "NextStorePage", "StorePageIndicator" })
        {
            var obsolete = store.window.Find(oldName);
            if (obsolete != null) Object.DestroyImmediate(obsolete.gameObject);
        }
        var shade = store.catalogLayer.GetComponent<Image>();
        if (shade != null) { shade.color = Color.clear; shade.raycastTarget = false; }
        foreach (var product in store.products)
        {
            product.card.gameObject.SetActive(true);
            if (!ProgressionSettings.IsUpgradeable(product.id)) continue;
            product.lowerLevel = ExistingButton(product.card, "LowerAppliedLevel", "-");
            product.higherLevel = ExistingButton(product.card, "HigherAppliedLevel", "+");
            product.appliedLevelLabel = product.card.Find("AppliedLevel")?.GetComponent<Text>() ?? Label("AppliedLevel", product.card, "미보유", 20);
            product.appliedLevelLabel.raycastTarget = false;
            product.lowerLevel.onClick = new Button.ButtonClickedEvent(); product.higherLevel.onClick = new Button.ButtonClickedEvent();
            UnityEventTools.AddStringPersistentListener(product.lowerLevel.onClick, store.DecreaseAppliedLevel, product.id);
            UnityEventTools.AddStringPersistentListener(product.higherLevel.onClick, store.IncreaseAppliedLevel, product.id);
            product.lowerLevel.interactable = product.higherLevel.interactable = false;
            product.lowerLevel.gameObject.SetActive(false);
            product.higherLevel.gameObject.SetActive(false);
            product.appliedLevelLabel.gameObject.SetActive(false);
        }
        ConfigureDescriptionPreviews(store);
        ConfigureSeparatedMerchant(store);
        ConfigureStoreText(store);
        ConfigureRoundedUi(store);
    }
    static void ConfigureRoundedUi(StoreScreen store)
    {
        // 창 장식은 원래 9-slice 이미지를 유지하고 배경만 둥근 마스크 안에 그린다.
        var source = store.window.GetComponent<Image>();
        var clip = store.window.Find("RoundedWindowBackground") as RectTransform;
        if (clip == null) clip = Rect("RoundedWindowBackground", store.window, Vector2.zero);
        Stretch(clip); clip.SetAsFirstSibling();
        var maskGraphic = clip.GetComponent<StoreRoundedGraphic>() ?? clip.gameObject.AddComponent<StoreRoundedGraphic>();
        maskGraphic.drawFrame = false; maskGraphic.cornerRadius = 32; maskGraphic.raycastTarget = false;
        var mask = clip.GetComponent<Mask>() ?? clip.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = false;
        var artwork = clip.Find("OriginalFrame") as RectTransform;
        if (artwork == null) artwork = Rect("OriginalFrame", clip, Vector2.zero);
        Stretch(artwork);
        var image = artwork.GetComponent<Image>() ?? artwork.gameObject.AddComponent<Image>();
        image.sprite = source.sprite; image.type = source.type; image.color = source.color;
        image.preserveAspect = source.preserveAspect; image.fillCenter = source.fillCenter;
        image.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier; image.raycastTarget = false;
        source.enabled = false;
        foreach (var frame in store.GetComponentsInChildren<DeliveryPixelButton>(true))
        {
            var go = frame.gameObject; var shade = frame.color; bool raycast = frame.raycastTarget;
            var button = go.GetComponentInParent<Button>(true);
            bool target = button != null && button.targetGraphic == frame;
            Object.DestroyImmediate(frame);
            var rounded = go.GetComponent<StoreRoundedGraphic>() ?? go.AddComponent<StoreRoundedGraphic>();
            rounded.color = shade; rounded.raycastTarget = raycast;
            if (target) button.targetGraphic = rounded;
        }
        foreach (var product in store.products)
        {
            var face = product.card.Find("CasualFrame").GetComponent<StoreRoundedGraphic>();
            face.catalogBand = product.id switch {
                ProgressionSettings.SpatulaId or ProgressionSettings.FryerSpeedMachineId => StoreRoundedGraphic.CatalogBand.CookingTime,
                ProgressionSettings.PattyBurnGuardId or ProgressionSettings.FryBurnGuardId => StoreRoundedGraphic.CatalogBand.BurnGuard,
                _ => StoreRoundedGraphic.CatalogBand.Automation
            };
            product.title.color = new Color32(255, 248, 224, 255);
            if (product.appliedLevelLabel == null) continue;
            var label = product.appliedLevelLabel.rectTransform;
            var bg = product.card.Find("AppliedLevelBackground") as RectTransform;
            if (bg == null) bg = Rect("AppliedLevelBackground", product.card, label.sizeDelta);
            int labelIndex = label.GetSiblingIndex();
            if (bg.GetSiblingIndex() < labelIndex) labelIndex--;
            bg.SetSiblingIndex(labelIndex);
            product.levelBackground = bg.GetComponent<StoreRoundedGraphic>() ?? bg.gameObject.AddComponent<StoreRoundedGraphic>();
            product.levelBackground.color = new Color(1, .96f, .84f); product.levelBackground.borderWidth = 3;
            product.levelBackground.cornerRadius = 12; product.levelBackground.raycastTarget = false;
            bg.gameObject.SetActive(product.appliedLevelLabel.gameObject.activeSelf);
        }
        ConfigureSigns(store);
    }
    static void ConfigureSigns(StoreScreen store)
    {
        // 지도와 같은 간판, 플레이 화면과 같은 지갑·복귀 스프라이트를 사용한다.
        var sign = store.heading.transform.Find("Marquee") as RectTransform;
        if (sign == null) sign = Rect("Marquee", store.heading.transform, Vector2.zero);
        Stretch(sign);
        var titleArt = sign.GetComponent<Image>() ?? sign.gameObject.AddComponent<Image>();
        titleArt.sprite = Art("ShopMarquee"); titleArt.preserveAspect = true; titleArt.raycastTarget = false;
        store.heading.enabled = titleArt.sprite == null;

        var walletArt = store.walletBadge.GetComponent<Image>() ?? store.walletBadge.gameObject.AddComponent<Image>();
        walletArt.sprite = HudSprite("money_UI"); walletArt.color = Color.white;
        walletArt.preserveAspect = true; walletArt.raycastTarget = false;
        store.walletBadge.Find("CasualFrame").gameObject.SetActive(false);
        var amount = store.wallet.rectTransform;
        amount.anchorMin = new Vector2(.28f, .14f); amount.anchorMax = new Vector2(.90f, .86f);
        amount.offsetMin = amount.offsetMax = Vector2.zero;
        store.wallet.lineSpacing = .9f; store.wallet.text = "보유 금액\n0원";

        var arrow = store.back.GetComponent<Image>();
        arrow.sprite = HudSprite("Go_To_Back_UI"); arrow.enabled = true; arrow.color = Color.white;
        arrow.preserveAspect = true; arrow.raycastTarget = true;
        store.back.targetGraphic = arrow; store.back.transform.Find("PixelFrame").gameObject.SetActive(false);
        store.back.GetComponentInChildren<Text>(true).enabled = false;
    }
    static Sprite HudSprite(string name)
    {
        string path = "Assets/Sprites/Button_UI/" + name + ".png";
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single(s => s.name == name + "_0");
    }
    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
    static void ConfigureStoreText(StoreScreen store)
    {
        var font = DeliveryReadableStyle.GameFont;
        if (font == null) throw new InvalidOperationException("게임 공용 한글 폰트가 없습니다.");
        foreach (var text in store.GetComponentsInChildren<Text>(true))
        {
            text.font = font; text.fontStyle = FontStyle.Normal;
        }
        store.heading.text = "상점";
        store.heading.rectTransform.SetParent(store.transform, false);
        Center(store.heading.rectTransform); store.heading.transform.SetAsLastSibling();
        store.heading.alignment = TextAnchor.MiddleCenter; store.heading.raycastTarget = false;
        var outline = store.heading.GetComponent<Outline>() ?? store.heading.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1, .95f, .79f); outline.effectDistance = new Vector2(2, -2);
        store.back.GetComponentInChildren<Text>(true).text = "뒤로 가기";
        var close = store.window.Find("CloseCatalog");
        if (close != null) Object.DestroyImmediate(close.gameObject);
        store.closeCatalog = null;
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
            price = Label("Price", card, "0원", 30), buy = DeliveryReadableStyle.CreateButton(card, "BuyMachine", "강화하기") };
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
