using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace CookAndRun.Delivery.Editor
{
    public static class DeliveryCutsceneSetup
    {
        const string Source="C:/Users/김재우/Documents/Codex/2026-11-03/new-chat/outputs/Delivery_Cutscene_Assets_v1/";
        const string Folder="Assets/Sprites/Tutorial/Delivery/CutsceneV1/";
        [Serializable] class Manifest {public Entry[] assets;}
        [Serializable] class Entry {public string path;public Frame[] frames;}
        [Serializable] class Frame {public int index;public string name;public int[] unity_rect_bottom_left,opaque_bounds_in_cell_top_left,estimated_hinge_top_in_cell_top_left,estimated_hinge_bottom_in_cell_top_left,estimated_button_center_in_cell_top_left,estimated_fingertip_in_cell_top_left;}
        static Vector2 Pixel(int[] point,int height)=>new Vector2(point[0],height-point[1]);
        static Rect Opaque(Frame f){var b=f.opaque_bounds_in_cell_top_left;return new Rect(b[0],f.unity_rect_bottom_left[3]-b[3],b[2]-b[0],b[3]-b[1]);}
        static string[] Sequence(string json,string key)
        {
            int start=json.IndexOf('[',json.IndexOf('"'+key+'"')),depth=0,end=start;
            for(;end<json.Length;end++){if(json[end]=='[')depth++;if(json[end]==']'&&--depth==0)break;else if(json[end]!=']')depth+=0;}
            return Regex.Matches(json.Substring(start,end-start+1),"\\[\\s*\"([^\"]+)\"\\s*,\\s*(\\d+)\\s*\\]").Cast<Match>().Select(m=>m.Groups[1].Value+"|"+m.Groups[2].Value).ToArray();
        }
        static Sprite[] Import(Entry entry)
        {
            string path=Folder+entry.path;AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;importer.alphaIsTransparency=true;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();
            var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();var old=provider.GetSpriteRects();
            var rects=entry.frames.Select(f=>{var r=f.unity_rect_bottom_left;string name=f.index.ToString("D2")+"_"+f.name;return new SpriteRect{name=name,rect=new Rect(r[0],r[1],r[2],r[3]),pivot=Vector2.one*.5f,alignment=SpriteAlignment.Custom,spriteID=old.FirstOrDefault(x=>x.name==name)?.spriteID??GUID.Generate()};}).ToArray();
            provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));provider.Apply();importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
        }
        static void BellAudio()
        {
            string path=Folder+"BrassBell.wav";if(File.Exists(path))return;const int rate=44100;int count=(int)(rate*.72);
            using(var w=new BinaryWriter(File.Create(path))){w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+count*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(count*2);
                for(int i=0;i<count;i++){double t=i/(double)rate,v=(Math.Sin(t*2*Math.PI*1046.5)*Math.Exp(-t*7)+.35*Math.Sin(t*2*Math.PI*2761)*Math.Exp(-t*17)+.15*Math.Sin(t*2*Math.PI*4110)*Math.Exp(-t*25))*Math.Min(1,t/.003);w.Write((short)(v*13000));}
            }
        }
        [MenuItem("CookAndRun/Delivery/Connect Cutscene Assets v1")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);string json=File.ReadAllText(Source+"asset_manifest.json");var manifest=JsonUtility.FromJson<Manifest>(json);
            foreach(string name in manifest.assets.Select(x=>x.path).Concat(new[]{"asset_manifest.json","README_KO.md","generation_prompts.json"})){
                string path=Folder+name;Directory.CreateDirectory(Path.GetDirectoryName(path));if(!File.Exists(path))File.Copy(Source+name,path);else if(!File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(Source+name)))throw new Exception("기존 파일 변경 보존: "+path);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);var sprites=manifest.assets.ToDictionary(x=>x.path,Import);
            var open=Sequence(json,"door_open_sequence_asset_frame");var close=Sequence(json,"door_close_sequence_asset_frame");if(open.Length!=5||!open.Reverse().SequenceEqual(close))throw new Exception("문 순서 검증 실패");
            const string packPath=Folder+"CutscenePack.asset";var pack=AssetDatabase.LoadAssetAtPath<DeliveryCutscenePack>(packPath);if(pack==null){pack=ScriptableObject.CreateInstance<DeliveryCutscenePack>();AssetDatabase.CreateAsset(pack,packPath);}
            pack.manifest=AssetDatabase.LoadAssetAtPath<TextAsset>(Folder+"asset_manifest.json");pack.doorSequence=new Sprite[5];pack.doorHingeTop=new Vector2[5];pack.doorHingeBottom=new Vector2[5];pack.doorOpaque=new Rect[5];
            for(int i=0;i<5;i++){var parts=open[i].Split('|');int n=int.Parse(parts[1]);var f=manifest.assets.First(x=>x.path==parts[0]).frames[n];pack.doorSequence[i]=sprites[parts[0]][n];pack.doorHingeTop[i]=Pixel(f.estimated_hinge_top_in_cell_top_left,f.unity_rect_bottom_left[3]);pack.doorHingeBottom[i]=Pixel(f.estimated_hinge_bottom_in_cell_top_left,f.unity_rect_bottom_left[3]);pack.doorOpaque[i]=Opaque(f);}
            pack.bellStates=sprites["Props/brass_bell_button_2.png"];pack.bellHands=sprites["Player/player_bell_press_fp_4.png"];
            var bell=manifest.assets.First(x=>x.path.StartsWith("Props/"));pack.buttonPixel=Pixel(bell.frames[0].estimated_button_center_in_cell_top_left,887);
            pack.bellFingertips=manifest.assets.First(x=>x.path.StartsWith("Player/")).frames.Select(f=>Pixel(f.estimated_fingertip_in_cell_top_left,f.unity_rect_bottom_left[3])).ToArray();EditorUtility.SetDirty(pack);
            const string motionPath=Folder+"TutorialCutsceneMotion.asset";var motion=AssetDatabase.LoadAssetAtPath<DeliveryFirstPersonMotionPack>(motionPath);if(motion==null){motion=Object.Instantiate(AssetDatabase.LoadAssetAtPath<DeliveryFirstPersonMotionPack>("Assets/Sprites/Tutorial/Delivery/AnimationV42/TutorialMotionV42.asset"));motion.name="TutorialCutsceneMotion";AssetDatabase.CreateAsset(motion,motionPath);}motion.cutscenePack=pack;motion.npcFoot=new Vector2(0,-278);EditorUtility.SetDirty(motion);
            BellAudio();AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);AssetDatabase.SaveAssets();
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");var p=Object.FindFirstObjectByType<TutorialDeliveryController>().firstPerson;p.motionPack=motion;p.backdrop.replacePaintedBell=true;
            var opening=new Rect(p.backdrop.Point(p.animationPack.openingPixels.min),p.backdrop.Point(p.animationPack.openingPixels.max)-p.backdrop.Point(p.animationPack.openingPixels.min));
            float closedScale=opening.height/pack.doorOpaque[0].height;p.cutsceneHingeBottom=opening.min+(pack.doorHingeBottom[0]-pack.doorOpaque[0].min)*closedScale;p.cutsceneHingeSpan=Vector2.Distance(pack.doorHingeTop[0],pack.doorHingeBottom[0])*closedScale;
            p.npcStanding=motion.npcFoot-opening.center;
            var node=p.roomRoot.Find("CutsceneBell");if(node==null){var go=new GameObject("CutsceneBell",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(p.roomRoot,false);node=go.transform;}
            p.cutsceneBell=node.GetComponent<Image>();p.cutsceneBell.sprite=pack.bellStates[0];p.cutsceneBell.material=motion.pixelMaterial;p.cutsceneBell.raycastTarget=false;var rt=p.cutsceneBell.rectTransform;rt.anchorMin=rt.anchorMax=Vector2.one*.5f;rt.pivot=pack.bellStates[0].pivot/pack.bellStates[0].rect.size;rt.sizeDelta=pack.bellStates[0].rect.size*pack.bellPixelScale;rt.anchoredPosition=p.backdrop.Point(p.animationPack.bellPixels)+Vector2.down*20;rt.localScale=Vector3.one;
            p.bellSound=AssetDatabase.LoadAssetAtPath<AudioClip>(Folder+"BrassBell.wav");p.doorProjection.enabled=false;p.registeredArms.enabled=false;p.npcDoorReach.enabled=false;p.Open(false);p.Close();EditorUtility.SetDirty(p);EditorUtility.SetDirty(p.backdrop);
            PrefabUtility.SaveAsPrefabAsset(p.gameObject,"Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("CUTSCENE_V1_SAVED manifest door poses, synchronized bell, original NPC behind door");
        }
    }
}
