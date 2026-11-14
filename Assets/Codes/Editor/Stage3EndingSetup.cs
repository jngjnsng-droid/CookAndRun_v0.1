using System.Linq;
using CookAndRun.Opening;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
/// <summary>기존 원본 PNG는 보존하고 분할/피벗/설정 참조만 연결한다.</summary>
public static class Stage3EndingSetup
{
    const string ChefPath="Assets/Sprites/Stage3/Cinematics/걱정하는 픽셀 캐릭터의 무대 엔딩.png";
    const string AlleyPath="Assets/Sprites/Stage3/Cinematics/고요한 밤의 햄버거집 뒷골목-2.png";
    const string NightPath="Assets/Sprites/Stage3/Cinematics/불 꺼진 야간 주방-1.png";
    const string PlanPath="Assets/Sprites/Stage3/Cinematics/도둑의 비밀 계획 스프라이트 시트-6.png";
    const string LaughPath="Assets/Sprites/Stage3/Cinematics/손 비비며 웃는 도둑 4프레임 루프-5.png";
    const string WalkPath="Assets/Sprites/Stage3/Cinematics/도둑의 6프레임 잠입 보행 루프-4.png";
    const string LookPath="Assets/Sprites/Stage3/Cinematics/주방을 살피는 도둑 3포즈 스프라이트-3.png";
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
        // 제공 독백 시트는 1086x1448, 4열x3행. 정수 경계를 공유해 12칸을 빠짐없이 보존한다.
        int[] px={0,272,543,814,1086},py={0,483,965,1448};
        float[] planX={121.5f,121.5f,122,122.5f,121.5f,121.5f,122,122.5f,121.5f,121.5f,122,122.5f};
        float[] planY={17,17,17,17,16,17,17,17,17,17,17,17};
        var plan=new SpriteRect[12];
        for(int i=0;i<12;i++)
        {
            int col=i%4,row=2-i/4;float w=px[col+1]-px[col],h=py[row+1]-py[row];
            plan[i]=Slice("ThiefPlan_"+i.ToString("00"),new Rect(px[col],py[row],w,h),new Vector2(planX[i]/w,planY[i]/h));
        }
        Import(PlanPath,plan);
        Import(LaughPath,Row("ThiefLaugh",4,new[]{269f,268f,268.5f,268.5f},new[]{27f,27f,27f,27f}));
        // 보행은 뻗은 발들의 중심이 아니라 모자 중심-26px로 몸통 이동을 안정화한다.
        // 발바닥 Y는 54px 고정해 프레임의 무릎/어깨 동작을 그대로 보존한다.
        Import(WalkPath,Row("ThiefWalk",6,new[]{162f,162.5f,163f,164f,161f,163f},new[]{54f,54f,54f,54f,54f,54f}));
        Import(LookPath,Row("ThiefLook",3,new[]{368f,343f,317.5f},new[]{27f,27f,27f}));
        Import(AlleyPath,new[]{Slice("ThiefAlley",new Rect(0,0,1672,941),Vector2.one*.5f)});
        Import(NightPath,new[]{Slice("ThiefNightKitchen",new Rect(0,0,2172,724),Vector2.one*.5f)});
        var settings=AssetDatabase.LoadAssetAtPath<Stage3EndingSettings>(SettingsPath);bool created=settings==null;
        if(created)settings=ScriptableObject.CreateInstance<Stage3EndingSettings>();
        settings.characterFrames=AssetDatabase.LoadAllAssetsAtPath(ChefPath).OfType<Sprite>().OrderBy(f=>f.name).ToArray();
        bool firstThiefConnection=settings.alleyBackground==null;
        settings.alleyBackground=AssetDatabase.LoadAllAssetsAtPath(AlleyPath).OfType<Sprite>().Single();
        settings.nightKitchenBackground=AssetDatabase.LoadAllAssetsAtPath(NightPath).OfType<Sprite>().Single();
        settings.thiefPlanFrames=Sprites(PlanPath);settings.thiefLaughFrames=Sprites(LaughPath);
        settings.thiefWalkFrames=Sprites(WalkPath);settings.thiefLookFrames=Sprites(LookPath);
        if(firstThiefConnection)
        {
            // 이번 확장부터 마지막 주인공 대사가 끝나면 0.8초 암전으로 바로 이어진다.
            if(settings.beats!=null && settings.beats.Length>0)settings.beats[settings.beats.Length-1].afterSeconds=0;
            var tray=Resources.Load<AudioClip>("Audio/CookAndRun/24-tray-place");
            var drop=Resources.Load<AudioClip>("Audio/CookAndRun/25-food-deposit");
            settings.noises[0].clip=tray;settings.noises[2].clip=drop;settings.noises[3].clip=tray;settings.noises[4].clip=drop;
            // 적절한 웃음/유리 파손 음원 없음. laughSound와 noises[1].clip은 의도적으로 비워 둔다.
        }
        if(created)AssetDatabase.CreateAsset(settings,SettingsPath);
        EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
    }
    static Sprite[] Sprites(string path)=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(f=>f.name).ToArray();
    static SpriteRect[] Row(string prefix,int columns,float[] x,float[] y)
    {
        float width=2172f/columns;var frames=new SpriteRect[columns];
        for(int i=0;i<columns;i++)frames[i]=Slice(prefix+"_"+i.ToString("00"),new Rect(i*width,0,width,724),new Vector2(x[i]/width,y[i]/724));
        return frames;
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
