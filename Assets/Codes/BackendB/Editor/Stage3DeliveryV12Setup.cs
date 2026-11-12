using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace CookAndRun.Delivery.Editor
{
    /// <summary>기존 주택가 씬의 맵/주문/사용자 연결을 보존하고 v1.2 표시만 갱신한다.</summary>
    public static class Stage3DeliveryV12Setup
    {
        const string Root="Assets/Sprites/Stage3/Delivery/V12/";
        const string ArtPath="Assets/Sprites/Stage3/Delivery/Stage3DeliveryArt.asset";
        [Serializable] class Manifest {public Asset[] assets;}
        [Serializable] class Asset {public string file;public int width,height;public Cell[] cells;}
        [Serializable] class Cell {public int index;public int[] rect;}
        static Manifest manifest;
        static readonly string[] ResidentNames={"장미 할머니","잠옷 아저씨","식물 집사","메리야스 아저씨","연필 할아버지"};
        static readonly string[] SuccessLines={
            "딱 주문대로네! 손주랑 나눠 먹으려 했는데… 손주 건 하나 더 시켜야겠다.",
            "네, 주문한 대로 왔어요. 이제 안심하고 다시… 아, 먹고 자야지.",
            "딱 제가 부탁한 대로예요! 얘들아, 너희 물 줬으니 이제 집사도 밥 먹는다.",
            "그래, 이거야! 주문 딱 맞았어. 소파에서 일어난 보람이 있네!",
            "요청한 대로군요. 합격. 장부에 ‘다음에도 여기’라고 적어 두죠."};
        static readonly string[] FailureLines={
            "이건 내가 시킨 게 아니잖니. 영수증 좀 펴 봐라. 할미가 돋보기 가져올게.",
            "잠깐, 제 요청이랑 달라요. 잠결에 시켰어도 뭘 부탁했는지는 기억해요.",
            "이건 제가 시킨 게 아니잖아요! 차라리 흙을 먹을래요",
            "아니, 내가 부탁한 거랑 다르잖아! 소파에서 여기까지 여섯 걸음이나 왔다고!",
            "요청과 다릅니다. 이번 배달은 불합격. 빨간 펜이 어디 있더라…"};
        static Sprite[] Load(string file)
        {
            string path=Root+file;var a=manifest.assets.Single(x=>x.file==file);var i=(TextureImporter)AssetImporter.GetAtPath(path);
            var cached=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
            if(i!=null && i.isReadable && i.filterMode==FilterMode.Point && !i.mipmapEnabled && i.textureCompression==TextureImporterCompression.Uncompressed &&
                a.cells!=null && cached.Length==a.cells.Length && a.cells.All(c=>{
                    var r=c.rect;var sprite=cached.FirstOrDefault(s=>s.name==c.index.ToString("D2"));
                    return sprite!=null && sprite.rect==new Rect(r[0],a.height-r[1]-r[3],r[2],r[3]);
                }))return cached;
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            i.textureType=TextureImporterType.Sprite;i.spriteImportMode=a.cells!=null && a.cells.Length>0?SpriteImportMode.Multiple:SpriteImportMode.Single;
            i.filterMode=FilterMode.Point;i.mipmapEnabled=false;i.alphaIsTransparency=true;i.textureCompression=TextureImporterCompression.Uncompressed;
            i.maxTextureSize=4096;i.isReadable=true;i.spritePixelsPerUnit=100;i.SaveAndReimport();
            if(a.cells!=null && a.cells.Length>0) {
                var f=new SpriteDataProviderFactories();f.Init();var p=f.GetSpriteEditorDataProviderFromObject(i);p.InitSpriteEditorDataProvider();var old=p.GetSpriteRects();
                var rects=a.cells.Select(c=>{var r=c.rect;string name=c.index.ToString("D2");return new SpriteRect{name=name,rect=new Rect(r[0],a.height-r[1]-r[3],r[2],r[3]),alignment=SpriteAlignment.Custom,pivot=new Vector2(.5f,0),spriteID=old.FirstOrDefault(s=>s.name==name)?.spriteID??GUID.Generate()};}).ToArray();
                p.SetSpriteRects(rects);p.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(s=>new SpriteNameFileIdPair(s.name,s.spriteID)));p.Apply();i.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        }
        static Rect Bounds(Sprite s)
        {
            var r=s.rect;Color32[] data;
            if(s.texture.isReadable)data=s.texture.GetPixels32();
            else {var copy=new Texture2D(2,2);ImageConversion.LoadImage(copy,File.ReadAllBytes(AssetDatabase.GetAssetPath(s.texture)));data=copy.GetPixels32();Object.DestroyImmediate(copy);}
            int x0=(int)r.width,y0=(int)r.height,x1=-1,y1=-1;
            for(int y=0;y<r.height;y++)for(int x=0;x<r.width;x++)if(data[((int)r.y+y)*s.texture.width+(int)r.x+x].a>=128){x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y);}
            return new Rect(x0,y0,x1-x0+1,y1-y0+1);
        }
        static Vector2 Foot(Sprite s)
        {
            var b=Bounds(s);var r=s.rect;var data=s.texture.GetPixels32();int min=(int)r.width,max=0;
            for(int y=(int)b.yMin;y<b.yMin+14;y++)for(int x=0;x<r.width;x++)if(data[((int)r.y+y)*s.texture.width+(int)r.x+x].a>=128){min=Math.Min(min,x);max=Math.Max(max,x);}
            return new Vector2((min+max)*.5f,b.yMin);
        }
        static Vector2 Point(float x,float y)=>new Vector2(x*1280/1672-640,360-y*720/941);
        static Rect Opening(float x0,float y0,float x1,float y1)=>new Rect(Point(x0,y1),Point(x1,y0)-Point(x0,y1));
        // 실제 19번 셀을 함께 렌더해 확인한 종이 봉투 영역. NPC 셀/발/몸은 잘라내거나 확대하지 않는다.
        static Rect Bag(int house,out float angle)
        {
            angle=new float[]{0,0,3,2,4}[house];
            return new[]{new Rect(80,75,72,72),new Rect(88,82,66,62),new Rect(86,91,59,65),new Rect(82,84,77,75),new Rect(70,69,77,66)}[house];
        }
        // Cell-local TOP-LEFT pixel registrations reviewed against the original sheets; never colour-detect hinges.
        static readonly int[][] AxisX={
            new[]{376,372,362,340,332,309,271,260},new[]{381,373,363,343,333,311,277,260},
            new[]{378,373,365,340,335,307,273,265},new[]{377,374,360,340,335,311,273,262},
            new[]{388,379,370,349,347,303,276,268},new[]{105,100,97,92,140,175,181,169}};
        static readonly int[][] AxisBottom={
            new[]{355,355,355,355,355,355,355,355},new[]{352,349,349,349,349,349,349,349},
            new[]{351,350,350,350,351,351,351,351},new[]{356,356,353,354,352,354,355,356},
            new[]{337,337,337,337,337,337,337,337},new[]{336,336,336,335,333,333,332,334}};
        static readonly int[][] AxisTop={
            new[]{100,101,102,102,102,103,103,103},new[]{99,100,101,102,102,101,101,101},
            new[]{96,98,98,99,100,100,100,100},new[]{97,98,99,100,101,102,102,102},
            new[]{90,88,88,88,90,90,90,90},new[]{90,88,89,91,91,90,89,90}};
        static int HouseIndex(Stage3DeliveryArt.House h)=>Array.IndexOf(new[]{"10","12","12-2","14","16"},h.address);
        static void RegisterDoor(Stage3DeliveryArt.House h,bool left)
        {
            int index=left?5:HouseIndex(h);bool gate=h.address=="16";
            var sprites=left?h.leftDoors:h.doors;var hinges=new Vector2[8];var tops=new Vector2[8];var contacts=new Vector2[8];
            var b=Bounds(sprites[0]);
            // One uniform physical scale per leaf, determined ONLY by the closed leaf and its doorway.
            float scale=gate?h.opening.width*.5f/b.width:Mathf.Max(h.opening.width/b.width,h.opening.height/b.height);
            float[] scales=Enumerable.Repeat(scale,8).ToArray();
            for(int f=0;f<8;f++) {
                float height=sprites[f].rect.height;
                hinges[f]=new Vector2(AxisX[index][f],height-AxisBottom[index][f]);
                tops[f]=new Vector2(AxisX[index][f],height-AxisTop[index][f]);
                var bb=Bounds(sprites[f]);
                // The resident grips the inside edge of a gate at ring height; single doors have a rear-side knob.
                contacts[f]=new Vector2(left?bb.xMax:bb.xMin,height-225);
            }
            Vector2 world=new Vector2(left?h.opening.xMin+(hinges[0].x-b.xMin)*scale:h.opening.xMax-(b.xMax-hinges[0].x)*scale,
                h.opening.yMin+(hinges[0].y-b.yMin)*scale);
            if(left){h.leftHinges=hinges;h.leftHingeTops=tops;h.leftContacts=contacts;h.leftPoseScales=scales;h.leftHinge=world;}
            else {
                h.hinges=hinges;h.hingeTops=tops;h.doorContacts=contacts;h.doorPoseScales=scales;h.hinge=world;h.doorScale=scale;h.closedDoor=b;
                if(!gate) {
                    int knobX=new[]{140,143,135,144}[index],knobY=index==0?259:250;
                    h.insideKnobPixels=new Rect(knobX-16,sprites[0].rect.height-knobY-16,32,32);
                    h.insideKnobs=Enumerable.Range(0,8).Select(f=>{
                        var bounds=Bounds(sprites[f]);return new Vector2(bounds.xMin-12*Mathf.InverseLerp(3,7,f),sprites[f].rect.height-(index==0?254:250));
                    }).ToArray();
                    h.doorContacts=h.insideKnobs.ToArray();
                }
            }
        }
        static Vector2 Contact(Stage3DeliveryArt.House h,bool left=false)=>left?h.leftHinge+(h.leftContacts[7]-h.leftHinges[7])*h.leftPoseScales[7]:h.hinge+(h.doorContacts[7]-h.hinges[7])*h.doorScale;
        static Image Image(string name,Transform parent)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(parent,false);var image=go.GetComponent<Image>();image.raycastTarget=false;return image;
        }
        [MenuItem("CookAndRun/Stage3/Align Registered Entrances")]
        public static void AlignEntrances()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("재생 중에는 저장 씬을 수정하지 않습니다.");
            manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Root+"asset_manifest.json"));
            var art=AssetDatabase.LoadAssetAtPath<Stage3DeliveryArt>(ArtPath);if(art==null)throw new InvalidOperationException("기존 Stage3DeliveryArt 연결이 필요합니다.");
            art.bagOpaque=Bounds(art.bag);
            for(int i=0;i<5;i++) {
                var h=art.houses[i];string id=h.address;
                h.residentName=ResidentNames[i];h.successLine=SuccessLines[i];h.failureLine=FailureLines[i];
                h.npc=Load("NPC/npc_"+id+"_delivery_20.png");h.feet=h.npc.Select(Foot).ToArray();
                if(id=="12") {
                    // 12번 셀 바닥 0행의 인접 그림 조각을 발로 읽지 않는다. 실제 슬리퍼 밑면(원본 셀 좌하 픽셀)을 직접 등록한다.
                    var soles=new[]{new Vector2(116.5f,16),new Vector2(161.5f,19),new Vector2(147,19),
                        new Vector2(131.5f,19),new Vector2(116.5f,19),new Vector2(161.5f,22)};
                    for(int f=7;f<=12;f++)h.feet[f]=soles[f-7];
                }
                // 원본 8번 셀의 실제 손바닥 중심. 주민마다 다른 팔 길이를 같은 값으로 취급하지 않는다.
                h.leftReach=new[]{new Vector2(234,115),new Vector2(228,107),new Vector2(224,126),new Vector2(232,125),new Vector2(226,105)}[i];
                h.background=Load("Environment/house_"+id+(i==4?"_fp_gate_both_open_base.png":"_fp_base.png"))[0];
                h.doors=Load("Environment/"+(i==4?"gate_16":"door_"+id)+"_outward_right_8.png");
                if(i==4){h.opening=Opening(466,360,1190,810);h.npcOpening=new Rect(-640,h.opening.yMin,1280,360-h.opening.yMin);}
                RegisterDoor(h,false);
                h.framingScale=i==4?1.30f:1.28f;h.framingOffset=new Vector2(i==4?110:175,0);
                h.npcOpaque=h.npc.Select(Bounds).ToArray();
                if(id=="12"){var b=h.npcOpaque[12];b.yMin=22;h.npcOpaque[12]=b;}
                // 430/720 ~= the reference video's 275/462 visible head-to-shoe height. Transparent margins are excluded.
                h.npcScale=430f/(h.npcOpaque[0].height*h.framingScale);
                if(i==4) {
                    h.leftDoors=Load("Environment/gate_16_outward_left_8.png");RegisterDoor(h,true);
                    h.doubleClose=Load("NPC/npc_16_double_gate_close_16.png");h.doubleFeet=h.doubleClose.Select(Foot).ToArray();
                    h.doubleOpaque=h.doubleClose.Select(Bounds).ToArray();
                    h.doubleScale=h.npcScale*h.npcOpaque[0].height/h.doubleOpaque[0].height;
                    h.doubleRightHand=new Vector2(270,126);h.doubleLeftHand=new Vector2(44,122);
                    h.rightCloseFoot=Contact(h)-(h.doubleRightHand-h.doubleFeet[2])*h.doubleScale;
                    h.rightCloseFoot.y=h.opening.yMin+4;
                    h.foot=h.rightCloseFoot;
                    h.leftCloseFoot=Contact(h,true)-(h.doubleLeftHand-h.doubleFeet[6])*h.doubleScale;
                    h.leftCloseFoot.y=h.foot.y;
                    // 발 등록은 유지하고 양문 닫기 시트도 같은 5%만 확대한다. 반복 갱신해도 누적하지 않는다.
                    h.doubleScale*=1.05f;
                    // 키가 커진 주민도 대문 아래에 발을 둔다. 빈손은 고정 자세에서 닿는 세로 안쪽 가장자리를 잡는다.
                    foreach(bool left in new[]{false,true}) {
                        var points=left?h.leftContacts:h.doorContacts;var pins=left?h.leftHinges:h.hinges;
                        var leaf=left?h.leftDoors:h.doors;var hinge=left?h.leftHinge:h.hinge;float scale=left?h.leftPoseScales[0]:h.doorScale;
                        var hand=left?h.doubleLeftHand:h.doubleRightHand;var foot=h.doubleFeet[left?6:2];
                        float contactY=(h.foot.y+(hand.y-foot.y)*h.doubleScale-hinge.y)/scale+pins[7].y;
                        var bounds=Bounds(leaf[7]);float fraction=(contactY-bounds.yMin)/bounds.height;
                        for(int f=0;f<8;f++){var bb=Bounds(leaf[f]);points[f].y=bb.yMin+bb.height*fraction;}
                    }
                    h.framingOffset.y=50;
                    h.framingOffset.x=110;
                    h.bell=Point(1276,568);
                } else {
                    // Stand at the rear-side handle for every idle/receive/close pose; never slide the entire actor.
                    h.foot=Contact(h)-(h.leftReach-h.feet[8])*h.npcScale;
                }
                // 430 기준으로 계산한 기존 발 위치는 그대로 둔 채 전신과 수령 접점만 비례 확대한다.
                h.npcScale*=1.05f;
                h.closeFoot=h.foot;
                h.npcOpening=Rect.MinMaxRect(h.opening.xMin-24,h.opening.yMin-20,h.opening.xMax+24,h.opening.yMax+24);
                if(id=="12"){var clip=h.npcOpening;clip.yMin=h.foot.y-4;h.npcOpening=clip;}
                h.receivedBag=Bag(i,out h.receivedBagAngle);
                // 문턱 앞 보도에 놓인 봉투의 밑면도 확대된 뷰포트 안에 남긴다.
                h.groundBag=new Vector2(h.opening.xMax+60,(-348-h.framingOffset.y)/h.framingScale+65);
            }
            EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
            Debug.Log("STAGE3_ENTRANCES_ALIGNED");
        }
        [MenuItem("CookAndRun/Stage3/Refresh Stable Door Presentation")]
        public static void RefreshPresentation()
        {
            AlignEntrances();
            foreach(string name in new[]{"Stage3_Delivery","Stage3_Delivery_Practice"}) {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
                var p=Object.FindFirstObjectByType<Stage1DeliveryController>().firstPerson;
                p.SelectStage3House(0);p.Open(false);p.Close();
                PrefabUtility.RecordPrefabInstancePropertyModifications(p);
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("STAGE3_STABLE_PRESENTATION_SAVED");
        }
        [MenuItem("CookAndRun/Stage3/Upgrade Delivery To v1.2")]
        public static void Build()
        {
            AlignEntrances();var art=AssetDatabase.LoadAssetAtPath<Stage3DeliveryArt>(ArtPath);
            foreach(string sceneName in new[]{"Stage3_Delivery","Stage3_Delivery_Practice"}) {
                if(sceneName.EndsWith("Practice") && !File.Exists("Assets/Scenes/"+sceneName+".unity")) {
                    var original=EditorSceneManager.OpenScene("Assets/Scenes/Stage3_Delivery.unity");EditorSceneManager.SaveScene(original,"Assets/Scenes/"+sceneName+".unity",true);
                }
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+sceneName+".unity");
                art=AssetDatabase.LoadAssetAtPath<Stage3DeliveryArt>(ArtPath);
                var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var p=c.firstPerson;p.stage3Art=art;
                c.view.firstPerson=p;
                var minimap=Object.FindFirstObjectByType<DeliveryMinimap>();if(minimap!=null)c.view.minimapHud=minimap.panel;
                PrefabUtility.RecordPrefabInstancePropertyModifications(c.view);EditorUtility.SetDirty(c.view);
                if(p.doorProjection!=null){Object.DestroyImmediate(p.doorProjection);p.doorProjection=null;}
                if(p.stage3LeftDoor==null)p.stage3LeftDoor=Image("LeftGateLeaf",p.composition);
                p.stage3LeftDoor.material=p.door.material;p.stage3LeftDoor.transform.SetSiblingIndex(p.door.transform.GetSiblingIndex());
                if(p.stage3GateLeft!=null)Object.DestroyImmediate(p.stage3GateLeft.transform.parent.gameObject);
                if(p.stage3GateRight!=null)Object.DestroyImmediate(p.stage3GateRight.transform.parent.gameObject);
                p.stage3GateLeft=p.stage3GateRight=null;
                // 담장·기둥만 원본에서 덮는다. 고정 대문은 새 배경에 없으므로 생성하지 않는다.
                foreach(bool left in new[]{true,false}) {
                    var image=Image(left?"LeftGatePillar":"RightGatePillar",p.composition);image.sprite=art.houses[4].background;image.rectTransform.sizeDelta=new Vector2(1280,720);
                    image.transform.SetSiblingIndex(p.door.transform.GetSiblingIndex());
                    image.gameObject.AddComponent<DeliveryGateOcclusion>().topOutline=left?new[]{Point(0,449),Point(333,449),Point(333,371),Point(389,348),Point(466,371)}:
                        new[]{Point(1190,371),Point(1250,348),Point(1340,373),Point(1340,450),Point(1672,450)};
                    if(left)p.stage3GateLeft=image;else p.stage3GateRight=image;
                }
                // 기존 runtime는 parent를 토글하므로 가림 전용 부모를 분리한다.
                foreach(var image in new[]{p.stage3GateLeft,p.stage3GateRight}) {
                    var parent=new GameObject(image.name+"Layer",typeof(RectTransform)).GetComponent<RectTransform>();parent.SetParent(p.composition,false);parent.sizeDelta=new Vector2(1280,720);parent.SetSiblingIndex(image.transform.GetSiblingIndex());image.transform.SetParent(parent,false);
                }
                var run=Object.FindFirstObjectByType<Stage1Run>();run.practiceMode=sceneName.EndsWith("Practice");
                p.SelectStage3House(0);p.Open(false);p.Close();
                PrefabUtility.RecordPrefabInstancePropertyModifications(p);PrefabUtility.RecordPrefabInstancePropertyModifications(run);
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            var settings=EditorBuildSettings.scenes.ToList();if(!settings.Any(s=>s.path=="Assets/Scenes/Stage3_Delivery_Practice.unity"))settings.Add(new EditorBuildSettingsScene("Assets/Scenes/Stage3_Delivery_Practice.unity",true));EditorBuildSettings.scenes=settings.ToArray();
            AssetDatabase.SaveAssets();Debug.Log("STAGE3_V12_CONNECTED");
        }
        [MenuItem("CookAndRun/Stage3/Start Delivery Practice")]
        public static void Practice()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("먼저 현재 Play를 종료하세요.");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene("Assets/Scenes/Stage3_Delivery_Practice.unity");EditorApplication.isPlaying=true;
        }
    }
}
