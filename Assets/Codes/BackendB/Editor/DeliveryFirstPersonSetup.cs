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
    /// <summary>제공 원본을 해시로 재사용하고 튜토리얼 전용 프리팹/씬을 저장한다. 공통 프리팹/STAGE1은 수정하지 않는다.</summary>
    public static class DeliveryFirstPersonSetup
    {
        const string Source="C:/Users/김재우/Desktop/쿡앤런/에셋/배달 세부/";
        const string Target="Assets/Sprites/Tutorial/Delivery/FirstPerson/";
        static string Import(string source,int columns=1,int rows=1)
        {
            byte[] bytes=File.ReadAllBytes(Source+source);string hash=Hash(bytes);
            string existing=Directory.GetFiles("Assets","*.png",SearchOption.AllDirectories).FirstOrDefault(p=>Hash(File.ReadAllBytes(p))==hash);
            if(existing!=null && !existing.Replace('\\','/').StartsWith(Target))return existing.Replace('\\','/');
            Directory.CreateDirectory(Target);string path=Target+Path.GetFileName(source);if(existing==null)File.WriteAllBytes(path,bytes);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=columns*rows==1?SpriteImportMode.Single:SpriteImportMode.Multiple;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Point;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;
            importer.isReadable=true;importer.SaveAndReimport();
            importer=(TextureImporter)AssetImporter.GetAtPath(path);
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(columns*rows>1) {
                var factory=new SpriteDataProviderFactories();factory.Init();
                var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
                var old=provider.GetSpriteRects();var slices=new SpriteRect[columns*rows];
                for(int i=0;i<slices.Length;i++) {
                    // 같은 셀/피벗을 유지한다. 원본의 불투명 영역을 확인한 배치와 문 안쪽 클리핑을 사용한다.
                    string name="pose"+i;
                    slices[i]=new SpriteRect {name=name,spriteID=old.FirstOrDefault(r=>r.name==name)?.spriteID??GUID.Generate(),rect=new Rect((i%columns)*texture.width/columns,(rows-1-i/columns)*texture.height/rows,texture.width/columns,texture.height/rows),alignment=SpriteAlignment.Custom,pivot=new Vector2(.5f,.5f)};
                }
                provider.SetSpriteRects(slices);
                provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(slices.Select(s=>new SpriteNameFileIdPair(s.name,s.spriteID)));
                provider.Apply();
                importer.SaveAndReimport();
            }
            importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.isReadable=false;importer.SaveAndReimport();return path;
        }
        static string Hash(byte[] bytes) {using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes));}
        static Sprite[] Frames(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>int.Parse(new string(s.name.Where(char.IsDigit).ToArray()))).ToArray();
        static Image Image(string name,Transform parent,Sprite sprite,Vector2 position,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(parent,false);
            var im=go.GetComponent<Image>();im.sprite=sprite;im.preserveAspect=true;im.raycastTarget=false;
            im.rectTransform.anchoredPosition=position;im.rectTransform.sizeDelta=size;return im;
        }
        static void Refine(DeliveryFirstPersonPresentation p,Sprite bubble)
        {
            p.npc.rectTransform.sizeDelta=new Vector2(280,280);p.npc.rectTransform.anchoredPosition=new Vector2(0,-84);
            if(p.noticeBubble==null)p.noticeBubble=Image("CompletionSpeechBubble",p.composition,bubble,new Vector2(340,-135),new Vector2(520,200));
            p.noticeBubble.sprite=bubble;p.noticeBubble.transform.SetSiblingIndex(p.notice.transform.GetSiblingIndex());
            p.notice.rectTransform.anchoredPosition=new Vector2(340,-118);p.notice.rectTransform.sizeDelta=new Vector2(465,86);
            p.notice.fontSize=20;p.notice.resizeTextForBestFit=true;p.notice.resizeTextMinSize=12;p.notice.resizeTextMaxSize=20;
            p.noticeBubble.gameObject.SetActive(false);
        }
        [MenuItem("CookAndRun/Delivery/Apply Tutorial First Person")]
        public static void Build()
        {
            string wall=Import("Background/fp_porch_wall.png"),hands=Import("Hands/fp_delivery_hands_pose_sheet.png",3,2),npc=Import("NPC/tutorial_npc_front_sheet.png",3,4);
            string door=Import("Door/tutorial_door_opening_sheet.png",2,2),inside=Import("Door/tutorial_doorway_base.png"),frame=Import("Door/tutorial_doorframe_foreground.png");
            string envelope=Import("Props/delivery_envelope.png");
            string bubble=Import("UI/Reaction/ui_npc_speech_bubble.png");
            AssetDatabase.Refresh();
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
            var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var v=c.view;
            if(c.firstPerson!=null) {
                var saved=c.firstPerson;saved.npcFrames=Frames(npc);saved.handFrames=Frames(hands);saved.doorFrames=Frames(door);
                saved.npc.sprite=saved.npcFrames[0];saved.hands.sprite=saved.handFrames[0];
                Refine(saved,AssetDatabase.LoadAssetAtPath<Sprite>(bubble));
                PrefabUtility.SaveAsPrefabAsset(saved.gameObject,"Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab");
                EditorUtility.SetDirty(saved);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("FIRST_PERSON_REFRESHED");return;
            }
            var root=new GameObject("TutorialFirstPersonPresentation",typeof(RectTransform));root.transform.SetParent(v.transform,false);
            var p=root.AddComponent<DeliveryFirstPersonPresentation>();
            var rt=(RectTransform)root.transform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.sizeDelta=Vector2.zero;
            var overlay=Image("FirstPersonOverlay",root.transform,null,Vector2.zero,Vector2.zero);overlay.preserveAspect=false;overlay.color=Color.black;overlay.raycastTarget=true;
            overlay.rectTransform.anchorMin=Vector2.zero;overlay.rectTransform.anchorMax=Vector2.one;p.overlay=overlay.gameObject;
            p.composition=Image("Composition1280x720",overlay.transform,null,Vector2.zero,new Vector2(1280,720)).rectTransform;p.composition.GetComponent<Image>().color=Color.clear;
            Image("PorchWall",p.composition,AssetDatabase.LoadAssetAtPath<Sprite>(wall),Vector2.zero,new Vector2(1280,720));
            Image("DarkDoorway",p.composition,AssetDatabase.LoadAllAssetsAtPath(inside).OfType<Sprite>().First(),new Vector2(-130,0),new Vector2(442,600));
            var mask=Image("DoorwayNpcClip",p.composition,null,new Vector2(-130,5),new Vector2(221,430));mask.color=Color.clear;mask.gameObject.AddComponent<RectMask2D>();
            p.npcFrames=Frames(npc);p.npc=Image("Customer",mask.transform,p.npcFrames[0],new Vector2(0,-36),new Vector2(390,390));
            p.doorFrames=Frames(door);p.door=Image("HingedDoor",p.composition,p.doorFrames[0],Vector2.zero,Vector2.one);
            Image("ForegroundFrame",p.composition,AssetDatabase.LoadAllAssetsAtPath(frame).OfType<Sprite>().First(),new Vector2(-130,0),new Vector2(442,600));
            p.envelope=Image("SeparateEnvelope",p.composition,v.assetPack.envelope,Vector2.zero,new Vector2(160,180));
            p.handFrames=Frames(hands);p.hands=Image("PlayerHands",p.composition,p.handFrames[0],Vector2.zero,new Vector2(410,410));
            var text=new GameObject("SmallCompletionNotice",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));text.transform.SetParent(p.composition,false);
            p.notice=text.GetComponent<Text>();p.notice.font=v.title.font;p.notice.fontSize=20;p.notice.alignment=TextAnchor.MiddleCenter;p.notice.color=new Color(.18f,.07f,.03f);p.notice.raycastTarget=false;
            p.notice.rectTransform.anchoredPosition=new Vector2(350,-210);p.notice.rectTransform.sizeDelta=new Vector2(430,170);
            var returnImage=Image("ReturnToKitchen",root.transform,null,new Vector2(0,45),new Vector2(290,48));returnImage.rectTransform.anchorMin=returnImage.rectTransform.anchorMax=new Vector2(.5f,0);returnImage.color=new Color(1,.92f,.7f);returnImage.raycastTarget=true;
            p.returnButton=returnImage.gameObject.AddComponent<Button>();p.returnButton.targetGraphic=returnImage;
            var label=Object.Instantiate(p.notice,returnImage.transform);label.name="Label";label.rectTransform.anchoredPosition=Vector2.zero;label.rectTransform.sizeDelta=new Vector2(280,42);label.text="가게로 돌아가기";
            p.returnButton.gameObject.SetActive(false);
            Refine(p,AssetDatabase.LoadAssetAtPath<Sprite>(bubble));
            // 표시 루트를 다른 UI보다 앞에, 기존 가방/영수증/메뉴를 그 앞에 둔다.
            root.transform.SetAsFirstSibling();
            p.Close();c.firstPerson=p;v.firstPerson=p;
            Directory.CreateDirectory("Assets/Prefabs/Tutorial/Delivery");
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab");
            EditorUtility.SetDirty(c);EditorUtility.SetDirty(v);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("FIRST_PERSON_SAVED: tutorial scene and prefab; existing PNG GUIDs preserved");
        }
    }
}
