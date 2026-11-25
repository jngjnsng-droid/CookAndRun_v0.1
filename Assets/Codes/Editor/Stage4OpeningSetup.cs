using System.IO;
using System.Linq;
using CookAndRun.Opening;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>제공된 원본만 슬라이스하고 Resources 연결을 저장한다. 씬/프리팹은 재저장하지 않는다.</summary>
public static class Stage4OpeningSetup
{
    const string SettingsPath="Assets/Resources/Stage4OpeningSettings.asset";
    [InitializeOnLoadMethod]
    static void InstallOnce()
    {
        EditorApplication.delayCall+=()=> {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var settings=AssetDatabase.LoadAssetAtPath<Stage3OpeningSettings>(SettingsPath);
            // 원본 교체로 GUID가 바뀐 경우에도 기존 설정의 끊긴 프레임을 복구한다.
            if(settings==null || settings.characterFrames==null || settings.characterFrames.Length!=24 ||
                settings.characterFrames.Any(frame=>frame==null) || settings.disturbedIngredients==null)Configure();
        };
    }
    /// <summary>프론트 담당: 에셋 교체 후 메뉴로 재연결. 인자/반환 없음. 누락된 원본은 예외로 알려 기존 씬을 보존한다.</summary>
    [MenuItem("CookAndRun/Stage 4/Connect Opening Assets")]
    public static void Configure()
    {
        var settings=AssetDatabase.LoadAssetAtPath<Stage3OpeningSettings>(SettingsPath);
        bool created=settings==null;
        if(created)settings=ScriptableObject.CreateInstance<Stage3OpeningSettings>();
        string[] names={"쿠킹런 셰프 8프레임 포즈 시트","깨달음과 분노의 꼬마 셰프 스프라이트-3","주문을 받은 꼬마 셰프의 각오-2"};
        settings.characterFrames=new Sprite[24];settings.frameHeights=new float[24];
        for(int sheet=0;sheet<3;sheet++)
        {
            string path=Stage4Path(names[sheet]);
            var texture=new Texture2D(2,2);ImageConversion.LoadImage(texture,File.ReadAllBytes(path));
            int w=texture.width/4,h=texture.height/2;var pixels=texture.GetPixels32();var rects=new SpriteRect[8];
            for(int i=0;i<8;i++)
            {
                int left=i%4*w,bottom=(1-i/4)*h,minY=h,maxY=-1;
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(pixels[(bottom+y)*texture.width+left+x].a>180){minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}
                int minX=w,maxX=-1;
                // 발 영역만 측정: 손과 모자/알림 효과가 중심을 끌어당기지 않는다.
                for(int y=minY;y<=minY+(maxY-minY)*.12f;y++)for(int x=0;x<w;x++)
                    if(pixels[(bottom+y)*texture.width+left+x].a>180){minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);}
                rects[i]=Slice("Stage4_"+sheet+"_"+i,new Rect(left,bottom,w,h),new Vector2((minX+maxX+1)*.5f/w,(float)minY/h));
                settings.frameHeights[sheet*8+i]=maxY-minY+1;
            }
            Object.DestroyImmediate(texture);Import(path,rects);
            var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
            System.Array.Copy(sprites,0,settings.characterFrames,sheet*8,8);
        }
        settings.disturbedIngredients=Banner(Stage4Path("세 트레이 속 숨은 김과 김치"),"Stage4DisturbedIngredients");
        settings.stageBanner=Banner("Assets/Sprites/Stage4/스테이지 4_ 선을 넘은 장난-5.png","Stage4Banner");
        settings.tutorialBubble=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Tutorial/Opening/SpeechBubble.png");
        settings.dialogueFont=Resources.Load<Font>("Fonts/Cafe24Ssurround-v2.0");
        settings.orderSound=Resources.Load<AudioClip>("Audio/CookAndRun/22-order-arrived");
        settings.referenceHeightPixels=settings.frameHeights[0];
        if(created)AssetDatabase.CreateAsset(settings,SettingsPath);
        EditorUtility.SetDirty(settings);
        var stage3=Resources.Load<Stage3OpeningSettings>("Stage3OpeningSettings");
        if(stage3!=null) {
            stage3.stageBanner=Banner("Assets/Sprites/Stage3/Stage_Opening/스테이지 3_ 다가오는 그림자-4.png","Stage3Banner");
            EditorUtility.SetDirty(stage3);
        }
        AssetDatabase.SaveAssets();
    }
    static string Stage4Path(string name) => Directory.EnumerateFiles("Assets/Sprites/Stage4","*.png")
        .Single(path=>Path.GetFileNameWithoutExtension(path).Normalize()==name.Normalize()).Replace('\\','/');
    static Sprite Banner(string path,string name)
    {
        var t=new Texture2D(2,2);ImageConversion.LoadImage(t,File.ReadAllBytes(path));
        var pixels=t.GetPixels32();int x0=t.width,y0=t.height,x1=0,y1=0;
        for(int y=0;y<t.height;y++)for(int x=0;x<t.width;x++)if(pixels[y*t.width+x].a>0){x0=Mathf.Min(x0,x);y0=Mathf.Min(y0,y);x1=Mathf.Max(x1,x);y1=Mathf.Max(y1,y);}
        Object.DestroyImmediate(t);Import(path,new[]{Slice(name,new Rect(x0,y0,x1-x0+1,y1-y0+1),Vector2.one*.5f)});
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single();
    }
    static SpriteRect Slice(string name,Rect rect,Vector2 pivot)=>new SpriteRect {name=name,rect=rect,pivot=pivot,alignment=SpriteAlignment.Custom,spriteID=new GUID(Hash128.Compute("CookAndRun."+name).ToString())};
    static void Import(string path,SpriteRect[] rects)
    {
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;
        importer.spritePixelsPerUnit=100;importer.maxTextureSize=4096;
        var factory=new SpriteDataProviderFactories();factory.Init();
        var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply();importer.SaveAndReimport();
    }
}
