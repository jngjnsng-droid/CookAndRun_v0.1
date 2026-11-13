using System.Linq;
using CookAndRun.Opening;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
/// <summary>기존 원본 PNG는 보존하고 분할/피벗/설정 참조만 연결한다.</summary>
public static class Stage3EndingSetup
{
    const string ChefPath="Assets/Sprites/stage3/걱정하는 픽셀 캐릭터의 무대 엔딩.png";
    const string SettingsPath="Assets/Resources/Stage3EndingSettings.asset";
    [InitializeOnLoadMethod]
    static void InstallOnce()
    {
        EditorApplication.delayCall+=()=>{
            if(!EditorApplication.isPlayingOrWillChangePlaymode && !System.IO.File.Exists(SettingsPath) && System.IO.File.Exists(ChefPath))Configure();
        };
    }
    [MenuItem("CookAndRun/Stage 3/Connect Ending Assets")]
    public static void Configure()
    {
        // 1448x1086, 362px 정사각 셀. 알파>128 발바닥 12px 구간 중심과 바닥을 피벗으로 사용한다.
        float[] x={213,185.5f,158,130,213.5f,186,158,130,213.5f,186,158,129.5f};
        float[] y={63,63,63,63,62,62,62,62,63,63,63,63};
        var frames=new SpriteRect[12];
        for(int i=0;i<12;i++)frames[i]=Slice("EndingChef_"+i.ToString("00"),new Rect(i%4*362,(2-i/4)*362,362,362),new Vector2(x[i]/362,y[i]/362));
        Import(ChefPath,frames);
        var settings=AssetDatabase.LoadAssetAtPath<Stage3EndingSettings>(SettingsPath);bool created=settings==null;
        if(created)settings=ScriptableObject.CreateInstance<Stage3EndingSettings>();
        settings.characterFrames=AssetDatabase.LoadAllAssetsAtPath(ChefPath).OfType<Sprite>().OrderBy(f=>f.name).ToArray();
        if(created)AssetDatabase.CreateAsset(settings,SettingsPath);
        EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
    }
    static SpriteRect Slice(string name,Rect rect,Vector2 pivot) => new SpriteRect {
        name=name,rect=rect,pivot=pivot,alignment=SpriteAlignment.Custom,
        spriteID=new GUID(Hash128.Compute("CookAndRun.Stage3Ending."+name).ToString())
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
