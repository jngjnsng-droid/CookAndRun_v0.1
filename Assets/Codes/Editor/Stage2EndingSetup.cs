using System.Linq;
using CookAndRun.Opening;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
/// <summary>프론트 제공 에셋 연결. 캐릭터/카드/선택 휴대폰 원본을 보존하고 임포트 분할만 설정한다.</summary>
public static class Stage2EndingSetup
{
    const string ChefPath="Assets/Sprites/Stage2/Cinematics/좋은 리뷰에 주먹 불끈-1.png";
    const string CardsPath="Assets/Sprites/Stage2/Cinematics/픽셀 아트 리뷰 카드 3종-2.png";
    const string PhonePath="Assets/Sprites/Stage2/Cinematics/우리 가게 리뷰 앱 화면-3.png";
    const string SettingsPath="Assets/Resources/Stage2EndingSettings.asset";
    [InitializeOnLoadMethod]
    static void InstallOnce()
    {
        EditorApplication.delayCall+=()=>{
            if(!EditorApplication.isPlayingOrWillChangePlaymode && !System.IO.File.Exists(SettingsPath) &&
                System.IO.File.Exists(ChefPath) && System.IO.File.Exists(CardsPath) && System.IO.File.Exists(PhonePath))Configure();
        };
    }
    [MenuItem("CookAndRun/Stage 2/Connect Ending Assets")]
    public static void Configure()
    {
        // 셀별 바닥 15px의 실제 발 접촉 범위 중심. 원본의 행 내 좌우 드리프트를 피벗으로 보정한다.
        float[] x={213.5f,183.5f,153,123.5f,213,183.5f,153,123.5f,213.5f,184,154,124};
        float[] bottom={317,317,317,316,317,317,317,317,317,316,315,315};
        var frames=new SpriteRect[12];
        for(int i=0;i<12;i++)frames[i]=Slice("ReviewChef_"+i.ToString("00"),new Rect(i%4*362,(2-i/4)*362,362,362),new Vector2(x[i]/362,(362-bottom[i])/362));
        Import(ChefPath,frames);
        Import(CardsPath,new[]{Slice("Review_01_Panda",new Rect(104,878,1007,378),Vector2.one*.5f),
            Slice("Review_02_Sparrow",new Rect(104,457,1007,380),Vector2.one*.5f),
            Slice("Review_03_Quokka",new Rect(104,38,1007,380),Vector2.one*.5f)});
        // 원본의 갈색 배경/테두리를 보존하고 같은 어두운 배경에 배치한다. 투명으로 간주하지 않는다.
        Import(PhonePath,new[]{Slice("ReviewPhone",new Rect(0,0,1024,1536),Vector2.one*.5f)});
        var settings=AssetDatabase.LoadAssetAtPath<Stage2EndingSettings>(SettingsPath);bool created=settings==null;
        if(created)settings=ScriptableObject.CreateInstance<Stage2EndingSettings>();
        settings.characterFrames=AssetDatabase.LoadAllAssetsAtPath(ChefPath).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        settings.reviewCards=AssetDatabase.LoadAllAssetsAtPath(CardsPath).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        settings.phoneScreen=AssetDatabase.LoadAllAssetsAtPath(PhonePath).OfType<Sprite>().Single();
        if(created)settings.cardSound=Resources.Load<AudioClip>("Audio/CookAndRun/04-order-paper");
        // 별도 놀람 음원이 없어 surpriseSound는 선택 사항으로 비워 둔다.
        if(created)AssetDatabase.CreateAsset(settings,SettingsPath);
        EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
    }
    static SpriteRect Slice(string name,Rect rect,Vector2 pivot) => new SpriteRect {
        name=name,rect=rect,pivot=pivot,alignment=SpriteAlignment.Custom,
        spriteID=new GUID(Hash128.Compute("CookAndRun.Stage2Ending."+name).ToString())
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
