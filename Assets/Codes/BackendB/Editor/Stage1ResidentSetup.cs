using System;
using System.Linq;
using CookAndRun.Audio;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace CookAndRun.Delivery.Editor
{
    /// <summary>1번 현관 주민 원화/대사 연결 전용 편집 도구. 주문이나 씬의 이동·정산 데이터는 변경하지 않는다.</summary>
    public static class Stage1ResidentSetup
    {
        const string Root="Assets/Sprites/stage1/DeliveryInteractionV1/";
        public static void ConnectDeliveryRevision()
        {
            Build();Stage1PresentationSetup.ConnectDeliveryMusic();
        }
        [MenuItem("CookAndRun/Delivery/Connect Five Stage1 Residents")]
        public static void Build()
        {
            ImportResident("athlete");ImportResident("student");
            var art=AssetDatabase.LoadAssetAtPath<Stage1DeliveryArt>(Root+"Stage1DeliveryArt.asset");
            var athlete=ReadResident("athlete");
            var student=ReadResident("student");
            art.customers=new[]{art.customers[0],art.customers[1],art.customers[2],athlete,student};
            SetLines(art.customers[0],"101호 할머니",NpcVoice.Female,
                "아가, 배달 왔구나. 고맙다!","오늘은 주문 안 했단다. 다른 집인지 확인해 보렴.",
                "아까 잘 받았단다. 조심해서 다니렴!","고맙구나. 따뜻할 때 맛있게 먹을게.","아이고, 부탁한 주문과 다르구나. 다음엔 꼭 확인해 주렴.");
            SetLines(art.customers[1],"102호 회사원",NpcVoice.Male,
                "점심시간에 딱 맞춰 오셨네요!","지금 회의 중이에요. 오늘은 주문한 음식이 없습니다.",
                "조금 전에 잘 받았습니다. 수고하세요!","덕분에 든든하게 먹고 오후 업무도 힘내겠습니다!","점심시간이 짧아서요. 요청한 내용을 확인해 주세요.");
            SetLines(art.customers[2],"103호 디자이너",NpcVoice.Female,
                "마감 중이라 기다리고 있었어요. 감사합니다!","오늘은 작업에 집중하느라 주문을 안 했어요.",
                "잘 받았어요. 마감 전에 먹으려고요!","딱 원하던 주문이에요. 먹고 나서 마감도 힘낼게요!","메모해 둔 요청과 달라요. 한 번 더 확인해 주실래요?");
            SetLines(art.customers[3],"104호 운동하는 청년",NpcVoice.Male,
                "막 운동 끝났어요. 배고프던 참인데 잘 오셨어요!","운동 나가려던 참이에요. 오늘 주문은 안 했어요.",
                "아까 잘 받았어요. 운동 후 한 끼로 딱이네요!","운동 후에 먹으니 더 맛있겠어요. 고맙습니다!","운동 끝나고 기다렸는데, 요청한 내용과 달라요.");
            SetLines(art.customers[4],"105호 대학생",NpcVoice.Female,
                "시험공부하다가 배고팠는데, 마침 오셨네요!","시험공부 중이라요. 오늘은 주문하지 않았어요.",
                "아까 받은 음식 먹고 다시 공부하려고요. 고마워요!","요청대로 왔네요! 먹고 공부에 집중할 수 있겠어요.","공부하다 적어 둔 요청인데, 제대로 확인해 주세요.");
            art.bag=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Tutorial/Delivery/AnimationPackV3/NpcEnvelope.asset");
            if(art.bag==null || art.bag.texture==null)throw new InvalidOperationException("1번 배달 봉투 Sprite 연결 실패");
            art.bagOpaque=Opaque(art.bag);
            EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
        }
        static void SetLines(Stage1DeliveryArt.Customer resident,string name,NpcVoice voice,
            string greeting,string noOrder,string completed,string success,string failure)
        {
            resident.displayName=name;resident.voice=voice;
            resident.greetingLine=greeting;resident.noOrderLine=noOrder;resident.completedLine=completed;
            resident.successLine=success;resident.failureLine=failure;
        }
        static void ImportResident(string id)
        {
            string path=Root+"NPC/"+id+"_delivery_16.png";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureShape=TextureImporterShape.Texture2D;importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Point;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.isReadable=true;
            importer.maxTextureSize=4096;importer.spritePixelsPerUnit=100;importer.SaveAndReimport();
            importer.GetSourceTextureWidthAndHeight(out int width,out int height);
            var factory=new SpriteDataProviderFactories();factory.Init();
            var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
            var old=provider.GetSpriteRects();var frames=new SpriteRect[16];
            for(int i=0;i<frames.Length;i++) {
                int x=i%4,y=i/4;string name=id+"_"+i.ToString("D2");
                var rect=new Rect(x*width/4,(3-y)*height/4,(x+1)*width/4-x*width/4,(4-y)*height/4-(3-y)*height/4);
                frames[i]=new SpriteRect{name=name,rect=rect,alignment=SpriteAlignment.BottomCenter,
                    pivot=new Vector2(.5f,0),spriteID=old.FirstOrDefault(s=>s.name==name)?.spriteID??GUID.Generate()};
            }
            provider.SetSpriteRects(frames);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(frames.Select(s=>new SpriteNameFileIdPair(s.name,s.spriteID)));
            provider.Apply();importer.SaveAndReimport();
        }
        static Stage1DeliveryArt.Customer ReadResident(string id)
        {
            string path=Root+"NPC/"+id+"_delivery_16.png";
            var poses=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
            if(poses.Length!=16)throw new InvalidOperationException("주민 포즈 16개 연결 실패: "+id);
            var resident=new Stage1DeliveryArt.Customer{id=id,poses=poses,opaque=poses.Select(Opaque).ToArray()};
            // 새 시트의 인물 중심은 셀 중심과 다르다. 실제 수령 포즈에 그려진 봉투 외곽을 셀 좌하 픽셀로 연결한다.
            resident.receivedBag=id=="student"?new Rect(70,72,68,65):new Rect(97,85,74,66);
            return resident;
        }
        static Rect Opaque(Sprite sprite)
        {
            var rect=sprite.rect;var pixels=sprite.texture.GetPixels32();int left=(int)rect.width,bottom=(int)rect.height,right=-1,top=-1;
            for(int y=0;y<rect.height;y++)for(int x=0;x<rect.width;x++) {
                if(pixels[((int)rect.y+y)*sprite.texture.width+(int)rect.x+x].a<192)continue;
                left=Math.Min(left,x);right=Math.Max(right,x);bottom=Math.Min(bottom,y);top=Math.Max(top,y);
            }
            if(right<left)throw new InvalidOperationException("빈 주민 프레임: "+sprite.name);
            return new Rect(left,bottom,right-left+1,top-bottom+1);
        }
    }
}
