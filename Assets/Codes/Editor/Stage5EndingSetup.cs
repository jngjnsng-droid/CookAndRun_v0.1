using System;
using System.IO;
using System.Linq;
using CookAndRun.Opening;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object=UnityEngine.Object;

/// <summary>프론트: 엔딩 원본 PNG는 보존하고 실제 4×2/2×1 분할, 발 위치, 고정 PPU와 설정 에셋만 연결한다.</summary>
public static class Stage5EndingSetup
{
    const string SettingsPath="Assets/Resources/Stage5EndingSettings.asset";
    [InitializeOnLoadMethod] static void Install()
    {
        EditorApplication.delayCall+=()=> {
            if(!EditorApplication.isPlayingOrWillChangePlaymode && !File.Exists(SettingsPath))Configure();
        };
    }
    /// <summary>프론트: 에셋 추가 후 메뉴에서 호출. 씬은 저장하지 않으며 기존 조정 대사/시간은 유지한다. 누락 에셋은 예외로 알린다.</summary>
    [MenuItem("CookAndRun/Stage 5/Connect Ending Assets")]
    public static void Configure()
    {
        var s=AssetDatabase.LoadAssetAtPath<Stage5EndingSettings>(SettingsPath);
        bool created=s==null;if(created)s=ScriptableObject.CreateInstance<Stage5EndingSettings>();
        s.chef=Sheet(Find("요리사 라이벌 대결의 8컷 엔딩-2"),4,2,"EndingChef");
        s.rival=Sheet(Find("CEO 셰프의 여덟 가지 반응-1"),4,2,"EndingRival");
        s.homeChef=Sheet(Find("요리사의 조용한 에필로그-4"),4,2,"HomeChef");
        s.hostReaction=Sheet(Find("마이크 든 TV 진행자, 두 표정-3"),2,1,"HostReaction");
        s.evidence=Background(Find("배달 가방과 주방 침입 증거-6"),"Evidence");
        s.firstNews=Background(Find("스마트폰 속 배달 방해 단독 보도-8"),"FirstNews");
        s.closureNews=Background(Find("영업 종료 후속 보도 스마트폰-7"),"ClosureNews");
        s.closedStore=Background(Find("영업 종료한 라이벌 버거 매장-5"),"ClosedStore");
        s.opening=AssetDatabase.LoadAssetAtPath<Stage5OpeningSettings>("Assets/Resources/Stage5OpeningSettings.asset");
        s.homeKitchen=AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Backgrounds/verification_restored.png").OfType<Sprite>().Single();
        s.orderSound=Resources.Load<AudioClip>("Audio/CookAndRun/22-order-arrived");
        if(created)AssetDatabase.CreateAsset(s,SettingsPath);
        EditorUtility.SetDirty(s);AssetDatabase.SaveAssets();
    }
    static string Find(string stem)=>Directory.EnumerateFiles("Assets/Sprites/Stage5/ending","*.png",SearchOption.AllDirectories)
        .Single(p=>Path.GetFileNameWithoutExtension(p).Normalize()==stem.Normalize()).Replace('\\','/');
    static Sprite Background(string path,string label)
    {
        var t=new Texture2D(2,2);ImageConversion.LoadImage(t,File.ReadAllBytes(path));
        var rect=new Rect(0,0,t.width,t.height);Object.DestroyImmediate(t);
        Import(path,new[]{Slice(label,rect,Vector2.one*.5f)},100);
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single();
    }
    static Sprite[] Sheet(string path,int columns,int rows,string label)
    {
        var t=new Texture2D(2,2);ImageConversion.LoadImage(t,File.ReadAllBytes(path));var pixels=t.GetPixels32();
        var rects=new SpriteRect[columns*rows];var heights=new float[rects.Length];
        for(int i=0;i<rects.Length;i++) {
            int x0=Mathf.RoundToInt(i%columns*t.width/(float)columns),x1=Mathf.RoundToInt((i%columns+1)*t.width/(float)columns);
            int y0=Mathf.RoundToInt((rows-1-i/columns)*t.height/(float)rows),y1=Mathf.RoundToInt((rows-i/columns)*t.height/(float)rows);
            int low=y1,high=y0;
            for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)if(pixels[y*t.width+x].a>180){low=Math.Min(low,y);high=Math.Max(high,y);}
            int left=x1,right=x0;
            // 걷기도 발의 최하단을 접지선으로 쓰며 손/모자 여백은 피벗에서 제외한다.
            for(int y=low;y<=low+(high-low)*.12f;y++)for(int x=x0;x<x1;x++)
                if(pixels[y*t.width+x].a>180){left=Math.Min(left,x);right=Math.Max(right,x);}
            rects[i]=Slice(label+"_"+i.ToString("00"),new Rect(x0,y0,x1-x0,y1-y0),new Vector2(((left+right+1)*.5f-x0)/(x1-x0),(float)(low-y0)/(y1-y0)));
            heights[i]=high-low+1;
        }
        Object.DestroyImmediate(t);
        // 시트별 고정 PPU로 해상도 차이만 보정한다. 개별 프레임 크기를 맞추려고 매번 확대하지 않는다.
        float reference=heights.Take(columns).OrderBy(h=>h).ElementAt(columns/2);
        Import(path,rects,reference);
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
    }
    static SpriteRect Slice(string name,Rect rect,Vector2 pivot)=>new SpriteRect{name=name,rect=rect,pivot=pivot,alignment=SpriteAlignment.Custom,spriteID=new GUID(Hash128.Compute("CookAndRun.Stage5Ending."+name).ToString())};
    static void Import(string path,SpriteRect[] rects,float ppu)
    {
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;
        importer.spritePixelsPerUnit=ppu;importer.maxTextureSize=8192;
        var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply();importer.SaveAndReimport();
    }
}
