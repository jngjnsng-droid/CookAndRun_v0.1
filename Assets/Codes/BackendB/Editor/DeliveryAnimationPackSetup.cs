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
    /// <summary>다운로드한 실제 v3만 튜토리얼에 연결한다. manifest의 정수 Rect를 유지하고 기존 GUID/공통 맵/판정은 보존한다.</summary>
    public static class DeliveryAnimationPackSetup
    {
        const string Source="C:/Users/김재우/Documents/Codex/2026-11-03/new-chat/outputs/Delivery_Animation_Assets_v3";
        const string Folder="Assets/Sprites/Tutorial/Delivery/AnimationPackV3/";
        [Serializable] public class Manifest {public string version;public Entry[] assets;}
        [Serializable] public class Entry {public string path,sha256;public int[] size;public Frame[] frames;}
        [Serializable] public class Frame {public int index;public string name;public int[] unity_rect_bottom_left,opaque_bbox_local_top_left;}
        static Rect RectOf(int[] r)=>new Rect(r[0],r[1],r[2],r[3]);
        static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
        static Texture2D Pixels(string path){var t=new Texture2D(2,2,TextureFormat.RGBA32,false);t.LoadImage(File.ReadAllBytes(path));return t;}
        static Vector2 Head(Texture2D t,Rect r)
        {
            int left=(int)r.width,right=0,top=0;
            for(int y=(int)r.height-130;y<r.height;y++)for(int x=0;x<r.width;x++)if(t.GetPixel((int)r.x+x,(int)r.y+y).a>=192/255f){left=Math.Min(left,x);right=Math.Max(right,x);top=Math.Max(top,y);}
            return new Vector2((left+right)*.5f,top+1);
        }
        static Sprite[] Import(Entry e,int kind)
        {
            string path=Folder+e.path;AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=e.frames!=null?SpriteImportMode.Multiple:SpriteImportMode.Single;
            importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.maxTextureSize=4096;importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();
            if(e.frames==null)return new[]{AssetDatabase.LoadAssetAtPath<Sprite>(path)};
            var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
            var previous=provider.GetSpriteRects();var texture=Pixels(path);
            var slices=e.frames.Select(f=>{
                var r=RectOf(f.unity_rect_bottom_left);var pivot=kind==0?new Vector2(f.opaque_bbox_local_top_left[0]/r.width,.5f):kind==1?new Vector2(.8f,.1f):new Vector2(.5f,.08f);
                if(kind==3)pivot=new Vector2(Head(texture,r).x/r.width,(r.height-f.opaque_bbox_local_top_left[3])/r.height);
                string name=f.index.ToString("D2")+"_"+f.name;
                return new SpriteRect{name=name,rect=r,pivot=pivot,alignment=SpriteAlignment.Custom,spriteID=previous.FirstOrDefault(s=>s.name==name)?.spriteID??GUID.Generate()};
            }).ToArray();
            provider.SetSpriteRects(slices);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(slices.Select(s=>new SpriteNameFileIdPair(s.name,s.spriteID)));provider.Apply();importer.SaveAndReimport();Object.DestroyImmediate(texture);
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
        }
        static RectTransform Node(string name,Transform parent)
        {
            var r=parent.Find(name) as RectTransform;if(r!=null)return r;
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return (RectTransform)go.transform;
        }
        static void Place(RectTransform r,Vector2 pos,Vector2 size){r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=pos;r.sizeDelta=size;r.localScale=Vector3.one;r.localRotation=Quaternion.identity;}
        /// <summary>검증 담당 전용: 저장 씬을 Play하고 한 번만 문 앞에 플레이어를 놓는다. 씬/게임 데이터는 저장하거나 배달하지 않는다. 실제 F/클릭은 Game View에서 입력한다.</summary>
        [MenuItem("CookAndRun/Delivery/Review Saved v3 In Game View")]
        public static void ReviewInGameView()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
            SessionState.SetBool("CNR.AnimationV3.Review",true);ResumeReview();
            EditorApplication.isPlaying=true;
        }
        [InitializeOnLoadMethod] static void ResumeReview()
        {
            if(!SessionState.GetBool("CNR.AnimationV3.Review",false))return;
            EditorApplication.playModeStateChanged-=PrepareReview;EditorApplication.playModeStateChanged+=PrepareReview;
        }
        static void PrepareReview(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            SessionState.SetBool("CNR.AnimationV3.Review",false);
            EditorApplication.playModeStateChanged-=PrepareReview;
            EditorApplication.delayCall+=()=>{
                var c=Object.FindFirstObjectByType<TutorialDeliveryController>();if(c==null)return;
                c.playerBody.simulated=false;c.player.position=c.doorstep.position;c.playerMovement.enabled=true;
                EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
                Debug.Log("ANIMATION_V3_GAMEVIEW_READY: saved scene, player at doorway; use real F and buttons");
            };
        }
        [MenuItem("CookAndRun/Delivery/Connect Downloaded Animation Pack v3")]
        public static void Build()
        {
            if(!Directory.Exists(Source))throw new DirectoryNotFoundException(Source);
            Directory.CreateDirectory(Folder);var json=File.ReadAllText(Source+"/asset_manifest.json");var m=JsonUtility.FromJson<Manifest>(json);
            foreach(string name in new[]{"README_KO.md","asset_manifest.json"}){string dest=Folder+name;if(!File.Exists(dest))File.Copy(Source+"/"+name,dest);else if(Hash(dest)!=Hash(Source+"/"+name))throw new InvalidOperationException("다른 팩 덮어쓰기 방지: "+dest);}
            // 동일한 기존 봉투 텍스처는 재사용한다. 기존 importer를 변경하지 않고 새 Sprite 참조만 만든다.
            const string bagPath="Assets/Sprites/Common/Delivery/Process/delivery_envelope.png";
            foreach(var e in m.assets){if(e.path.StartsWith("Props/")){if(Hash(bagPath)!=e.sha256)throw new InvalidOperationException("기존 봉투와 팩의 해시 불일치");continue;}
                string path=Folder+e.path;Directory.CreateDirectory(Path.GetDirectoryName(path));if(!File.Exists(path))File.Copy(Source+"/"+e.path,path);if(Hash(path)!=e.sha256)throw new InvalidOperationException("원본 해시 불일치: "+path);}
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string packPath=Folder+"DeliveryAnimationPack.asset";var pack=AssetDatabase.LoadAssetAtPath<DeliveryAnimationAssetPack>(packPath);
            if(pack==null){pack=ScriptableObject.CreateInstance<DeliveryAnimationAssetPack>();AssetDatabase.CreateAsset(pack,packPath);}
            var porch=m.assets.First(e=>e.path.Contains("porch_open"));var door=m.assets.First(e=>e.path.Contains("door_leaf"));var knock=m.assets.First(e=>e.path.Contains("player_knock"));var hand=m.assets.First(e=>e.path.Contains("player_handoff"));var npc=m.assets.First(e=>e.path.Contains("npc_receive"));
            pack.manifestVersion=m.version;pack.manifestSha256=Hash(Folder+"asset_manifest.json");pack.manifest=AssetDatabase.LoadAssetAtPath<TextAsset>(Folder+"asset_manifest.json");
            pack.porch=Import(porch,-1)[0];pack.doors=Import(door,0);pack.knock=Import(knock,1);pack.handoff=Import(hand,2);pack.npc=Import(npc,3);
            pack.doorNames=door.frames.Select(f=>f.name).ToArray();pack.knockNames=knock.frames.Select(f=>f.name).ToArray();pack.handoffNames=hand.frames.Select(f=>f.name).ToArray();pack.npcNames=npc.frames.Select(f=>f.name).ToArray();
            pack.handoffGripPixels=new[]{new Vector2(192,136),new Vector2(192,186),new Vector2(192,216),new Vector2(192,236),new Vector2(192,276),new Vector2(192,276),new Vector2(192,230),new Vector2(192,166)};
            var pixels=Pixels(Folder+npc.path);pack.npcHeadPixels=npc.frames.Select(f=>{var r=RectOf(f.unity_rect_bottom_left);var h=Head(pixels,r);return h+new Vector2(60,0);}).ToArray();Object.DestroyImmediate(pixels);
            pack.npcOpaquePixels=npc.frames.Select(f=>{var r=RectOf(f.unity_rect_bottom_left);var b=f.opaque_bbox_local_top_left;return new Rect(b[0],r.height-b[3],b[2]-b[0],b[3]-b[1]);}).ToArray();
            string spritePath=Folder+"EnvelopeOriginal.asset";pack.envelope=AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if(pack.envelope==null){var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(bagPath);pack.envelope=Sprite.Create(texture,new Rect(0,0,1322,1190),new Vector2(682f/1322,545.5f/1190),100,0,SpriteMeshType.FullRect);pack.envelope.name="EnvelopeOriginal";AssetDatabase.CreateAsset(pack.envelope,spritePath);}
            EditorUtility.SetDirty(pack);AssetDatabase.SaveAssets();
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");pack=AssetDatabase.LoadAssetAtPath<DeliveryAnimationAssetPack>(packPath);var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var p=c.firstPerson;
            if(pack.bellFallback==null)pack.bellFallback=p.handFrames[2];
            p.animationPack=pack;p.doorFrames=pack.doors;p.handFrames=pack.handoff;p.npcFrames=pack.npc;p.leftArmFrames=p.rightArmFrames=Array.Empty<Sprite>();
            var bg=p.composition.Find("PorchWall").GetComponent<Image>();bg.sprite=pack.porch;bg.type=Image.Type.Simple;bg.preserveAspect=true;Place(bg.rectTransform,pack.porchPosition,pack.porch.rect.size*pack.porchPixelScale);bg.transform.SetAsFirstSibling();
            p.composition.Find("DarkDoorway").gameObject.SetActive(false);p.composition.Find("ForegroundFrame").gameObject.SetActive(false);
            if(p.composition.GetComponent<RectMask2D>()==null)p.composition.gameObject.AddComponent<RectMask2D>();
            var openingSize=pack.openingPixels.size*pack.porchPixelScale;var center=pack.PorchPoint(pack.openingPixels.center);
            var npcClip=(RectTransform)p.npc.transform.parent;Place(npcClip,center,openingSize);npcClip.SetSiblingIndex(1);
            var doorClip=Node("PackDoorOpeningClip",p.composition);Place(doorClip,center,openingSize);doorClip.SetSiblingIndex(2);if(doorClip.GetComponent<RectMask2D>()==null)doorClip.gameObject.AddComponent<RectMask2D>();
            p.door.transform.SetParent(doorClip,false);p.door.rectTransform.anchorMin=p.door.rectTransform.anchorMax=Vector2.one*.5f;
            p.doorHinge=pack.PorchPoint(pack.hingePixels)-center;p.doorPixelScale=pack.doorPixelScale;p.npcPixelScale=pack.npcPixelScale;
            p.npcStanding=new Vector2(40,pack.PorchPoint(new Vector2(0,13)).y)-center;
            p.envelope.sprite=pack.envelope;p.hands.sprite=pack.handoff[0];p.hands.preserveAspect=p.npc.preserveAspect=p.door.preserveAspect=true;
            p.rightHand.gameObject.SetActive(false);p.Open(false);p.Close();p.returnButton.gameObject.SetActive(false);
            if(c.entrance!=null)c.entrance.gameObject.SetActive(false);c.view.firstPerson=p;
            EditorUtility.SetDirty(pack);EditorUtility.SetDirty(p);EditorUtility.SetDirty(c);EditorUtility.SetDirty(c.view);
            PrefabUtility.SaveAsPrefabAsset(p.gameObject,"Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("ANIMATION_PACK_V3_SAVED: manifest exact Rect, paired arms, 16 NPC states, original world, tutorial only");
        }
    }
}
