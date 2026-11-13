using System.Linq;
using CookAndRun.Opening;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
/// <summary>튜토리얼 원본 이미지 분할/설정 연결. 씬과 원본 픽셀, 이미 설정한 대사/시간을 보존한다.</summary>
public static class TutorialOpeningSetup
{
    const string Root="Assets/Sprites/Tutorial/Opening/";
    const string ChefPath="Assets/Sprites/Tutorial/Opening/휴대폰을 확인하는 꼬마 셰프.png";
    const string WalletPath="Assets/Sprites/Tutorial/Opening/내 지갑을 담은 픽셀 스마트폰-1.png";
    const string NewsPath="Assets/Sprites/Tutorial/Opening/맛집 뉴스가 뜬 픽셀폰-2.png";
    const string ExclamationPath="Assets/Sprites/Tutorial/Opening/따뜻한 황금빛 픽셀 느낌표.png";
    const string SettingsPath="Assets/Resources/TutorialOpeningSettings.asset";
    [InitializeOnLoadMethod]
    static void InstallOnce()
    {
        EditorApplication.delayCall+=()=>{
            if(!EditorApplication.isPlayingOrWillChangePlaymode && !System.IO.File.Exists(SettingsPath) && System.IO.File.Exists(ChefPath))Configure();
        };
    }
    [MenuItem("CookAndRun/Tutorial/Connect Opening Assets")]
    public static void Configure()
    {
        // 1774x887은 4x2로 나누어 떨어지지 않는다. 정수 경계를 공유하고 추가 확대 없이 픽셀을 보존한다.
        int[] edges={0,444,887,1330,1774};float[] x={217,216.5f,217,217,217,216.5f,217,218};
        var frames=new SpriteRect[8];
        for(int i=0;i<8;i++)
        {
            float width=edges[i%4+1]-edges[i%4],height=i<4?444:443;
            frames[i]=Slice("PhoneChef_"+i.ToString("00"),new Rect(edges[i%4],i<4?443:0,width,height),new Vector2(x[i]/width,(i<4?40:38)/height));
        }
        Import(ChefPath,frames);
        // 투명 여백/희미한 외곽 노이즈를 제외한 실제 느낌표 영역. 원본 PNG는 보존한다.
        Import(ExclamationPath,new[]{Slice("OrderExclamation",new Rect(254,76,514,1349),Vector2.one*.5f)});
        Import(WalletPath,new[]{Slice("WalletPhone",new Rect(0,0,1024,1536),Vector2.one*.5f)});
        Import(NewsPath,new[]{Slice("NewsPhone",new Rect(0,0,1024,1536),Vector2.one*.5f)});
        foreach(var file in new[]{"ChefSigh.png","ChefResolve.png","SpeechBubble.png"})AssetDatabase.ImportAsset(Root+file);
        var settings=AssetDatabase.LoadAssetAtPath<TutorialOpeningSettings>(SettingsPath);bool created=settings==null;
        if(created)settings=ScriptableObject.CreateInstance<TutorialOpeningSettings>();
        settings.sighSheet=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"ChefSigh.png");
        settings.resolveSheet=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"ChefResolve.png");
        settings.speechBubble=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"SpeechBubble.png");
        settings.phoneFrames=AssetDatabase.LoadAllAssetsAtPath(ChefPath).OfType<Sprite>().OrderBy(f=>f.name).ToArray();
        settings.walletPhone=AssetDatabase.LoadAllAssetsAtPath(WalletPath).OfType<Sprite>().Single();
        settings.orderExclamation=AssetDatabase.LoadAllAssetsAtPath(ExclamationPath).OfType<Sprite>().Single();
        settings.newsPhone=AssetDatabase.LoadAllAssetsAtPath(NewsPath).OfType<Sprite>().Single();
        if(created)AssetDatabase.CreateAsset(settings,SettingsPath);
        EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
    }
    static SpriteRect Slice(string name,Rect rect,Vector2 pivot) => new SpriteRect {
        name=name,rect=rect,pivot=pivot,alignment=SpriteAlignment.Custom,
        spriteID=new GUID(Hash128.Compute("CookAndRun.TutorialOpening."+name).ToString())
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
