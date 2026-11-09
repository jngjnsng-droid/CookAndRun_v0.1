using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace CookAndRun.Delivery.Editor
{
    /// <summary>기존 원화 재사용. 물리 루트/카메라/배경/UI 배율은 보존하고 표시만 보정한다.</summary>
    public static class DeliveryVisualConsistencySetup
    {
        const string PackPath="Assets/Sprites/Tutorial/Delivery/AnimationPackV3/DeliveryAnimationPack.asset";
        const string BagPath="Assets/Sprites/Tutorial/Delivery/AnimationPackV3/NpcEnvelope.asset";
        static Sprite[] Frames(Animator animator)=>animator.runtimeAnimatorController.animationClips
            .SelectMany(c=>AnimationUtility.GetObjectReferenceCurveBindings(c).SelectMany(b=>AnimationUtility.GetObjectReferenceCurve(c,b)))
            .Select(k=>k.value).OfType<Sprite>().Distinct().ToArray();
        static Rect LocalAlpha(Sprite s)
        {
            var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(s.texture)));
            var b=DeliveryGraphicsAudit.Alpha(t,s.rect);Object.DestroyImmediate(t);
            return new Rect(b.x-s.rect.x,b.y-s.rect.y,b.width,b.height);
        }
        public static void Inspect()
        {
            Directory.CreateDirectory("Library/VisualConsistency");
            var p=AssetDatabase.LoadAssetAtPath<DeliveryAnimationAssetPack>(PackPath);
            var s=p.npc[4];var b=p.npcBagPixels;var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(s.texture)));
            var crop=new Texture2D((int)b.width,(int)b.height);crop.SetPixels(t.GetPixels((int)(s.rect.x+b.x),(int)(s.rect.y+b.y),(int)b.width,(int)b.height));crop.Apply();
            File.WriteAllBytes("Library/VisualConsistency/NpcBagCrop.png",crop.EncodeToPNG());Object.DestroyImmediate(crop);Object.DestroyImmediate(t);
            foreach(string path in new[]{"Assets/Scenes/Kitchen.unity","Assets/Scenes/Tutorial_delivery.unity","Assets/Scenes/Stage1_Delivery.unity"})
            {
                EditorSceneManager.OpenScene(path);var player=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(m=>m.GetType().Name=="PlayerMovement");
                var sr=player.GetComponent<SpriteRenderer>();var v=player.GetComponent<DeliveryCharacterPresentation>();
                foreach(var frame in Frames(player.GetComponent<Animator>()))
                {
                    var a=LocalAlpha(frame);float scale=v==null?sr.transform.lossyScale.y:v.uniformWorldScale;
                    Debug.Log($"VISUAL_BEFORE {path} {frame.name} alpha={a} PPU={frame.pixelsPerUnit} scale={scale} camera={Camera.main.orthographicSize} screenHeight={a.height/frame.pixelsPerUnit*scale/(2*Camera.main.orthographicSize)}");
                }
            }
        }
        public static void Build()
        {
            Directory.CreateDirectory("Library/VisualConsistency");var report=new StringBuilder();
            var pack=AssetDatabase.LoadAssetAtPath<DeliveryAnimationAssetPack>(PackPath);
            var received=pack.npc[4];var bag=pack.npcBagPixels;
            var envelope=AssetDatabase.LoadAssetAtPath<Sprite>(BagPath);
            {
                // 수령 원화에서 소품을 분리한다. 라벨/접힘/종이 픽셀을 그대로 복사하고,
                // 손가락에 가린 양옆 하단만 같은 봉투의 바로 위 가장자리 픽셀로 이어 준다.
                var source=new Texture2D(2,2);source.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(received.texture)));
                var pixels=source.GetPixels((int)(received.rect.x+bag.x),(int)(received.rect.y+bag.y),(int)bag.width,(int)bag.height);
                int w=(int)bag.width,h=(int)bag.height;
                var clean=(Color[])pixels.Clone();
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                {
                    int left=Mathf.RoundToInt(Mathf.Lerp(12,6,y/(float)(h-1)));
                    int right=Mathf.RoundToInt(Mathf.Lerp(65,60,y/(float)(h-1)));
                    if(x<left||x>right){clean[y*w+x]=Color.clear;continue;}
                    if(y<30 && (x<16||x>54))
                    {
                        int edge=x<16?x-left:right-x;
                        int srcX=x<16?Mathf.RoundToInt(Mathf.Lerp(12,3,30f/(h-1)))+edge:Mathf.RoundToInt(Mathf.Lerp(65,60,30f/(h-1)))-edge;
                        clean[y*w+x]=pixels[30*w+Mathf.Clamp(srcX,0,w-1)];
                    }
                    if(y<2)clean[y*w+x]=pixels[y*w+Mathf.Clamp(x,18,51)];
                    if(clean[y*w+x].g>clean[y*w+x].r*1.05f)clean[y*w+x]=Color.clear;
                }
                const string texturePath="Assets/Sprites/Tutorial/Delivery/AnimationPackV3/NpcEnvelopePixels.asset";
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if(texture==null)
                {
                    texture=new Texture2D(w,h,TextureFormat.RGBA32,false){name="NpcEnvelopePixels",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                    AssetDatabase.CreateAsset(texture,texturePath);
                }
                texture.SetPixels(clean);texture.Apply();EditorUtility.SetDirty(texture);
                Object.DestroyImmediate(source);
                if(envelope==null)
                {
                    envelope=Sprite.Create(texture,new Rect(0,0,w,h),Vector2.one*.5f,received.pixelsPerUnit,0,SpriteMeshType.FullRect);
                    envelope.name="NpcEnvelope";AssetDatabase.CreateAsset(envelope,BagPath);
                }
                File.WriteAllBytes("Library/VisualConsistency/NpcEnvelope.png",texture.EncodeToPNG());
            }
            pack.envelope=envelope;pack.envelopeOpaquePixels=new Rect(Vector2.zero,bag.size);EditorUtility.SetDirty(pack);
            EditorSceneManager.OpenScene("Assets/Scenes/Kitchen.unity");
            var kitchen=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(m=>m.GetType().Name=="PlayerMovement").GetComponent<SpriteRenderer>();
            float fraction=LocalAlpha(kitchen.sprite).height/kitchen.sprite.pixelsPerUnit*kitchen.transform.lossyScale.y/(2*Camera.main.orthographicSize);
            report.AppendLine($"Kitchen reference: screen height fraction={fraction:F6}; PPU={kitchen.sprite.pixelsPerUnit}; ortho={Camera.main.orthographicSize}");
            foreach(string path in new[]{"Assets/Scenes/Tutorial_delivery.unity","Assets/Scenes/Stage1_Delivery.unity","Assets/Scenes/Stage1_Delivery_Practice.unity"})
            {
                var scene=EditorSceneManager.OpenScene(path);var player=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(m=>m.GetType().Name=="PlayerMovement");
                if(player==null)continue;
                Calibrate(player.gameObject,fraction,Camera.main.orthographicSize,report);
                // 본편의 기존 공통 전달 아이콘도 같은 NPC 봉투 Sprite를 사용한다.
                foreach(var view in Object.FindObjectsByType<TutorialDeliveryView>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                {view.handoffIcon.sprite=envelope;view.handoffIcon.type=UnityEngine.UI.Image.Type.Simple;view.handoffIcon.preserveAspect=true;EditorUtility.SetDirty(view.handoffIcon);}
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            var root=PrefabUtility.LoadPrefabContents("Assets/Prefabs/Stage1/Stage1Player.prefab");
            try {Calibrate(root,fraction,3,report);PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/Stage1/Stage1Player.prefab");}
            finally {PrefabUtility.UnloadPrefabContents(root);}
            const string viewPath="Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab";
            var viewRoot=PrefabUtility.LoadPrefabContents(viewPath);
            try
            {
                var view=viewRoot.GetComponent<TutorialDeliveryView>();view.handoffIcon.sprite=envelope;view.handoffIcon.type=UnityEngine.UI.Image.Type.Simple;view.handoffIcon.preserveAspect=true;
                PrefabUtility.SaveAsPrefabAsset(viewRoot,viewPath);
            }
            finally {PrefabUtility.UnloadPrefabContents(viewRoot);}
            AssetDatabase.SaveAssets();File.WriteAllText("Library/VisualConsistency/CharacterCalibration.txt",report.ToString());
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);Debug.Log("VISUAL_CONSISTENCY_SAVED\n"+report);
        }
        static void Calibrate(GameObject player,float fraction,float ortho,StringBuilder report)
        {
            var visual=player.GetComponent<DeliveryCharacterPresentation>();
            if(visual==null)throw new InvalidOperationException("기존 CharacterVisual 연결이 필요합니다: "+player.name);
            var frames=Frames(player.GetComponent<Animator>());visual.calibratedFrames=frames;
            visual.calibratedScales=new float[frames.Length];visual.calibratedFeet=new float[frames.Length];
            var collider=player.GetComponent<BoxCollider2D>();
            float foot=(collider.offset.y-collider.size.y*.5f)*player.transform.lossyScale.y;
            float height=fraction*ortho*2;
            for(int i=0;i<frames.Length;i++)
            {
                var s=frames[i];var a=LocalAlpha(s);float scale=height*s.pixelsPerUnit/a.height;
                visual.calibratedScales[i]=scale;visual.calibratedFeet[i]=foot-(a.yMin-s.pivot.y)/s.pixelsPerUnit*scale;
                report.AppendLine($"{player.scene.path}/{player.name} {s.name}: alpha={a} PPU={s.pixelsPerUnit:F4} uniformScale={scale:F6} height={height:F6} foot={foot:F6}");
            }
            visual.uniformWorldScale=visual.calibratedScales[0];visual.RefreshPresentation();EditorUtility.SetDirty(visual);
        }
    }
}
