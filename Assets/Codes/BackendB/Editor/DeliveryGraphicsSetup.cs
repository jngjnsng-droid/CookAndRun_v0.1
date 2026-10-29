using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace CookAndRun.Delivery.Editor
{
    /// <summary>주방/공용 에셋을 변경하지 않는 배달 전용 스타일 연결. 원본 Sprite GUID·물리 루트를 유지한다.</summary>
    public static class DeliveryGraphicsSetup
    {
        const string Folder="Assets/Sprites/Tutorial/StyleAligned";
        const string Atlas=Folder+"/tutorial_npc_kitchen_style.png";
        const string Generated="C:/Users/김재우/.codex/generated_images/01a18600-8f35-7ea3-9897-0beb235e0824/exec-a585ce46-af6e-4e46-abb8-a6d230650e75.png";
        [MenuItem("CookAndRun/Delivery/Align Character Presentation")]
        public static void Build()
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
            var c=Object.FindFirstObjectByType<TutorialDeliveryController>();
            if(c.customer.GetComponent<DeliveryCharacterPresentation>()!=null) throw new InvalidOperationException("현재 표시 연결을 보존합니다. 재적용하려면 기존 스타일 연결을 먼저 검토하세요.");
            var before=DeliveryGraphicsAudit.Describe(c.npcRenderer.sprite,c.npcRenderer);
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Sprites/Tutorial","StyleAligned");
            if(!File.Exists(Atlas))File.Copy(Generated,Atlas);
            AssetDatabase.ImportAsset(Atlas,ImportAssetOptions.ForceSynchronousImport);
            var t=new Texture2D(2,2);ImageConversion.LoadImage(t,File.ReadAllBytes(Atlas));
            // 생성 시안의 실제 알파 행 간격을 확인한다. 단순 4등분으로 신발/증기 프레임을 자르지 않는다.
            var rows=Rows(t);if(rows.Count!=4)throw new InvalidOperationException("NPC 시트의 독립 행 4개를 확인하세요: "+rows.Count);
            var cuts=new List<SpriteMetaData>();int baselineHeight=0;
            for(int row=0;row<4;row++)for(int col=0;col<4;col++) {
                int top=row==0?t.height:(rows[row-1].x+rows[row].y)/2;
                int bottom=row==3?0:(rows[row].x+rows[row+1].y)/2;
                int left=col*t.width/4,right=(col+1)*t.width/4;
                var rect=new Rect(left,bottom,right-left,top-bottom);var alpha=DeliveryGraphicsAudit.Alpha(t,rect);
                if(row==0&&col==0)baselineHeight=alpha.height;
                // 불투명 발바닥 행을 피벗으로 지정해 상태가 바뀌어도 같은 월드 접지점에 선다.
                var pivot=new Vector2((FeetCenter(t,alpha)-rect.x)/rect.width,(alpha.yMin-rect.y)/rect.height);
                cuts.Add(new SpriteMetaData {name=row<2?"NpcIdle"+(row*4+col):row==2?"NpcHappy"+col:"NpcAngry"+col,rect=rect,pivot=pivot,alignment=9});
                Debug.Log("STYLE_NPC_CUT "+cuts.Last().name+" "+rect+" alpha="+alpha+" pivot="+pivot);
            }
            var importer=(TextureImporter)AssetImporter.GetAtPath(Atlas);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.maxTextureSize=2048;
            importer.spritePixelsPerUnit=baselineHeight*.1f/before.opaqueWorldHeight;
            #pragma warning disable 618
            importer.spritesheet=cuts.ToArray();
            #pragma warning restore 618
            importer.SaveAndReimport();Object.DestroyImmediate(t);
            var sprites=AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>().ToDictionary(s=>s.name);
            var idle=Enumerable.Range(0,8).Select(i=>sprites["NpcIdle"+i]).ToArray();
            foreach(var clip in c.npcAnimator.runtimeAnimatorController.animationClips)
                foreach(var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip)) {
                    var keys=AnimationUtility.GetObjectReferenceCurve(clip,binding);
                    // 이전 대기/눈 깜빡임 타이밍을 그대로 보존하고 그림만 같은 의미의 프레임으로 연결한다.
                    int[] mapping={0,1,2,3,2,4,5,6,7,0};
                    for(int i=0;i<keys.Length;i++)keys[i].value=idle[mapping[Mathf.Min(i,mapping.Length-1)]];
                    AnimationUtility.SetObjectReferenceCurve(clip,binding,keys);EditorUtility.SetDirty(clip);
                }
            c.npcRenderer.sprite=idle[0];c.happyFrames=Enumerable.Range(0,4).Select(i=>sprites["NpcHappy"+i]).ToArray();c.angryFrames=Enumerable.Range(0,4).Select(i=>sprites["NpcAngry"+i]).ToArray();
            Present(c.player.GetComponent<SpriteRenderer>(),c.player.lossyScale.y,0);
            Present(c.npcRenderer,.1f,before.footWorldY-c.customer.position.y);
            c.view.customerPortrait.sprite=c.happyFrames[0];
            var prefab="Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab";var contents=PrefabUtility.LoadPrefabContents(prefab);
            try {contents.GetComponent<TutorialDeliveryView>().customerPortrait.sprite=c.happyFrames[0];PrefabUtility.SaveAsPrefabAsset(contents,prefab);}
            finally {PrefabUtility.UnloadPrefabContents(contents);}
            EditorUtility.SetDirty(c);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("DELIVERY_GRAPHICS_SAVED: player uniform visual scale="+c.player.lossyScale.y+", NPC PPU="+importer.spritePixelsPerUnit+", physical roots unchanged");
        }
        public static void Finish()
        {
            var t=new Texture2D(2,2);ImageConversion.LoadImage(t,File.ReadAllBytes(Atlas));var importer=(TextureImporter)AssetImporter.GetAtPath(Atlas);
            #pragma warning disable 618
            var cuts=importer.spritesheet;
            for(int i=0;i<cuts.Length;i++) {
                var alpha=DeliveryGraphicsAudit.Alpha(t,cuts[i].rect);float feet=FeetCenter(t,alpha);
                // 원화는 그대로 두고 공통 크기의 투명 여백만 제외한다. UI 초상도 반응마다 같은 배율을 갖는다.
                var r=new Rect(Mathf.Floor(feet)-140,alpha.yMin-2,280,280);
                if(r.xMin<0||r.yMin<0||r.xMax>t.width||r.yMax>t.height||r.xMin>alpha.xMin||r.xMax<alpha.xMax||r.yMax<alpha.yMax)throw new InvalidOperationException("NPC 그림을 자르지 않는 공통 Rect를 확인하세요: "+cuts[i].name);
                cuts[i].rect=r;cuts[i].pivot=new Vector2((feet-r.x)/r.width,(alpha.yMin-r.y)/r.height);cuts[i].alignment=9;
            }
            importer.spritesheet=cuts;
            #pragma warning restore 618
            importer.SaveAndReimport();Object.DestroyImmediate(t);
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");var c=Object.FindFirstObjectByType<TutorialDeliveryController>();
            c.view.customerPortrait.rectTransform.sizeDelta=new Vector2(138,138);EditorUtility.SetDirty(c.view.customerPortrait.rectTransform);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            var path="Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab";var contents=PrefabUtility.LoadPrefabContents(path);
            try {contents.GetComponent<TutorialDeliveryView>().customerPortrait.rectTransform.sizeDelta=new Vector2(138,138);PrefabUtility.SaveAsPrefabAsset(contents,path);}
            finally {PrefabUtility.UnloadPrefabContents(contents);}
            AssetDatabase.SaveAssets();DeliveryGraphicsAudit.After();
        }
        static float FeetCenter(Texture2D t,RectInt alpha)
        {
            int xmin=t.width,xmax=-1;
            for(int y=alpha.yMin;y<alpha.yMin+Mathf.Max(2,alpha.height/10);y++)for(int x=alpha.xMin;x<alpha.xMax;x++)if(t.GetPixel(x,y).a>=.5f){xmin=Mathf.Min(xmin,x);xmax=Mathf.Max(xmax,x);}
            return (xmin+xmax+1)*.5f;
        }
        static void Present(SpriteRenderer source,float scale,float footOffset)
        {
            var go=new GameObject("CharacterVisual",typeof(SpriteRenderer));go.transform.SetParent(source.transform,false);
            var presentation=source.gameObject.AddComponent<DeliveryCharacterPresentation>();presentation.source=source;presentation.display=go.GetComponent<SpriteRenderer>();presentation.uniformWorldScale=scale;presentation.footOffset=footOffset;presentation.RefreshPresentation();
        }
        static List<Vector2Int> Rows(Texture2D t)
        {
            var result=new List<Vector2Int>();int start=-1,last=-1;
            for(int y=0;y<t.height;y++) {
                int count=0;for(int x=0;x<t.width;x++)if(t.GetPixel(x,y).a>.5f)count++;
                if(count>=10) {if(start<0)start=y;last=y;}
                else if(start>=0&&y-last>4) {result.Add(new Vector2Int(start,last+1));start=-1;}
            }
            if(start>=0)result.Add(new Vector2Int(start,last+1));result.Reverse();return result;
        }
    }
}
