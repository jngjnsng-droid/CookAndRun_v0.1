using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace CookAndRun.Delivery.Editor
{
    public static class DeliveryGraphicsAudit
    {
        public const string Output="Documentation/GraphicsStyle";
        [Serializable] public class Frame
        {
            public string name,path,guid,filter,compression;
            public Rect rect; public Vector2 pivot; public float ppu,opaqueWorldHeight,footWorldY;
            public Vector3 rootScale; public int width,height,opaqueColors; public RectInt alphaBounds;
        }
        [Serializable] public class SceneProfile
        {
            public string scene;public float cameraOrtho;public Vector3 cameraPosition;
            public Frame player,npc;public Frame[] playerFrames,npcFrames;
        }
        [Serializable] public class Report { public SceneProfile[] scenes; }
        public static void Before() { Run("Before"); }
        public static void After() { Run("After"); }
        static void Run(string suffix)
        {
            Directory.CreateDirectory(Output);var reports=new List<SceneProfile>();
            foreach(var path in new[]{"Assets/Scenes/Kitchen.unity","Assets/Scenes/Tutorial_delivery.unity"}) {
                var scene=EditorSceneManager.OpenScene(path);var camera=Camera.main;
                var player=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(x=>x.GetType().Name=="PlayerMovement").gameObject;
                var report=new SceneProfile {scene=path,cameraOrtho=camera.orthographicSize,cameraPosition=camera.transform.position};
                var renderer=player.GetComponent<SpriteRenderer>();report.player=Describe(renderer.sprite,renderer);
                report.playerFrames=Frames(player.GetComponent<Animator>()).Select(s=>Describe(s,renderer)).ToArray();
                var c=Object.FindFirstObjectByType<TutorialDeliveryController>();
                if(c!=null) {
                    report.npc=Describe(c.npcRenderer.sprite,c.npcRenderer);
                    report.npcFrames=Frames(c.npcAnimator).Concat(c.happyFrames).Concat(c.angryFrames).Distinct().Select(s=>Describe(s,c.npcRenderer)).ToArray();
                    c.player.position=c.doorstep.position+Vector3.left*(c.doorRadius*.5f);
                    c.npcRenderer.enabled=true;
                }
                foreach(var visual in Object.FindObjectsByType<DeliveryCharacterPresentation>(FindObjectsSortMode.None)) visual.RefreshPresentation();
                camera.transform.position=new Vector3(player.transform.position.x+(c==null?0:camera.orthographicSize*1280f/900*.24f),player.transform.position.y+1,-10);
                CaptureScene(Output+"/"+(c==null?"KitchenReference":"Delivery")+suffix+".png",1280,900);
                reports.Add(report);
            }
            File.WriteAllText(Output+"/"+suffix+".json",JsonUtility.ToJson(new Report {scenes=reports.ToArray()},true));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            Debug.Log("GRAPHICS_AUDIT_"+suffix.ToUpperInvariant()+"_SAVED");
        }
        static Sprite[] Frames(Animator animator)
        {
            return animator.runtimeAnimatorController.animationClips.SelectMany(clip=>AnimationUtility.GetObjectReferenceCurveBindings(clip)
                .SelectMany(binding=>AnimationUtility.GetObjectReferenceCurve(clip,binding)).Select(key=>key.value).OfType<Sprite>()).Distinct().ToArray();
        }
        public static Frame Describe(Sprite sprite,SpriteRenderer renderer)
        {
            var path=AssetDatabase.GetAssetPath(sprite.texture);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            var t=new Texture2D(2,2);ImageConversion.LoadImage(t,File.ReadAllBytes(path));var r=sprite.rect;
            var alpha=Alpha(t,r);var colors=new HashSet<Color32>();
            for(int y=alpha.yMin;y<alpha.yMax;y++)for(int x=alpha.xMin;x<alpha.xMax;x++){var color=(Color32)t.GetPixel(x,y);if(color.a>=230)colors.Add(color);}
            var presentation=renderer.GetComponent<DeliveryCharacterPresentation>();float scale=presentation==null?renderer.transform.lossyScale.y:presentation.uniformWorldScale;
            var frame=new Frame {name=sprite.name,path=path,guid=AssetDatabase.AssetPathToGUID(path),rect=r,pivot=sprite.pivot,ppu=sprite.pixelsPerUnit,
                filter=importer.filterMode.ToString(),compression=importer.textureCompression.ToString(),rootScale=renderer.transform.lossyScale,width=t.width,height=t.height,
                alphaBounds=alpha,opaqueColors=colors.Count,opaqueWorldHeight=alpha.height/sprite.pixelsPerUnit*scale,
                footWorldY=renderer.transform.position.y+(alpha.yMin-r.y-sprite.pivot.y)/sprite.pixelsPerUnit*scale+(presentation==null?0:presentation.footOffset)};
            Object.DestroyImmediate(t);return frame;
        }
        public static RectInt Alpha(Texture2D t,Rect rect)
        {
            int xmin=t.width,ymin=t.height,xmax=-1,ymax=-1;
            for(int y=(int)rect.yMin;y<(int)rect.yMax;y++)for(int x=(int)rect.xMin;x<(int)rect.xMax;x++)if(t.GetPixel(x,y).a>=.25f){xmin=Mathf.Min(x,xmin);ymin=Mathf.Min(y,ymin);xmax=Mathf.Max(x,xmax);ymax=Mathf.Max(y,ymax);}
            return new RectInt(xmin,ymin,xmax-xmin+1,ymax-ymin+1);
        }
        // 편집/Play 양쪽에서 저장된 씬을 렌더한다. 임시 RenderTexture만 생성하고 씬/Canvas 설정은 복원한다.
        public static void CaptureScene(string path,int width,int height)
        {
            var camera=Camera.main;var target=new RenderTexture(width,height,24);var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;float oldAspect=camera.aspect;
            var canvases=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
            var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();
            var scalers=canvases.Select(c=>c.GetComponent<CanvasScaler>()).ToArray();var scales=canvases.Select(c=>c.scaleFactor).ToArray();var scalerEnabled=scalers.Select(s=>s!=null&&s.enabled).ToArray();
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            try {
                camera.targetTexture=target;camera.aspect=(float)width/height;
                for(int i=0;i<canvases.Length;i++) {
                    var canvas=canvases[i];canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
                    if(scalers[i]!=null){scalers[i].enabled=false;if(scalers[i].uiScaleMode==CanvasScaler.ScaleMode.ScaleWithScreenSize)canvas.scaleFactor=Mathf.Sqrt(width/scalers[i].referenceResolution.x*height/scalers[i].referenceResolution.y);}
                }
                Canvas.ForceUpdateCanvases();
                foreach(var map in Object.FindObjectsByType<DeliveryMinimap>(FindObjectsSortMode.None))map.Refresh();
                foreach(var hud in Object.FindObjectsByType<Stage1HUD>(FindObjectsSortMode.None))hud.RefreshResponsiveLayout();
                foreach(var hud in Object.FindObjectsByType<CookAndRun.Cooking.BurgerAssemblyHud>(FindObjectsSortMode.None))hud.SendMessage("LateUpdate");
                Canvas.ForceUpdateCanvases();
                foreach(var view in Object.FindObjectsByType<TutorialDeliveryView>(FindObjectsSortMode.None))view.SendMessage("LateUpdate");
                foreach(var view in Object.FindObjectsByType<DeliveryFirstPersonPresentation>(FindObjectsSortMode.None))view.SendMessage("LateUpdate");
                foreach(var view in Object.FindObjectsByType<SchoolPaymentView>(FindObjectsSortMode.None))view.SendMessage("LateUpdate");
                foreach(var school in Object.FindObjectsByType<SchoolDeliveryController>(FindObjectsSortMode.None))if(school.Patrol!=null)school.SendMessage("UpdateTeacher");
                foreach(var light in Object.FindObjectsByType<SchoolApproachLight>(FindObjectsSortMode.None))light.SendMessage("RefreshLayout");
                foreach(var dialogue in Object.FindObjectsByType<SchoolTeacherDialogue>(FindObjectsSortMode.None))dialogue.SendMessage("RefreshLayout");
                // 해상도 변경 뒤 안내 카드도 실제 Canvas 크기로 재배치한 후 캡처한다.
                foreach(var guide in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    if(guide.GetType().Name=="GuidedKitchenTutorial" || guide.GetType().Name=="TutorialCookingLesson" || guide is Stage3RuleBriefing)guide.SendMessage("LateUpdate");
                foreach(var feedback in Object.FindObjectsByType<CookAndRun.Feedback.GameFeedback>(FindObjectsSortMode.None))feedback.RefreshLayout();
                foreach(var text in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))text.SetAllDirty();
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,image.EncodeToPNG());
            } finally {
                for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];canvases[i].scaleFactor=scales[i];if(scalers[i]!=null)scalers[i].enabled=scalerEnabled[i];}
                camera.targetTexture=oldTarget;camera.aspect=oldAspect;RenderTexture.active=oldActive;Object.DestroyImmediate(image);Object.DestroyImmediate(target);
            }
        }
    }
}
