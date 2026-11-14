using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace CookAndRun.Delivery.Editor {
    public static class Stage1PresentationSetup {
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
