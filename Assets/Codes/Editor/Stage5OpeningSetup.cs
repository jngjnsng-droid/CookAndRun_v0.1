using System;
using System.IO;
using System.Linq;
using CookAndRun.Opening;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object=UnityEngine.Object;

public static class Stage5OpeningSetup
{
    const string SettingsPath="Assets/Resources/Stage5OpeningSettings.asset";
    [InitializeOnLoadMethod] static void Install()
    {
        EditorApplication.delayCall+=()=> {
            if(!EditorApplication.isPlayingOrWillChangePlaymode && !File.Exists(SettingsPath))Configure();
        };
    }
    /// <summary>프론트: 에셋 추가/교체 후 메뉴에서 호출. 기존 씬은 저장하지 않는다. 누락 파일은 예외로 알린다.</summary>
    [MenuItem("CookAndRun/Stage 5/Connect Opening Assets")]
    public static void Configure()
    {
        var s=AssetDatabase.LoadAssetAtPath<Stage5OpeningSettings>(SettingsPath);
        bool created=s==null;if(created)s=ScriptableObject.CreateInstance<Stage5OpeningSettings>();
        s.host=Sheet(Find("게임쇼 진행자 8포즈 픽셀 스프라이트-4"),4,2,"Host");
        s.chef=Sheet(Find("픽셀 셰프의 8프레임 오프닝"),4,2,"Chef");
        s.rival=Sheet(Find("라이벌 셰프 CEO의 8가지 포즈-5"),4,2,"Rival");
        s.chefMotion=Sheet(Find("18포즈 픽셀 셰프 스프라이트 시트-2"),6,3,"ChefMotion");
        s.rivalMotion=Sheet(Find("흑색 셰프 라이벌의 18프레임 픽셀 시트-6"),6,3,"RivalMotion");
        s.spotlight=Background(Find("빈 무대의 황금빛 스포트라이트"),"Spotlight");
        // 실제 확인한 파노라마: 중앙 냉장고 두 대, 양옆의 빈 조립 작업대.
        s.kitchen=Background(Find("ChatGPT 이미지 2026년 11월 23일 오후 05_11_27"),"DuelKitchen");
        s.floorY=.18f;s.chefMeetX=.466f;s.rivalMeetX=.537f;
        s.chefStartX=.371f;s.rivalStartX=.616f;s.characterHeight=.27f;
        if(created)AssetDatabase.CreateAsset(s,SettingsPath);
        EditorUtility.SetDirty(s);AssetDatabase.SaveAssets();
    }
    /// <summary>테스트/프론트: 기존 Stage5_Start 씬에서 독립 미리보기. 저장하지 않은 작업이 있으면 Unity 저장 대화상자를 따른다.</summary>
    [MenuItem("CookAndRun/Stage 5/Preview Opening")]
    public static void Preview()
    {
        StageCutscenePreview.Open(5,false);
    }
    static string Find(string stem)=>Directory.EnumerateFiles("Assets/Sprites/Stage5","*.png",SearchOption.AllDirectories)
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
    static SpriteRect Slice(string name,Rect rect,Vector2 pivot)=>new SpriteRect{name=name,rect=rect,pivot=pivot,alignment=SpriteAlignment.Custom,spriteID=new GUID(Hash128.Compute("CookAndRun.Stage5."+name).ToString())};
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
