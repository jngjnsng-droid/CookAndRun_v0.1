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
    /// <summary>튜토리얼 전용 보완본과 기존 현관의 실제 픽셀 경계를 연결한다. 원본 PNG/.meta 및 공통/STAGE1 프리팹은 변경하지 않는다.</summary>
    public static class DeliveryFirstPersonCompletionSetup
    {
        const string Folder="Assets/Sprites/Tutorial/Delivery/FirstPerson/Completed/";
        internal static Sprite[] ImportAtlas(string name,int columns,int rows,bool feet,string folder=Folder)
        {
            string path=folder+name;AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.mipmapEnabled=false;
            importer.alphaIsTransparency=true;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.maxTextureSize=4096;importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
            importer=(TextureImporter)AssetImporter.GetAtPath(path);
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);texture.LoadImage(File.ReadAllBytes(path));
            var pixels=texture.GetPixels32();var factory=new SpriteDataProviderFactories();factory.Init();
            var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();var previous=provider.GetSpriteRects();
            var slices=new SpriteRect[columns*rows];int width=texture.width/columns,height=texture.height/rows;
            for(int i=0;i<slices.Length;i++) {
                int x=(i%columns)*width,y=(rows-1-i/columns)*height,minX=x+width,minY=y+height,maxX=x,maxY=y;
                for(int py=y;py<y+height;py++)for(int px=x;px<x+width;px++)if(pixels[py*texture.width+px].a>=180){minX=Math.Min(minX,px);maxX=Math.Max(maxX,px);minY=Math.Min(minY,py);maxY=Math.Max(maxY,py);}
                if(minX>maxX)throw new InvalidOperationException("빈 보완 프레임: "+name+":"+i);
                float pivotX=.5f;
                if(feet) {
                    int left=maxX,right=minX;
                    for(int py=minY;py<Math.Min(maxY,minY+25);py++)for(int px=minX;px<=maxX;px++)if(pixels[py*texture.width+px].a>=180){left=Math.Min(left,px);right=Math.Max(right,px);}
                    pivotX=((left+right)*.5f-minX)/(maxX-minX+1);
                }
                string pose="pose"+i;
                slices[i]=new SpriteRect {name=pose,rect=new Rect(minX,minY,maxX-minX+1,maxY-minY+1),pivot=new Vector2(pivotX,0),alignment=SpriteAlignment.Custom,spriteID=previous.FirstOrDefault(s=>s.name==pose)?.spriteID??GUID.Generate()};
            }
            provider.SetSpriteRects(slices);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(slices.Select(s=>new SpriteNameFileIdPair(s.name,s.spriteID)));provider.Apply();importer.SaveAndReimport();Object.DestroyImmediate(texture);
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>int.Parse(s.name.Substring(4))).ToArray();
        }
        static Sprite Crop(string name,string texturePath,Rect rect,Vector2 pivot,float ppu=100,Vector4 border=default)
        {
            string path=Folder+name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(saved!=null)return saved;
            var sprite=Sprite.Create(AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath),rect,pivot,ppu,0,SpriteMeshType.FullRect,border);sprite.name=name;AssetDatabase.CreateAsset(sprite,path);return sprite;
        }
        static RectTransform Node(string name,Transform parent)
        {
            var found=parent.Find(name) as RectTransform;if(found!=null)return found;
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return (RectTransform)go.transform;
        }
        static void Place(RectTransform rect,Vector2 pos,Vector2 size) {rect.anchorMin=rect.anchorMax=Vector2.one*.5f;rect.pivot=Vector2.one*.5f;rect.anchoredPosition=pos;rect.sizeDelta=size;rect.localScale=Vector3.one;}
        [MenuItem("CookAndRun/Delivery/Complete Tutorial Handoff And Exit")]
        public static void Build()
        {
            var frames=ImportAtlas("npc_fullbody_poses_v2.png",4,3,true);var arms=ImportAtlas("player_cute_arms_v2.png",3,2,false);
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var p=c.firstPerson;
            if(p==null)throw new InvalidOperationException("기존 튜토리얼 1인칭 표시 연결이 필요합니다.");
            p.npcFrames=frames;p.handFrames=arms;
            // 생성본의 4번 타일에는 손목 소매가 남아 있어 사용하지 않는다. 같은 짧은 전달 팔의 하강 동작으로 대체한다.
            p.handFrames[4]=arms[3];
            string entrance="Assets/Sprites/Tutorial/Delivery/Entrance/";
            var frame=p.composition.Find("ForegroundFrame").GetComponent<Image>();
            frame.sprite=Crop("PorchFrameWithoutDuplicateSteps",entrance+"tutorial_doorframe_foreground.png",new Rect(342,249,636,840),Vector2.one*.5f);
            Place(frame.rectTransform,new Vector2(-85,-7),new Vector2(636,840)*(480f/840));
            var inside=p.composition.Find("DarkDoorway").GetComponent<Image>();
            inside.sprite=Crop("InteriorOnly",entrance+"tutorial_doorway_base.png",new Rect(526,343,294,570),Vector2.one*.5f);
            Place(inside.rectTransform,new Vector2(-85,-41),new Vector2(210,402));inside.preserveAspect=false;
            // 실제 어두운 내부만 타일링한다. 원본의 두 번째 문틀/계단은 겹치지 않는다.
            inside.type=Image.Type.Tiled;
            var clip=(RectTransform)p.npc.transform.parent;Place(clip,new Vector2(-85,-41),new Vector2(210,418));
            p.npcStanding=new Vector2(0,-206);p.npcPixelScale=1.1f;p.npc.rectTransform.pivot=new Vector2(.5f,0);p.npc.rectTransform.anchoredPosition=p.npcStanding;
            p.npc.sprite=frames[0];p.npc.rectTransform.sizeDelta=frames[0].rect.size*p.npcPixelScale;
            p.npcGrip=Node("EnvelopeGrip",p.npc.transform);p.npcHead=Node("HeadAnchor",p.npc.transform);
            foreach(var node in new[]{p.npcGrip,p.npcHead}){node.anchorMin=node.anchorMax=new Vector2(.5f,0);node.sizeDelta=Vector2.zero;}
            p.npcGrip.anchoredPosition=new Vector2(0,134);p.npcHead.anchoredPosition=new Vector2(0,p.npc.rectTransform.sizeDelta.y*.96f);
            p.doorHinge=new Vector2(-233,-242);p.doorPixelScale=.893f;p.doorBottomOffsets=new[]{0f,23f,23f,24f};
            p.armViewport=Node("ScreenEdgeArms",p.overlay.transform);p.armViewport.anchorMin=Vector2.zero;p.armViewport.anchorMax=Vector2.one;p.armViewport.offsetMin=p.armViewport.offsetMax=Vector2.zero;
            if(p.armViewport.GetComponent<RectMask2D>()==null)p.armViewport.gameObject.AddComponent<RectMask2D>();
            p.hands.transform.SetParent(p.armViewport,false);p.hands.rectTransform.anchorMin=p.hands.rectTransform.anchorMax=new Vector2(.5f,0);p.hands.rectTransform.pivot=new Vector2(.5f,0);
            p.hands.sprite=arms[0];
            string bubblePath=AssetDatabase.GetAssetPath(p.noticeBubble.sprite.texture);
            p.noticeBubble.sprite=Crop("SpeechBodyFramed",bubblePath,new Rect(44,220,2088,385),Vector2.one*.5f,500,new Vector4(40,40,40,40));p.noticeBubble.type=Image.Type.Sliced;p.noticeBubble.preserveAspect=false;
            p.speechTail=Node("TrackedSpeechTail",p.composition);var tail=p.speechTail.GetComponent<Image>()??p.speechTail.gameObject.AddComponent<Image>();tail.sprite=Crop("SpeechTail",bubblePath,new Rect(527,110,105,155),new Vector2(.5f,1));tail.raycastTarget=false;
            p.speechTail.SetSiblingIndex(p.noticeBubble.transform.GetSiblingIndex());
            p.notice.fontSize=20;p.notice.resizeTextForBestFit=true;p.notice.resizeTextMinSize=14;p.notice.resizeTextMaxSize=20;
            c.view.firstPerson=p;EditorUtility.SetDirty(c);EditorUtility.SetDirty(c.view);p.Close();
            PrefabUtility.SaveAsPrefabAsset(p.gameObject,"Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab");
            EditorUtility.SetDirty(p);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("FIRST_PERSON_COMPLETION_SAVED: full body + cute arms + tracked speech + return after closed door");
        }
    }
}
