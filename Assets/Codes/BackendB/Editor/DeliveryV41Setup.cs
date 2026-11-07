using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace CookAndRun.Delivery.Editor
{
    /// <summary>기존 v4 미커밋 작업/원화를 보존하고 표시 연결만 v4.1 프로필로 저장한다.</summary>
    public static class DeliveryV41Setup
    {
        const string Folder="Assets/Sprites/Tutorial/Delivery/AnimationV41/";
        static RectTransform Node(string name,Transform parent)
        {
            var r=parent.Find(name) as RectTransform;if(r!=null)return r;var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return (RectTransform)go.transform;
        }
        static void Place(RectTransform r,Vector2 p,Vector2 size){r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=p;r.sizeDelta=size;r.localScale=Vector3.one;r.localRotation=Quaternion.identity;}
        static DeliveryPorchBackdrop Backdrop(string name,Transform parent,bool front,DeliveryAnimationAssetPack art,DeliveryFirstPersonMotionPack profile)
        {
            var r=Node(name,parent);if(r.GetComponent<CanvasRenderer>()==null)r.gameObject.AddComponent<CanvasRenderer>();var g=r.GetComponent<DeliveryPorchBackdrop>()??r.gameObject.AddComponent<DeliveryPorchBackdrop>();
            g.texture=art.porch.texture;g.sourceSize=art.porch.rect.size;g.openingPixels=art.openingPixels;g.position=profile.porchPosition;g.pixelScale=profile.porchPixelScale;g.openingWidth=profile.openingWidth;g.frameOnly=front;g.raycastTarget=false;Place(r,Vector2.zero,new Vector2(1280,720));return g;
        }
        static void KnockAudio()
        {
            string path=Folder+"SoftWoodKnock.wav";if(File.Exists(path))return;
            const int sampleRate=44100;int samples=(int)(sampleRate*.085f);var random=new System.Random(41);
            using(var file=File.Create(path))using(var writer=new BinaryWriter(file)){
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+samples*2);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(sampleRate);writer.Write(sampleRate*2);writer.Write((short)2);writer.Write((short)16);writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(samples*2);
                for(int i=0;i<samples;i++){double t=i/(double)sampleRate,envelope=Math.Exp(-t*68)*Math.Min(1,t/.0015);double noise=random.NextDouble()*2-1;double value=(.52*Math.Sin(2*Math.PI*165*t)+.23*Math.Sin(2*Math.PI*390*t)+.18*noise*Math.Exp(-t*140))*envelope;writer.Write((short)(value*18000));}
            }
        }
        static float RegisteredFistWidth(Sprite sprite,Vector2 fist,Vector2 wrist)
        {
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite.texture)));
            float angle=Vector2.SignedAngle(wrist-fist,new Vector2(45,-90))*Mathf.Deg2Rad,c=Mathf.Cos(angle),s=Mathf.Sin(angle);float min=float.MaxValue,max=float.MinValue;
            for(int y=0;y<sprite.rect.height;y++)for(int x=0;x<sprite.rect.width;x++){
                var p=new Vector2(x,y);if(Vector2.Dot(p-wrist,fist-wrist)<0 || texture.GetPixel((int)sprite.rect.x+x,(int)sprite.rect.y+y).a<.75f)continue;
                p-=fist;float rotated=p.x*c-p.y*s;min=Mathf.Min(min,rotated);max=Mathf.Max(max,rotated);
            }
            Object.DestroyImmediate(texture);return max-min;
        }
        [MenuItem("CookAndRun/Delivery/Apply v4.1 Continuous Presentation")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            const string path=Folder+"TutorialMotionV41.asset";var profile=AssetDatabase.LoadAssetAtPath<DeliveryFirstPersonMotionPack>(path);
            if(profile==null){profile=Object.Instantiate(AssetDatabase.LoadAssetAtPath<DeliveryFirstPersonMotionPack>("Assets/Sprites/Tutorial/Delivery/AnimationPackV4/TutorialMotion.asset"));profile.name="TutorialMotionV41";AssetDatabase.CreateAsset(profile,path);}
            profile.continuousV41=true;profile.openingWidth=.90f;profile.doorOpenAngle=82;profile.doorPerspective=1100;profile.npcFoot=new Vector2(30,-278);
            profile.knockRegistration=new DeliveryArmRegistration[8];
            Vector2[] wrists={new Vector2(215,128),new Vector2(193,209),new Vector2(207,212),new Vector2(143,264),new Vector2(200,226),new Vector2(204,216),new Vector2(216,189),new Vector2(217,126)};
            Vector2[] sleeves={new Vector2(279,60),new Vector2(260,77),new Vector2(281,80),new Vector2(294,80),new Vector2(285,60),new Vector2(300,62),new Vector2(300,61),new Vector2(300,42)};
            for(int i=0;i<8;i++)profile.knockRegistration[i]=new DeliveryArmRegistration(profile.knockContactPixels[i],wrists[i],sleeves[i],RegisteredFistWidth(profile.knock[i],profile.knockContactPixels[i],wrists[i]),50,140);
            profile.handoffLeftRegistration=new DeliveryArmRegistration[8];profile.handoffRightRegistration=new DeliveryArmRegistration[8];
            Vector2[] fists={new Vector2(122,232),new Vector2(120,261),new Vector2(121,302),new Vector2(130,302),new Vector2(125,308),new Vector2(120,285),new Vector2(122,250),new Vector2(125,218)};
            Vector2[] hw={new Vector2(95,203),new Vector2(95,230),new Vector2(105,270),new Vector2(105,265),new Vector2(100,269),new Vector2(88,255),new Vector2(100,212),new Vector2(100,182)};
            for(int i=0;i<8;i++){profile.handoffLeftRegistration[i]=new DeliveryArmRegistration(fists[i],hw[i],new Vector2(55,118),90,42,105);profile.handoffRightRegistration[i]=new DeliveryArmRegistration(new Vector2(384-fists[i].x,fists[i].y),new Vector2(384-hw[i].x,hw[i].y),new Vector2(329,118),90,42,105);}
            EditorUtility.SetDirty(profile);KnockAudio();AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);AssetDatabase.SaveAssets();
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");profile=AssetDatabase.LoadAssetAtPath<DeliveryFirstPersonMotionPack>(path);var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var p=c.firstPerson;p.motionPack=profile;
            p.fullBackground=Node("FullScreenPorchBackground",p.overlay.transform);Place(p.fullBackground,Vector2.zero,Vector2.zero);p.fullBackground.SetAsFirstSibling();
            p.backdrop=Backdrop("OriginalPorchAndWallExtension",p.fullBackground,false,p.animationPack,profile);
            p.porchFloor.transform.SetParent(p.fullBackground,false);p.porchFloor.transform.SetAsFirstSibling();
            foreach(string name in new[]{"PorchWall","ExistingWallSides"}){var go=p.roomRoot.Find(name);if(go!=null)go.gameObject.SetActive(false);}
            var mask=p.composition.GetComponent<RectMask2D>();if(mask!=null)mask.enabled=false;
            p.frontFrame=Backdrop("OriginalFrameForeground",p.roomRoot,true,p.animationPack,profile);p.frontFrame.transform.SetAsLastSibling();
            Vector2 a=p.backdrop.Point(p.animationPack.openingPixels.min),b=p.backdrop.Point(p.animationPack.openingPixels.max);var opening=new Rect(a,b-a);
            var npcClip=(RectTransform)p.npc.transform.parent;Place(npcClip,opening.center,opening.size);npcClip.GetComponent<RectMask2D>().enabled=true;
            p.npcStanding=profile.npcFoot-opening.center;p.npcPixelScale=profile.npcPixelScale;
            var oldClip=p.roomRoot.Find("PackDoorOpeningClip");if(oldClip!=null){var m=oldClip.GetComponent<RectMask2D>();if(m!=null)m.enabled=false;}
            var swing=Node("DoorSwingLayer",p.roomRoot);Place(swing,Vector2.zero,new Vector2(1280,720));swing.SetSiblingIndex(p.frontFrame.transform.GetSiblingIndex());
            p.door.transform.SetParent(swing,false);Place(p.door.rectTransform,Vector2.zero,p.animationPack.doors[0].rect.size*p.doorPixelScale);p.doorHinge=Vector2.zero;
            p.doorProjection=p.door.GetComponent<DeliveryDoorProjection>()??p.door.gameObject.AddComponent<DeliveryDoorProjection>();p.doorProjection.hingeBottom=opening.min;p.doorProjection.size=opening.size;p.doorProjection.perspective=profile.doorPerspective;p.door.material=profile.pixelMaterial;
            p.handleGrip.gameObject.SetActive(false);p.handleGrip.sprite=null;
            p.registeredArms=p.hands.GetComponent<DeliveryRegisteredArms>()??p.hands.gameObject.AddComponent<DeliveryRegisteredArms>();p.registeredArms.enabled=false;
            p.npcDoorReach=p.npc.GetComponent<DeliveryNpcDoorReach>()??p.npc.gameObject.AddComponent<DeliveryNpcDoorReach>();p.npcDoorReach.enabled=false;
            p.knockSound=AssetDatabase.LoadAssetAtPath<AudioClip>(Folder+"SoftWoodKnock.wav");if(p.audioSource==null)p.audioSource=p.gameObject.GetComponent<AudioSource>();if(p.audioSource==null)p.audioSource=p.gameObject.AddComponent<AudioSource>();p.audioSource.playOnAwake=false;p.audioSource.spatialBlend=0;p.audioSource.volume=.65f;
            p.Open(false);p.Close();p.returnButton.gameObject.SetActive(false);EditorUtility.SetDirty(p);PrefabUtility.SaveAsPrefabAsset(p.gameObject,"Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("V41_SAVED: full viewport backdrop; .90 aperture; fixed-height continuous original door; registered arms; connected NPC behind door");
        }
    }
}
