using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace CookAndRun.Delivery.Editor {
    public static class Stage1PresentationSetup {
        /// <summary>프론트 편집 연결: 기존 배달 BGM을 두 Stage1 배달 씬에 한 소스만 반복 재생하도록 저장한다. 게임 상태는 변경하지 않는다.</summary>
        public static void ConnectDeliveryMusic()
        {
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sprites/Audio/BGM/DeliveryBGM.mp3");
            if(clip==null)throw new System.InvalidOperationException("기존 배달 BGM 누락");
            foreach(var name in new[]{"Stage1_Delivery","Stage1_Delivery_Practice"}) {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
                var go=GameObject.Find("BGMPlayer");
                if(go==null)go=new GameObject("BGMPlayer");
                var source=go.GetComponent<AudioSource>();if(source==null)source=go.AddComponent<AudioSource>();
                source.clip=clip;source.playOnAwake=true;source.loop=true;source.spatialBlend=0;source.volume=.2f;
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
        }
        /// <summary>편집 도구 담당 호출. 기존 튜토리얼의 지도 UI를 아파트 지도/주인공/주문에 연결하고 두 Stage1 씬에 저장한다.</summary>
        public static void ConnectMinimap()
        {
            foreach(var name in new[]{"Stage1_Delivery","Stage1_Delivery_Practice"}) {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
                var controller=Object.FindFirstObjectByType<Stage1DeliveryController>();
                var minimap=Object.FindFirstObjectByType<DeliveryMinimap>();
                if(minimap==null) {
                    var tutorial=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity",OpenSceneMode.Additive);
                    DeliveryMinimap template=null;
                    foreach(var root in tutorial.GetRootGameObjects()) {
                        template=root.GetComponentInChildren<DeliveryMinimap>(true);
                        if(template!=null)break;
                    }
                    minimap=Object.Instantiate(template,controller.view.transform,false);
                    minimap.name="Stage1Minimap";
                    minimap.gameObject.SetActive(false);
                    EditorSceneManager.CloseScene(tutorial,true);
                }
                minimap.delivery=null;minimap.apartment=controller;
                minimap.mapSource=Object.FindFirstObjectByType<Stage1CameraFollow>().map;
                minimap.player=controller.player;minimap.destination=controller.doors[0];
                minimap.canvas=controller.view.GetComponent<Canvas>();minimap.deliveryWindow=null;
                minimap.mapDisplaySize=new Vector2(220,73);
                minimap.panel.sizeDelta=new Vector2(236,134);
                minimap.panel.anchorMin=minimap.panel.anchorMax=minimap.panel.pivot=Vector2.one;
                minimap.panel.anchoredPosition=new Vector2(-16,-16);
                var inset=(RectTransform)minimap.panel.Find("CreamInset");inset.sizeDelta=new Vector2(228,126);
                inset.Find("Title").gameObject.SetActive(false);
                minimap.mapImage.rectTransform.anchoredPosition=new Vector2(0,16);
                var playerLegend=inset.Find("PlayerLegend").GetComponent<Text>();
                playerLegend.rectTransform.anchoredPosition=new Vector2(-65,-47);playerLegend.fontSize=14;
                minimap.destinationLegend.rectTransform.anchoredPosition=new Vector2(48,-47);
                minimap.destinationLegend.rectTransform.sizeDelta=new Vector2(124,28);minimap.destinationLegend.fontSize=14;
                controller.view.minimapHud=minimap.panel;
                DeliveryReadableStyle.FramePanel(minimap.panel.gameObject);minimap.gameObject.SetActive(true);minimap.Refresh();
                EditorUtility.SetDirty(controller.view);PrefabUtility.RecordPrefabInstancePropertyModifications(controller.view);
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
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
            p.SelectStage1Customer(0);p.Close();return p;
        }
        public static void Connect() {
            var art=AssetDatabase.LoadAssetAtPath<Stage1DeliveryArt>("Assets/Sprites/stage1/DeliveryInteractionV1/Stage1DeliveryArt.asset");
            foreach(var name in new[]{"Stage1_Delivery","Stage1_Delivery_Practice"}) {
                string path="Assets/Scenes/"+name+".unity";
                if(!System.IO.File.Exists(path))continue;
                var scene=EditorSceneManager.OpenScene(path);
                var controller=Object.FindFirstObjectByType<Stage1DeliveryController>();
                art=AssetDatabase.LoadAssetAtPath<Stage1DeliveryArt>("Assets/Sprites/stage1/DeliveryInteractionV1/Stage1DeliveryArt.asset");
                if(controller.firstPerson==null)controller.firstPerson=BuildPresentation(controller.view,art);
                controller.view.firstPerson=controller.firstPerson;
                EditorUtility.SetDirty(controller);EditorUtility.SetDirty(controller.view);
                PrefabUtility.RecordPrefabInstancePropertyModifications(controller.view);
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
        }
    }
}
