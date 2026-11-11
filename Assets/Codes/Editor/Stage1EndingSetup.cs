using System.Linq;
using CookAndRun.Opening;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>새로 제공된 엔딩 PNG 두 장만 분할/연결한다. 기존 씬을 재저장하지 않는다.</summary>
public static class Stage1EndingSetup
{
    const string ChefPath = "Assets/Sprites/stage1/Ani/쿡앤런 꼬마 요리사 12프레임 엔딩.png";
    const string PhonePath = "Assets/Sprites/stage1/Ani/나란한 픽셀폰과 새 리뷰 알림.png";
    const string SettingsPath = "Assets/Resources/Stage1EndingSettings.asset";
    [InitializeOnLoadMethod]
    static void InstallOnce()
    {
        EditorApplication.delayCall += () => {
            if(!EditorApplication.isPlayingOrWillChangePlaymode && !System.IO.File.Exists(SettingsPath) &&
                System.IO.File.Exists(ChefPath) && System.IO.File.Exists(PhonePath)) Configure();
        };
    }
    [MenuItem("CookAndRun/Stage 1/Connect Ending Assets")]
    public static void Configure()
    {
        var rects=new SpriteRect[12];
        // 실제 알파 경계: 서기 y=322/323, 눕기 y=306 (각 셀 좌상단 기준).
        // x 피벗은 모든 셀에서 180: 기울어지는 그림 자체의 움직임을 보존한다.
        for(int i=0;i<12;i++)
            rects[i]=Slice("EndingChef_"+i.ToString("00"),new Rect(i%4*362,(2-i/4)*362,362,362),
                new Vector2(180f/362,(i<4?40f:i<8?39f:56f)/362));
        Import(ChefPath,rects);
        // 원본 1774x887. 두 테두리 알파 경계는 533x860으로 같고 여백만 다르다.
        Import(PhonePath,new[]{Slice("PhoneBefore",new Rect(214,14,533,860),Vector2.one*.5f),
            Slice("PhoneAfter",new Rect(1027,14,533,860),Vector2.one*.5f)});
        var settings=AssetDatabase.LoadAssetAtPath<Stage1EndingSettings>(SettingsPath);
        bool created=settings==null;
        if(created)settings=ScriptableObject.CreateInstance<Stage1EndingSettings>();
        settings.characterFrames=AssetDatabase.LoadAllAssetsAtPath(ChefPath).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        var phones=AssetDatabase.LoadAllAssetsAtPath(PhonePath).OfType<Sprite>().ToDictionary(s=>s.name);
        settings.phoneBefore=phones["PhoneBefore"]; settings.phoneAfter=phones["PhoneAfter"];
        if(created)settings.notificationSound=Resources.Load<AudioClip>("Audio/CookAndRun/22-order-arrived");
        if(created)AssetDatabase.CreateAsset(settings,SettingsPath);
        EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
    }
    static SpriteRect Slice(string name,Rect rect,Vector2 pivot) => new SpriteRect {
        name=name,rect=rect,pivot=pivot,alignment=SpriteAlignment.Custom,
        spriteID=new GUID(Hash128.Compute("CookAndRun.Stage1Ending."+name).ToString())
    };
    static void Import(string path,SpriteRect[] rects)
    {
        AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;
        importer.spritePixelsPerUnit=100;importer.maxTextureSize=2048;
        var factory=new SpriteDataProviderFactories();factory.Init();
        var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply();importer.SaveAndReimport();
    }
}
