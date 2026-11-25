using System;
using System.IO;
using System.Linq;
using CookAndRun.Opening;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object=UnityEngine.Object;

/// <summary>프론트: 엔딩 원본 PNG는 보존하고 실제 4×2/2×1 분할, 발 위치, 고정 PPU와 설정 에셋만 연결한다.</summary>
public static class Stage4EndingSetup
{
    const string SettingsPath="Assets/Resources/Stage4EndingSettings.asset";
    [InitializeOnLoadMethod] static void Install()
    {
        EditorApplication.delayCall+=()=> {
            if(!EditorApplication.isPlayingOrWillChangePlaymode && (!File.Exists(SettingsPath) || AssetDatabase.LoadAssetAtPath<Stage4EndingSettings>(SettingsPath)?.park==null))Configure();
        };
    }
    /// <summary>프론트: 에셋 추가 후 메뉴에서 호출. 씬은 저장하지 않으며 기존 조정 대사/시간은 유지한다. 누락 에셋은 예외로 알린다.</summary>
    [MenuItem("CookAndRun/Stage 4/Connect Ending Assets")]
    public static void Configure()
    {
        var s=AssetDatabase.LoadAssetAtPath<Stage4EndingSettings>(SettingsPath);
        bool created=s==null;if(created)s=ScriptableObject.CreateInstance<Stage4EndingSettings>();
        s.chef=Sheet(Find("배달 영웅의 8컷 엔딩 스프라이트-2"),4,2,"EndingChef");
        s.secretary=Sheet(Find("묶인 배달원 비서의 8가지 반응-1"),4,2,"EndingSecretary");
        s.boss=Sheet(Find("햄버거 모자 CEO의 6종 사무실 스프라이트-1"),3,2,"SeatedBoss");
        s.office=Background(Find("고층 도심 전망 픽셀 오피스"),"Office");
        // 공원 원본 임포트 설정/씬은 보존한다. 파일명 변경 시 기존 씬 GUID로도 찾는다.
        string park=Directory.EnumerateFiles("Assets","park_delivery.png",SearchOption.AllDirectories).FirstOrDefault();
        if(park==null)park=AssetDatabase.GUIDToAssetPath("73cac46d670a464448d0959cfd9651b7");
        if(!string.IsNullOrEmpty(park))s.park=AssetDatabase.LoadAllAssetsAtPath(park).OfType<Sprite>().FirstOrDefault();
        if(s.park==null)Debug.LogWarning("Stage4Ending: park_delivery.png 원본 누락. 공원 배경을 설정에 연결해야 엔딩을 재생할 수 있습니다.");
        if(created)AssetDatabase.CreateAsset(s,SettingsPath);
        EditorUtility.SetDirty(s);AssetDatabase.SaveAssets();
    }
    static string Find(string stem)=>Directory.EnumerateFiles("Assets/Sprites/stage4/ending","*.png",SearchOption.AllDirectories)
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
    static SpriteRect Slice(string name,Rect rect,Vector2 pivot)=>new SpriteRect{name=name,rect=rect,pivot=pivot,alignment=SpriteAlignment.Custom,spriteID=new GUID(Hash128.Compute("CookAndRun.Stage4Ending."+name).ToString())};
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
