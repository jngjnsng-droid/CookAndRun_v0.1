using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace CookAndRun.Delivery.Editor
{
    /// <summary>v4 보완 시트만 정확한 manifest Rect로 가져와 기존 튜토리얼/공통 표시 구조에 연결한다. 원본과 v3 메타/다른 맵은 변경하지 않는다.</summary>
    public static class DeliveryMotionV4Setup
    {
        const string Source="C:/Users/김재우/Documents/Codex/2026-11-03/new-chat/outputs/Delivery_Animation_Assets_v4_review";
        const string Folder="Assets/Sprites/Tutorial/Delivery/AnimationPackV4/";
        [Serializable] class Manifest {public Entry[] assets;}
        [Serializable] class Entry {public string path,sha256;public Frame[] frames;}
        [Serializable] class Frame {public int index;public string name;public int[] unity_rect_bottom_left,opaque_bbox_local_top_left;}
        static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
        static Rect RectOf(int[] r)=>new Rect(r[0],r[1],r[2],r[3]);
        static Rect Opaque(Frame f){var r=f.unity_rect_bottom_left;var b=f.opaque_bbox_local_top_left;return new Rect(b[0],r[3]-b[3],b[2]-b[0],b[3]-b[1]);}
        static Vector2 Head(Texture2D t,Rect r,bool right=false)
        {
            int left=(int)r.width,max=0,top=0;
            for(int y=(int)r.height-200;y<r.height;y++)for(int x=0;x<r.width;x++)if(t.GetPixel((int)r.x+x,(int)r.y+y).a>=.75f){left=Math.Min(left,x);max=Math.Max(max,x);top=Math.Max(top,y);}
            return new Vector2(right?max+5:(left+max)*.5f,top+5);
        }
        static Sprite[] Import(Entry e)
        {
            string path=Folder+e.path;AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=4096;importer.wrapMode=TextureWrapMode.Clamp;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();
            var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();var previous=provider.GetSpriteRects();
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);texture.LoadImage(File.ReadAllBytes(path));
            var rects=e.frames.Select(f=>{
                var r=RectOf(f.unity_rect_bottom_left);var opaque=Opaque(f);Vector2 pivot=new Vector2(.5f,.08f);
                if(e.path.StartsWith("NPC/"))pivot=new Vector2(Head(texture,r).x/r.width,opaque.yMin/r.height);
                if(e.path.StartsWith("Props/"))pivot=new Vector2(opaque.center.x/r.width,opaque.yMin/r.height);
                string name=f.index.ToString("D2")+"_"+f.name;
                return new SpriteRect{name=name,rect=r,pivot=pivot,alignment=SpriteAlignment.Custom,spriteID=previous.FirstOrDefault(p=>p.name==name)?.spriteID??GUID.Generate()};
            }).ToArray();
            provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));provider.Apply();importer.SaveAndReimport();Object.DestroyImmediate(texture);
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
        }
        static Sprite Crop(string name,Texture2D texture,Rect rect,Vector2 pivot)
        {
            string path=Folder+name+".asset";var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(sprite!=null)return sprite;
            sprite=Sprite.Create(texture,rect,pivot,100,0,SpriteMeshType.FullRect);sprite.name=name;AssetDatabase.CreateAsset(sprite,path);return sprite;
        }
        static Vector2[] Heads(string file,Entry e)
        {
            var t=new Texture2D(2,2,TextureFormat.RGBA32,false);t.LoadImage(File.ReadAllBytes(Folder+file));var a=e.frames.Select(f=>Head(t,RectOf(f.unity_rect_bottom_left),true)).ToArray();Object.DestroyImmediate(t);return a;
        }
        static RectTransform Node(string name,Transform parent)
        {
            var node=parent.Find(name) as RectTransform;if(node!=null)return node;var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return (RectTransform)go.transform;
        }
        static void Place(RectTransform r,Vector2 pos,Vector2 size){r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=pos;r.sizeDelta=size;r.localScale=Vector3.one;r.localRotation=Quaternion.identity;}
        static float VisibleFoot(SpriteRenderer renderer)
        {
            var s=renderer.sprite;var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(s.texture)));
            // 기존 텍스처의 임포트 크기를 바꾸지 않고 원본/임포트 좌표 비율을 적용한다.
            float sx=texture.width/(float)s.texture.width,sy=texture.height/(float)s.texture.height;int bottom=(int)(s.rect.yMin*sy),top=(int)(s.rect.yMax*sy),found=bottom;
            bool hit=false;for(int y=bottom;y<top && !hit;y++)for(int x=(int)(s.rect.xMin*sx);x<s.rect.xMax*sx;x++)if(texture.GetPixel(x,y).a>.75f){found=y;hit=true;break;}
            Object.DestroyImmediate(texture);return renderer.transform.TransformPoint(new Vector3(0,(found/sy-s.rect.yMin-s.pivot.y)/s.pixelsPerUnit,0)).y;
        }
        [MenuItem("CookAndRun/Delivery/Connect Supplemental v4")]
        public static void Build()
        {
            if(!Directory.Exists(Source))throw new DirectoryNotFoundException(Source);
            Directory.CreateDirectory(Folder);var m=JsonUtility.FromJson<Manifest>(File.ReadAllText(Source+"/asset_manifest.json"));
            foreach(string name in new[]{"asset_manifest.json","README_KO.md"}){if(!File.Exists(Folder+name))File.Copy(Source+"/"+name,Folder+name);if(Hash(Folder+name)!=Hash(Source+"/"+name))throw new InvalidOperationException("보완 팩 덮어쓰기 방지: "+name);}
            foreach(var e in m.assets){string path=Folder+e.path;Directory.CreateDirectory(Path.GetDirectoryName(path));if(!File.Exists(path))File.Copy(Source+"/"+e.path,path);if(Hash(path)!=e.sha256)throw new InvalidOperationException("원본과 다름: "+path);}
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            // 각 텍스처 import가 끝난 후 SO를 수정해 재임포트 도중 미저장 참조가 소실되지 않게 한다.
            var sprites=m.assets.ToDictionary(e=>e.path,e=>Import(e));
            string profilePath=Folder+"TutorialMotion.asset";var profile=AssetDatabase.LoadAssetAtPath<DeliveryFirstPersonMotionPack>(profilePath);
            if(profile==null){profile=ScriptableObject.CreateInstance<DeliveryFirstPersonMotionPack>();AssetDatabase.CreateAsset(profile,profilePath);}
            profile.doorPixelScale=1.75f;profile.doorHinge=new Vector2(-276.5f,-18);profile.placeScale=1.45f;
            profile.groundPoint=new Vector2(370,880);profile.heldBagPosition=new Vector3(50,-160,560);profile.worldBagOffset=new Vector2(.75f,.08f);
            profile.manifest=AssetDatabase.LoadAssetAtPath<TextAsset>(Folder+"asset_manifest.json");profile.manifestSha256=Hash(Folder+"asset_manifest.json");
            profile.knock=sprites["Player/player_knock_fp_8.png"];profile.handoff=sprites["Player/player_handoff_fp_8.png"];profile.place=sprites["Player/player_place_down_fp_8.png"];
            profile.idle=sprites["NPC/npc_wait_idle_8.png"];profile.calmClose=sprites["NPC/npc_close_door_calm_8.png"];profile.angryClose=sprites["NPC/npc_close_door_angry_8.png"];profile.bagViews=sprites["Props/delivery_bag_downview_4.png"];
            foreach(var e in m.assets){var opaque=e.frames.Select(Opaque).ToArray();switch(e.path){
                case "Player/player_knock_fp_8.png":profile.knockOpaque=opaque;break;
                case "Player/player_handoff_fp_8.png":profile.handoffOpaque=opaque;break;
                case "Player/player_place_down_fp_8.png":profile.placeOpaque=opaque;break;
                case "NPC/npc_wait_idle_8.png":profile.idleOpaque=opaque;profile.idleHeads=Heads(e.path,e);break;
                case "NPC/npc_close_door_calm_8.png":profile.calmOpaque=opaque;profile.calmHeads=Heads(e.path,e);break;
                case "NPC/npc_close_door_angry_8.png":profile.angryOpaque=opaque;profile.angryHeads=Heads(e.path,e);break;
                default:profile.bagOpaque=opaque;break;
            }}
            profile.knockContactPixels=new[]{new Vector2(180,230),new Vector2(180,320),new Vector2(160,380),new Vector2(135,343),new Vector2(145,354),new Vector2(150,344),new Vector2(145,330),new Vector2(180,230)};
            float[] h={260,306,348,347,352,330,289,248},p={330,320,285,226,239,230,261,246};profile.handGripPixels=h.Select(y=>new Vector2(192,y)).ToArray();profile.placeGripPixels=p.Select(y=>new Vector2(192,y)).ToArray();
            profile.doorHandlePixels=new[]{new Vector2(318,244),new Vector2(308,244),new Vector2(295,242),new Vector2(254,239),new Vector2(227,238),new Vector2(191,238),new Vector2(148,238),new Vector2(109,238)};
            profile.calmGrip=new Sprite[4];profile.angryGrip=new Sprite[4];
            // 같은 원본의 주먹만 별도 레이어로 참조한다. 문 뒤의 팔은 그대로 가려지고, 잡기 손만 문 손잡이에 붙어 이동한다.
            Vector2[] calm={new Vector2(65,224),new Vector2(100,218),new Vector2(118,214),new Vector2(118,214)};
            Vector2[] angry={new Vector2(64,224),new Vector2(68,218),new Vector2(69,214),new Vector2(67,214)};
            for(int i=0;i<4;i++)foreach(bool bad in new[]{false,true}){
                var s=(bad?profile.angryClose:profile.calmClose)[i+4];Vector2 gripCenter=(bad?angry:calm)[i];
                var crop=Crop((bad?"Angry":"Calm")+"HandleGrip"+i,s.texture,new Rect(s.rect.x+gripCenter.x-22,s.rect.y+gripCenter.y-24,44,48),Vector2.one*.5f);
                (bad?profile.angryGrip:profile.calmGrip)[i]=crop;
            }
            string materialPath=Folder+"PixelEdges.mat";profile.pixelMaterial=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(profile.pixelMaterial==null){profile.pixelMaterial=new Material(Shader.Find("CookAndRun/Delivery Pixel UI"));AssetDatabase.CreateAsset(profile.pixelMaterial,materialPath);}
            profile.pixelMaterial.SetFloat("_AlphaThreshold",.18f);EditorUtility.SetDirty(profile.pixelMaterial);EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");profile=AssetDatabase.LoadAssetAtPath<DeliveryFirstPersonMotionPack>(profilePath);var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var v=c.firstPerson;
            v.motionPack=profile;v.roomRoot=Node("RoomViewRig",v.composition);Place(v.roomRoot,Vector2.zero,Vector2.zero);v.roomRoot.SetAsFirstSibling();
            foreach(string name in new[]{"PorchWall","DoorwayNpcClip","PackDoorOpeningClip"}){
                var node=v.composition.Find(name)??v.roomRoot.Find(name);if(node==null)throw new InvalidOperationException("기존 표시 연결 누락: "+name);node.SetParent(v.roomRoot,false);
            }
            var porch=v.roomRoot.Find("PorchWall").GetComponent<Image>();porch.sprite=v.animationPack.porch;Place(porch.rectTransform,profile.porchPosition,porch.sprite.rect.size*profile.porchPixelScale);
            var wall=Node("ExistingWallSides",v.roomRoot);var wallImage=wall.GetComponent<Image>()??wall.gameObject.AddComponent<Image>();wallImage.sprite=Crop("ExistingWallTile",porch.sprite.texture,new Rect(1250,100,100,700),Vector2.one*.5f);wallImage.type=Image.Type.Tiled;wallImage.pixelsPerUnitMultiplier=1/profile.porchPixelScale;wallImage.raycastTarget=false;
            Place(wall,new Vector2(0,35),new Vector2(1280,660));wall.SetAsFirstSibling();
            var opening=v.animationPack.openingPixels;Vector2 center=profile.porchPosition+(opening.center-v.animationPack.porch.rect.size*.5f)*profile.porchPixelScale;
            var npcClip=(RectTransform)v.npc.transform.parent;Place(npcClip,center,opening.size*profile.porchPixelScale);
            var doorClip=(RectTransform)v.door.transform.parent;Place(doorClip,center,opening.size*profile.porchPixelScale);
            v.doorHinge=profile.doorHinge-center;v.doorPixelScale=profile.doorPixelScale;v.npcPixelScale=profile.npcPixelScale;v.npcStanding=profile.npcFoot-center;
            var floor=Node("OriginalMapPaving",v.composition);if(floor.GetComponent<CanvasRenderer>()==null)floor.gameObject.AddComponent<CanvasRenderer>();v.porchFloor=floor.GetComponent<DeliveryPorchFloor>()??floor.gameObject.AddComponent<DeliveryPorchFloor>();Place(floor,Vector2.zero,new Vector2(1280,720));floor.SetAsFirstSibling();v.porchFloor.profile=profile;
            v.porchFloor.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Tutorial/tutorial_map.png");var map=v.porchFloor.texture;v.porchFloor.sourcePixels=new Rect(0,158f/724*map.height,196f/2171*map.width,20f/724*map.height);v.porchFloor.raycastTarget=false;
            v.groundAnchor=Node("FixedGroundContact",v.composition);Place(v.groundAnchor,Vector2.zero,Vector2.zero);v.groundAnchor.SetSiblingIndex(v.roomRoot.GetSiblingIndex()+1);
            var shadow=Node("ContactShadow",v.groundAnchor);if(shadow.GetComponent<CanvasRenderer>()==null)shadow.gameObject.AddComponent<CanvasRenderer>();v.groundShadow=shadow.GetComponent<DeliveryContactShadow>()??shadow.gameObject.AddComponent<DeliveryContactShadow>();Place(shadow,Vector2.zero,new Vector2(156,24));v.groundShadow.color=new Color(.18f,.085f,.035f,.7f);v.groundShadow.raycastTarget=false;
            var grip=Node("NpcHandOnDoorHandle",v.composition);v.handleGrip=grip.GetComponent<Image>()??grip.gameObject.AddComponent<Image>();Place(grip,Vector2.zero,Vector2.zero);v.handleGrip.raycastTarget=false;v.handleGrip.preserveAspect=true;v.handleGrip.material=profile.pixelMaterial;grip.SetSiblingIndex(v.groundAnchor.GetSiblingIndex()+1);
            foreach(var image in new[]{v.hands,v.npc,v.envelope})image.material=profile.pixelMaterial;
            v.handFrames=profile.handoff;v.rightHand.gameObject.SetActive(false);
            var drop=c.transform.Find("CompletedGroundBag");if(drop==null){drop=new GameObject("CompletedGroundBag",typeof(SpriteRenderer)).transform;drop.SetParent(c.transform,false);}
            v.worldGroundBag=drop.GetComponent<SpriteRenderer>();v.worldGroundBag.sprite=profile.bagViews[0];v.worldGroundBag.sortingLayerID=c.npcRenderer.sortingLayerID;v.worldGroundBag.sortingOrder=c.npcRenderer.sortingOrder+1;
            float foot=VisibleFoot(c.player.GetComponent<SpriteRenderer>());drop.position=new Vector3(c.doorstep.position.x+profile.worldBagOffset.x,foot+profile.worldBagOffset.y,c.doorstep.position.z);drop.localScale=Vector3.one*.08f;v.worldGroundBag.enabled=false;
            PrefabUtility.SaveAsPrefabAsset(drop.gameObject,"Assets/Prefabs/Tutorial/Delivery/TutorialGroundDelivery.prefab");
            v.Open(false);v.Close();v.returnButton.gameObject.SetActive(false);if(c.entrance!=null)c.entrance.gameObject.SetActive(false);
            EditorUtility.SetDirty(v);EditorUtility.SetDirty(c);PrefabUtility.SaveAsPrefabAsset(v.gameObject,"Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("V4_SAVED: wider original porch + shared look/ground + paired FP arms + idle + result-specific manual door close");
        }
    }
}
