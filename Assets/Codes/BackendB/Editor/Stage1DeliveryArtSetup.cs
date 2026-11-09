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
    /// <summary>사용자가 요청한 Stage1 원화/저장된 표시 프리팹만 연결한다. 튜토리얼·주문 데이터·물리 루트는 수정하지 않는다.</summary>
    public static class Stage1DeliveryArtSetup
    {
        const string Root="Assets/Sprites/stage1/DeliveryInteractionV1/";
        static readonly string[] Names={"wait","blink","reach_empty","grasp_bag","hold_bag","happy_bag","angry_bag","cradle_bag","calm_reach","calm_grip","calm_pull","calm_close","angry_reach","angry_grip","angry_pull","angry_close"};
        static Sprite[] Import(string relative,int columns,int rows,string[] names=null)
        {
            string path=Root+relative;AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=columns*rows==1?SpriteImportMode.Single:SpriteImportMode.Multiple;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Point;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.isReadable=true;importer.spritePixelsPerUnit=100;
            importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(columns*rows>1) {
                var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
                var old=provider.GetSpriteRects();var sprites=new SpriteRect[columns*rows];
                for(int i=0;i<sprites.Length;i++) {
                    int col=i%columns,row=i/columns;int x0=col*texture.width/columns,x1=(col+1)*texture.width/columns;
                    int y0=texture.height-(row+1)*texture.height/rows,y1=texture.height-row*texture.height/rows;
                    string name=i.ToString("D2")+"_"+(names!=null?names[i]:"pose");
                    sprites[i]=new SpriteRect{name=name,rect=new Rect(x0,y0,x1-x0,y1-y0),alignment=SpriteAlignment.Custom,pivot=new Vector2(.5f,0),spriteID=old.FirstOrDefault(s=>s.name==name)?.spriteID??GUID.Generate()};
                }
                provider.SetSpriteRects(sprites);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(sprites.Select(s=>new SpriteNameFileIdPair(s.name,s.spriteID)));provider.Apply();importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
        }
        static Rect Opaque(Sprite s)
        {
            var rect=s.rect;var pixels=s.texture.GetPixels32();int minX=(int)rect.width,minY=(int)rect.height,maxX=-1,maxY=-1;
            for(int y=0;y<(int)rect.height;y++)for(int x=0;x<(int)rect.width;x++) {
                if(pixels[((int)rect.y+y)*s.texture.width+(int)rect.x+x].a<192)continue;
                minX=Math.Min(minX,x);minY=Math.Min(minY,y);maxX=Math.Max(maxX,x);maxY=Math.Max(maxY,y);
            }
            if(maxX<0)throw new InvalidOperationException("빈 프레임: "+s.name);
            return new Rect(minX,minY,maxX-minX+1,maxY-minY+1);
        }
        static Image Image(string name,Transform parent,Sprite sprite,Vector2 position,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(parent,false);
            var im=go.GetComponent<Image>();im.sprite=sprite;im.raycastTarget=false;im.rectTransform.anchoredPosition=position;im.rectTransform.sizeDelta=size;return im;
        }
        static RectTransform Anchor(string name,Transform parent)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return (RectTransform)go.transform;
        }
        static DeliveryFirstPersonPresentation BuildPresentation(TutorialDeliveryView view,Stage1DeliveryArt art)
        {
            var root=Anchor("Stage1FirstPersonPresentation",view.transform);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.sizeDelta=Vector2.zero;root.SetAsFirstSibling();
            var p=root.gameObject.AddComponent<DeliveryFirstPersonPresentation>();p.stage1Art=art;
            var overlay=Image("FirstPersonOverlay",root,null,Vector2.zero,Vector2.zero);overlay.color=new Color(.10f,.12f,.11f);overlay.raycastTarget=true;
            overlay.rectTransform.anchorMin=Vector2.zero;overlay.rectTransform.anchorMax=Vector2.one;overlay.gameObject.AddComponent<RectMask2D>();p.overlay=overlay.gameObject;
            p.composition=Anchor("Composition1280x720",overlay.transform);p.composition.sizeDelta=new Vector2(1280,720);
            Image("ApartmentEntrance",p.composition,art.background,Vector2.zero,new Vector2(1280,720));
            var clip=Anchor("DoorwayNpcClip",p.composition);clip.sizeDelta=art.doorway.size;clip.anchoredPosition=art.doorway.center;clip.gameObject.AddComponent<RectMask2D>();
            // NPC 좌표는 composition 기준을 사용하므로 같은 원점을 유지하는 자식 레이어를 둔다.
            var actor=Anchor("ActorCoordinates",clip);actor.anchoredPosition=-art.doorway.center;actor.sizeDelta=new Vector2(1280,720);
            p.npc=Image("Customer",actor,art.customers[0].poses[0],art.npcFoot,Vector2.one);
            p.npcGrip=Anchor("EnvelopeGrip",p.npc.transform);p.npcHead=Anchor("Head",p.npc.transform);
            p.door=Image("ApartmentDoor",p.composition,art.doors[0],Vector2.zero,Vector2.one);
            p.envelope=Image("SeparateEnvelope",p.composition,art.bag,Vector2.zero,Vector2.one);
            p.hands=Image("PlayerHands",p.composition,null,Vector2.zero,Vector2.one);
            p.rightHand=Image("UnusedRightHand",p.composition,null,Vector2.zero,Vector2.one);p.rightHand.gameObject.SetActive(false);
            p.armViewport=(RectTransform)overlay.transform;
            var tutorial=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab").GetComponent<DeliveryFirstPersonPresentation>();
            p.noticeBubble=Image("NpcReactionBubble",p.composition,tutorial.noticeBubble.sprite,Vector2.zero,Vector2.one);
            p.notice=Object.Instantiate(tutorial.notice,p.composition);p.notice.name="NpcReactionText";p.notice.raycastTarget=false;
            p.speechTail=Image("NpcSpeechTail",p.composition,tutorial.speechTail.GetComponent<Image>().sprite,Vector2.zero,Vector2.one).rectTransform;
            p.speechTail.SetSiblingIndex(p.noticeBubble.transform.GetSiblingIndex());
            p.SelectStage1Customer(0);p.Open(false);p.Close();return p;
        }
        [MenuItem("CookAndRun/Delivery/Build Stage1 Customer Interactions")]
        public static void Build()
        {
            var path=Root+"Stage1DeliveryArt.asset";var art=AssetDatabase.LoadAssetAtPath<Stage1DeliveryArt>(path);
            if(art==null){art=ScriptableObject.CreateInstance<Stage1DeliveryArt>();AssetDatabase.CreateAsset(art,path);}
            art.customers=new Stage1DeliveryArt.Customer[3];string[] ids={"grandmother","man","woman"};
            for(int i=0;i<3;i++) {
                var poses=Import("NPC/"+ids[i]+"_delivery_16.png",4,4,Names);
                var frontal=Import("NPC/"+ids[i]+"_front_8.png",4,2,Names.Take(8).ToArray());
                Array.Copy(frontal,poses,8);
                art.customers[i]=new Stage1DeliveryArt.Customer{id=ids[i],poses=poses,opaque=poses.Select(Opaque).ToArray()};
                // 실제 수령 포즈 3번 셀의 봉투 사각형. 보조 봉투를 이 위치/크기로 맞춘 후 같은 프레임에 숨긴다.
                var s=poses[3];art.customers[i].receivedBag=new Rect(s.rect.width*.405f,s.rect.height*.24f,s.rect.width*.19f,s.rect.height*.19f);
            }
            art.background=Import("Environment/apartment_open_entry.png",1,1)[0];
            art.doors=Import("Environment/apartment_door_open_8_v2.png",4,2);art.doorOpaque=art.doors.Select(Opaque).ToArray();
            art.doorHinges=art.doorOpaque.Select(r=>new Vector2(r.xMax,r.center.y)).ToArray();
            art.playerHands=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab").GetComponent<DeliveryFirstPersonPresentation>().motionPack;
            art.bag=AssetDatabase.LoadAssetAtPath<DeliveryAnimationAssetPack>("Assets/Sprites/Tutorial/Delivery/AnimationPackV3/DeliveryAnimationPack.asset").envelope;
            art.manifest=AssetDatabase.LoadAssetAtPath<TextAsset>(Root+"asset_manifest.json");EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
            foreach(string sceneName in new[]{"Stage1_Delivery","Stage1_Delivery_Practice"}) {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+sceneName+".unity");var c=Object.FindFirstObjectByType<Stage1DeliveryController>();
                art=AssetDatabase.LoadAssetAtPath<Stage1DeliveryArt>(path);
                if(art==null)throw new InvalidOperationException("Stage1 원화 팩을 다시 읽지 못했습니다.");
                if(c.firstPerson!=null)Object.DestroyImmediate(c.firstPerson.gameObject);
                var p=BuildPresentation(c.view,art);c.firstPerson=p;c.view.firstPerson=p;
                PrefabUtility.SaveAsPrefabAsset(p.gameObject,"Assets/Prefabs/Stage1/Stage1FirstPersonPresentation.prefab");
                EditorUtility.SetDirty(c);EditorUtility.SetDirty(c.view);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();Debug.Log("STAGE1_DELIVERY_ART_BUILT");
        }
        /// <summary>프론트 편집 도구: 기존 씬 오브젝트를 재생성하지 않고 정면 포즈와 문 옆 봉투 배치만 갱신한다.</summary>
        public static void ApplyFrontRevision()
        {
            var path=Root+"Stage1DeliveryArt.asset";
            var art=AssetDatabase.LoadAssetAtPath<Stage1DeliveryArt>(path);
            for(int i=0;i<art.customers.Length;i++) {
                var customer=art.customers[i];var front=Import("NPC/"+customer.id+"_front_8.png",4,2,Names.Take(8).ToArray());
                Array.Copy(front,customer.poses,8);customer.opaque=customer.poses.Select(Opaque).ToArray();
                var s=front[3];customer.receivedBag=new Rect(s.rect.width*.405f,s.rect.height*.24f,s.rect.width*.19f,s.rect.height*.19f);
            }
            EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
            string bagPath="Assets/Sprites/stage1/Props/food_bag_at_door_v1.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(bagPath);bool readable=importer.isReadable;
            importer.isReadable=true;importer.SaveAndReimport();
            var bag=AssetDatabase.LoadAllAssetsAtPath(bagPath).OfType<Sprite>().First();var bounds=Opaque(bag);
            // 그림의 투명 여백을 제외한 실제 봉투 높이 0.62 월드 단위, 문 오른쪽 바로 옆/바닥에 접지.
            float scale=.62f*bag.pixelsPerUnit/bounds.height;
            Vector2 bottomLeft=(bounds.min-bag.pivot)/bag.pixelsPerUnit*scale;
            foreach(string sceneName in new[]{"Stage1_Delivery","Stage1_Delivery_Practice"}) {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+sceneName+".unity");var c=Object.FindFirstObjectByType<Stage1DeliveryController>();
                for(int i=0;i<c.doorBags.Length;i++) {
                    var t=c.doorBags[i].transform;t.localScale=Vector3.one*scale;
                    t.position=new Vector3(c.doors[i].position.x+.58f-bottomLeft.x,-1.20f-bottomLeft.y,t.position.z);
                    EditorUtility.SetDirty(t);
                }
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            importer=(TextureImporter)AssetImporter.GetAtPath(bagPath);importer.isReadable=readable;importer.SaveAndReimport();
            AssetDatabase.SaveAssets();Debug.Log("STAGE1_FRONT_REVISION_APPLIED");
        }
    }
}
