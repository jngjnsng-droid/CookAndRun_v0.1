using System.Linq;
using CookAndRun.Opening;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>프론트 편집 도구: 확인된 원본 두 장만 분할하고 설정 참조를 저장한다. 씬/기존 공유 에셋은 재저장하지 않는다.</summary>
public static class Stage1OpeningSetup
{
    const string Directory = "Assets/Sprites/stage1/Ani/";
    const string ChefPath = "Assets/Sprites/stage1/Ani/월세 고지서를 든 햄버거 캐릭터.png";
    const string SettingsPath = "Assets/Resources/Stage1OpeningSettings.asset";

    [InitializeOnLoadMethod]
    static void InstallOnce()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && !System.IO.File.Exists(SettingsPath) &&
                System.IO.File.Exists(ChefPath) && System.IO.File.Exists(Directory + "RentProps.png")) Configure();
        };
    }

    [MenuItem("CookAndRun/Stage 1/Connect Opening Assets")]
    public static void Configure()
    {
        var chef = new SpriteRect[12];
        float[] footX = {213.5f,193,172,151.5f,216.5f,193.5f,165.5f,148.5f,217,193.5f,173,152.5f};
        float[] footY = {27,27,27,27,55,55,55,55,64,64,64,64};
        for (int i = 0; i < 12; i++)
            chef[i] = Slice("RentChef_" + i.ToString("00"), new Rect(i % 4 * 362, (2 - i / 4) * 362, 362, 362),
                new Vector2(footX[i] / 362, footY[i] / 362));
        Import(ChefPath, chef);
        // 실제 이미지의 투명 여백을 확인한 개별 범위. Unity 원점으로 변환하며 균일 격자를 사용하지 않는다.
        var props = new[]
        {
            Top("Invoice",83,24,285,299), Top("OverdueInvoice",428,24,289,301),
            Top("Stamp",786,84,375,188), Top("StampTool",1199,47,248,265),
            Top("Sigh0",92,353,202,154), Top("Sigh1",336,390,131,102), Top("Sigh2",503,415,73,59),
            Top("Sparkle",649,360,134,138), Top("Impact",845,360,194,119),
            Top("DeskInvoice",1090,389,364,104),
            Top("Speech0",31,533,477,189), Top("Speech1",532,534,475,188), Top("SpeechBlank",1027,534,478,187),
            Top("Order",126,727,237,269), Top("Stage1Banner",423,753,999,242)
        };
        Import(Directory + "RentProps.png", props);
        var settings = AssetDatabase.LoadAssetAtPath<Stage1OpeningSettings>(SettingsPath);
        bool created = settings == null;
        if (created) settings = ScriptableObject.CreateInstance<Stage1OpeningSettings>();
        settings.characterFrames = AssetDatabase.LoadAllAssetsAtPath(ChefPath).OfType<Sprite>().OrderBy(s => s.name).ToArray();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(Directory + "RentProps.png").OfType<Sprite>().ToDictionary(s => s.name);
        settings.referenceHeightPixels = 281;
        settings.invoice = sprites["Invoice"]; settings.overdueInvoice = sprites["OverdueInvoice"];
        settings.stampTool = sprites["StampTool"]; settings.stampImpact = sprites["Impact"];
        settings.sparkle = sprites["Sparkle"];
        settings.stageBanner = sprites["Stage1Banner"];
        settings.sighFrames = new[] { sprites["Sigh2"], sprites["Sigh1"], sprites["Sigh0"] };
        settings.tutorialBubble = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Tutorial/Opening/SpeechBubble.png");
        settings.dialogueFont = Resources.Load<Font>("Fonts/Cafe24Ssurround-v2.0");
        if (created)
        {
            settings.resolveSound = Resources.Load<AudioClip>("Audio/CookAndRun/06-burger-ready");
        }
        if (created) AssetDatabase.CreateAsset(settings, SettingsPath);
        EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets();
        Debug.Log("Stage1Opening: 12개 발 피벗/15개 개별 소품 분할 및 튜토리얼 말풍선·글꼴 연결 완료.");
    }
    static SpriteRect Top(string name, float left, float top, float width, float height) =>
        Slice(name, new Rect(left, 1024 - top - height, width, height), Vector2.one * .5f);
    static SpriteRect Slice(string name, Rect rect, Vector2 pivot) => new SpriteRect
    {
        name = name, rect = rect, pivot = pivot, alignment = SpriteAlignment.Custom,
        spriteID = new GUID(Hash128.Compute("CookAndRun.Stage1Opening." + name).ToString())
    };
    static void Import(string path, SpriteRect[] rects)
    {
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.filterMode = FilterMode.Point; importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
        importer.spritePixelsPerUnit = 100; importer.maxTextureSize = 2048;
        // 새 연출 전용 PNG에만 적용하며 공유 캐릭터/말풍선 임포트는 변경하지 않는다.
        var factory = new SpriteDataProviderFactories(); factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply(); importer.SaveAndReimport();
    }
}
