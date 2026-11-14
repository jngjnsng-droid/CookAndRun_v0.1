using System.Linq;
using CookAndRun.Opening;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
/// <summary>프론트 에셋 연결: 제공된 stage2 두 PNG만 분할한다. 기존 씬/프리팹은 재저장하지 않는다.</summary>
public static class Stage2OpeningSetup
{
    const string ChefPath="Assets/Sprites/Stage2/Cinematics/잠에서 깨어나는 요리사 스프라이트.png";
    const string BannerPath="Assets/Sprites/Stage2/Cinematics/스테이지 2 특별한 주문 배너.png";
    const string SettingsPath="Assets/Resources/Stage2OpeningSettings.asset";
    [InitializeOnLoadMethod]
    static void InstallOnce()
    {
        EditorApplication.delayCall+=()=>{
            if(!EditorApplication.isPlayingOrWillChangePlaymode && !System.IO.File.Exists(SettingsPath) && System.IO.File.Exists(ChefPath))Configure();
        };
    }
    [MenuItem("CookAndRun/Stage 2/Connect Opening Assets")]
    public static void Configure()
    {
        // 362px 셀. 반투명 노이즈를 제외한 몸체/바닥 경계를 확인해 접지선을 맞춘다.
        // 누움→앉음→일어섬의 높이는 그대로 두고 X는 각 자세 몸체 중심을 사용한다.
        float[] x={194,184,172,171,190,181,170,160,208,188,168,161};
        float[] bottom={309,309,309,318,316,315,315,315,316,316,316,316};
        var rects=new SpriteRect[12];
        for(int i=0;i<12;i++)rects[i]=Slice("WakeChef_"+i.ToString("00"),new Rect(i%4*362,(2-i/4)*362,362,362),new Vector2(x[i]/362,(362-bottom[i])/362));
        Import(ChefPath,rects);
        Import(BannerPath,new[]{Slice("Stage2Banner",new Rect(58,122,2056,505),Vector2.one*.5f)});
        var settings=AssetDatabase.LoadAssetAtPath<Stage2OpeningSettings>(SettingsPath);
        bool created=settings==null;if(created)settings=ScriptableObject.CreateInstance<Stage2OpeningSettings>();
        settings.characterFrames=AssetDatabase.LoadAllAssetsAtPath(ChefPath).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        settings.stageBanner=AssetDatabase.LoadAllAssetsAtPath(BannerPath).OfType<Sprite>().Single();
        settings.tutorialBubble=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Tutorial/Opening/SpeechBubble.png");
        settings.dialogueFont=Resources.Load<Font>("Fonts/Cafe24Ssurround-v2.0");
        if(created)settings.notificationSound=Resources.Load<AudioClip>("Audio/CookAndRun/22-order-arrived");
        if(created)AssetDatabase.CreateAsset(settings,SettingsPath);
        EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
    }
    static SpriteRect Slice(string name,Rect rect,Vector2 pivot) => new SpriteRect {
        name=name,rect=rect,pivot=pivot,alignment=SpriteAlignment.Custom,
        spriteID=new GUID(Hash128.Compute("CookAndRun.Stage2Opening."+name).ToString())
    };
    static void Import(string path,SpriteRect[] rects)
    {
        AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;
        importer.spritePixelsPerUnit=100;importer.maxTextureSize=4096;
        var factory=new SpriteDataProviderFactories();factory.Init();
        var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply();importer.SaveAndReimport();
    }
}
