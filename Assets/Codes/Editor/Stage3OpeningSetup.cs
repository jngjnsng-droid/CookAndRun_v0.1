using System.Linq;
using CookAndRun.Opening;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
/// <summary>프론트 에셋 연결: 제공된 stage3 두 PNG만 분할한다. 기존 씬/프리팹은 재저장하지 않는다.</summary>
public static class Stage3OpeningSetup
{
    const string ChefPath="Assets/Sprites/Stage3/Cinematics/Stage_Opening/생각에서 결의까지, 요리사 12프레임.png";
    const string MeetingPath="Assets/Sprites/Stage3/Cinematics/Stage_Opening/어두운 회의실, 버거 모자의 네 컷.png";
    const string SettingsPath="Assets/Resources/Stage3OpeningSettings.asset";
    [InitializeOnLoadMethod]
    static void InstallOnce()
    {
        EditorApplication.delayCall+=()=>{
            if(!EditorApplication.isPlayingOrWillChangePlaymode && !System.IO.File.Exists(SettingsPath) && System.IO.File.Exists(ChefPath))Configure();
        };
    }
    [MenuItem("CookAndRun/Stage 3/Connect Opening Assets")]
    public static void Configure()
    {
        // 제공된 주인공 4열×3행, 회의실 2열×2행을 좌상단부터 읽는다.
        // 셀마다 그림이 약 30px씩 치우쳐 있으므로 공통 셀 중심을 피벗으로 쓰지 않는다.
        // 알파 180 초과인 두 발의 좌우 끝 중앙과 바닥선(셀 아래에서 잰 px)을 사용한다.
        // 손/모자의 동작에 중심이 끌려가지 않게 접지점을 프레임별로 고정한다.
        float[] footCenterX={220,190,160,130,220,190,160.5f,131,220,190,160.5f,130};
        float[] footBottomY={41,41,41,41,41,41,40,41,41,41,41,41};
        var rects=new SpriteRect[12];
        for(int i=0;i<12;i++)rects[i]=Slice("Stage3Chef_"+i.ToString("00"),new Rect(i%4*362,(2-i/4)*362,362,362),new Vector2(footCenterX[i]/362,footBottomY[i]/362));
        Import(ChefPath,rects);
        var meeting=AssetDatabase.LoadAssetAtPath<Texture2D>(MeetingPath);
        var scenes=new SpriteRect[4];
        for(int i=0;i<4;i++)scenes[i]=Slice("Meeting_"+i,new Rect(i%2*(meeting.width/2),(1-i/2)*(meeting.height/2),meeting.width/2,meeting.height/2),Vector2.one*.5f);
        Import(MeetingPath,scenes);
        var settings=AssetDatabase.LoadAssetAtPath<Stage3OpeningSettings>(SettingsPath);
        bool created=settings==null;if(created)settings=ScriptableObject.CreateInstance<Stage3OpeningSettings>();
        settings.characterFrames=AssetDatabase.LoadAllAssetsAtPath(ChefPath).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        settings.meetingFrames=AssetDatabase.LoadAllAssetsAtPath(MeetingPath).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        settings.tutorialBubble=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Tutorial/Opening/SpeechBubble.png");
        settings.dialogueFont=Resources.Load<Font>("Fonts/Cafe24Ssurround-v2.0");
        if(created)AssetDatabase.CreateAsset(settings,SettingsPath);
        EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
    }
    static SpriteRect Slice(string name,Rect rect,Vector2 pivot) => new SpriteRect {
        name=name,rect=rect,pivot=pivot,alignment=SpriteAlignment.Custom,
        spriteID=new GUID(Hash128.Compute("CookAndRun.Stage3Opening."+name).ToString())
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
