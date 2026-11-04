using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace CookAndRun.Delivery.Editor
{
    /// <summary>튜토리얼 근접 구도만 저장한다. 기존 월드 맵/콜라이더, 원본 그림, 공통 및 STAGE1 표시는 보존한다.</summary>
    public static class DeliveryCloseupSetup
    {
        const string Folder="Assets/Sprites/Tutorial/Delivery/FirstPerson/Closeup/";
        static void Place(RectTransform r,Vector2 pos,Vector2 size) {r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=pos;r.sizeDelta=size;r.localScale=Vector3.one;}
        static Sprite Half(Sprite source,int side,int pose)
        {
            string path=Folder+"Arm"+side+"Pose"+pose+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(existing!=null)return existing;
            var rect=source.rect;rect.width*=.5f;rect.x+=rect.width*side;
            var sprite=Sprite.Create(source.texture,rect,new Vector2(.5f,0),100,0,SpriteMeshType.FullRect);sprite.name="Arm"+side+"Pose"+pose;AssetDatabase.CreateAsset(sprite,path);return sprite;
        }
        [MenuItem("CookAndRun/Delivery/Apply Cute Closeup")]
        public static void Build()
        {
            var arms=DeliveryFirstPersonCompletionSetup.ImportAtlas("player_short_cute_arms_v3.png",3,2,false,Folder);
            var bubble=DeliveryFirstPersonCompletionSetup.ImportAtlas("speech_body_without_tail_v3.png",1,1,false,Folder)[0];
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
            var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var p=c.firstPerson;if(p==null)throw new InvalidOperationException("튜토리얼 표시가 필요합니다.");
            if(p.composition.GetComponent<RectMask2D>()==null)p.composition.gameObject.AddComponent<RectMask2D>();
            string bubblePath=Folder+"RoundedSpeechBody.asset";var body=AssetDatabase.LoadAssetAtPath<Sprite>(bubblePath);
            if(body==null){body=Sprite.Create(bubble.texture,bubble.rect,Vector2.one*.5f,500,0,SpriteMeshType.FullRect,new Vector4(100,70,100,70));body.name="RoundedSpeechBody";AssetDatabase.CreateAsset(body,bubblePath);}
            p.noticeBubble.sprite=body;p.noticeBubble.type=Image.Type.Sliced;p.noticeBubble.preserveAspect=false;
            // 맵 원본의 닫힌 문은 그대로 있다. 예전 월드 개폐용 덧그림 그룹만 비활성화한다.
            if(c.entrance!=null)c.entrance.gameObject.SetActive(false);
            p.handFrames=arms;p.leftArmFrames=new Sprite[6];p.rightArmFrames=new Sprite[6];
            foreach(int pose in new[]{0,3,4,5}){p.leftArmFrames[pose]=Half(arms[pose],0,pose);p.rightArmFrames[pose]=Half(arms[pose],1,pose);}
            if(p.rightHand==null){var go=new GameObject("RightShortArm",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(p.armViewport,false);p.rightHand=go.GetComponent<Image>();p.rightHand.raycastTarget=false;p.rightHand.preserveAspect=true;}
            p.hands.sprite=arms[0];p.hands.raycastTarget=false;p.hands.preserveAspect=true;
            Place((RectTransform)p.composition.Find("PorchWall"),new Vector2(0,-130),new Vector2(2176,1224));
            Place((RectTransform)p.composition.Find("ForegroundFrame"),new Vector2(-120,-60),new Vector2(636,840)*(900f/840));
            Place((RectTransform)p.composition.Find("DarkDoorway"),new Vector2(-120,-125),new Vector2(386,752));
            var inside=p.composition.Find("DarkDoorway").GetComponent<Image>();inside.type=Image.Type.Simple;inside.preserveAspect=true;
            Place((RectTransform)p.npc.transform.parent,new Vector2(-120,-125),new Vector2(386,752));
            p.npcStanding=new Vector2(0,-343);p.npcPixelScale=2;p.doorHinge=new Vector2(-397,-501);p.doorPixelScale=752f/p.doorFrames[0].rect.height;
            p.envelopeSize=new Vector2(190,215);
            p.npc.sprite=p.npcFrames[0];p.npc.rectTransform.sizeDelta=p.npc.sprite.rect.size*p.npcPixelScale;p.npc.rectTransform.anchoredPosition=p.npcStanding;
            p.Close();p.returnButton.gameObject.SetActive(false);EditorUtility.SetDirty(c);EditorUtility.SetDirty(p);
            PrefabUtility.SaveAsPrefabAsset(p.gameObject,"Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab");
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("CUTE_CLOSEUP_SAVED");
        }
        /// <summary>검토 담당: 저장된 튜토리얼 씬만 연다. Play 진입이나 주문/가방 변경은 하지 않는다.</summary>
        public static void OpenForReview() => EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
    }
}
