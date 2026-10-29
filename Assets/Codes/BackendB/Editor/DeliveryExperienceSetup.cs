using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery.Editor
{
    /// <summary>기존 배달 전용 UI만 편집하여 저장. 실행 시 UI를 생성하지 않는다.</summary>
    public static class DeliveryExperienceSetup
    {
        static TutorialDeliveryView v;
        static Font font;
        const string Common = "Assets/Sprites/Common/Delivery";
        static void Folder(string path) { if (!AssetDatabase.IsValidFolder(path)) { var i=path.LastIndexOf('/'); Folder(path.Substring(0,i)); AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1)); } }
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
            var c = Object.FindFirstObjectByType<TutorialDeliveryController>(); v = c.view;
            Folder(Common); Folder("Assets/Fonts/Common"); Folder("Assets/Prefabs/Common/Delivery");
            foreach (var name in new[]{"delivery_receipt.png","delivery_bag.png","delivery_food_icons.png","delivery_action_icons.png","delivery_ui.png","DeliveryArtwork.asset","RequestBlur.mat"}) {
                string source="Assets/Sprites/Tutorial/Delivery/"+name;
                if (AssetDatabase.LoadMainAssetAtPath(source)!=null) { string error=AssetDatabase.MoveAsset(source,Common+"/"+name); if(error!="") throw new System.Exception(error); }
            }
            font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Common/neodgm.ttf");
            if(font==null) throw new System.Exception("한글 픽셀 글꼴 누락");
            var importer=(TrueTypeFontImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(font)); importer.fontTextureCase=FontTextureCase.Dynamic; importer.fontRenderingMode=FontRenderingMode.Smooth; importer.SaveAndReimport();
            var style=AssetDatabase.LoadAssetAtPath<DeliveryTextStyle>(Common+"/DeliveryTextStyle.asset");
            if(style==null) { style=ScriptableObject.CreateInstance<DeliveryTextStyle>(); AssetDatabase.CreateAsset(style,Common+"/DeliveryTextStyle.asset"); } style.font=font;
            if(v.receiptPanel!=null) { Refine(c,style); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Debug.Log("DOOR_DELIVERY_SAVED"); return; }
            var canvas=v.transform;
            var minimap=Object.FindFirstObjectByType<DeliveryMinimap>(); minimap.deliveryWindow=null;
            var anchor=new GameObject("DeliveryInteractionAnchor"); anchor.transform.SetParent(c.transform,false); anchor.transform.position=c.customer.position+Vector3.up*.8f; c.interactionAnchor=anchor.transform;
            v.window.GetComponent<RectTransform>().sizeDelta=new Vector2(650,390);
            v.window.GetComponent<Image>().raycastTarget=false;
            Place(v.title.rectTransform,0,160,580,42); Place(v.body.rectTransform,0,100,590,80); v.body.alignment=TextAnchor.UpperLeft;
            Place(v.message.rectTransform,0,-95,590,50); Place(v.count.rectTransform,-220,-112,180,30);
            Place((RectTransform)v.primary.transform,140,-157,290,58); Place((RectTransform)v.secondary.transform,-170,-157,240,58);
            Place((RectTransform)v.close.transform,292,160,42,42);
            Place((RectTransform)v.bagArea.transform,-145,10,335,223);
            for(int i=0;i<v.slots.Length;i++) { var slot=v.slots[i]; Place((RectTransform)slot.transform,i<3?(i-1)*65:(i==3?-48:48),i<3?4:-58,48,57); Place(slot.label.rectTransform,0,31,80,22); slot.label.fontSize=14; Place(slot.selection.rectTransform,0,2,57,69); }
            Place((RectTransform)v.actionArea.transform,175,0,270,180);
            for(int i=0;i<4;i++) {
                var b=v.actionButtons[i]; Place((RectTransform)b.transform,i%2==0?-65:65,i<2?46:-43,124,84);
                Place((RectTransform)b.transform.Find("ActionIcon"),0,10,60,60);
                Place(v.actionLabels[i].rectTransform,0,-31,123,24); v.actionLabels[i].text=new[]{"벨","노크","문 앞","직접 전달"}[i];
                Place(v.actionSelections[i].rectTransform,0,0,124,84);
            }
            Place((RectTransform)v.previousPage.transform,-260,-90,75,32); Place((RectTransform)v.nextPage.transform,-55,-90,75,32);
            Place(v.selectedBagIcon.rectTransform,260,110,40,40);
            v.tooltip.transform.SetParent(canvas,false); var tr=(RectTransform)v.tooltip.transform; tr.anchorMin=tr.anchorMax=tr.pivot=Vector2.one; Place(tr,-16,-225,245,390);
            var bg=v.tooltip.GetComponent<Image>(); bg.raycastTarget=true; v.tooltip.AddComponent<DeliveryContentsHover>().view=v;
            Place(v.contentsTitle.rectTransform,0,166,220,32);
            Place((RectTransform)v.contents.transform,0,-5,225,315);
            var viewport=v.contents.scroll.viewport; Place(viewport,0,4,220,265);
            viewport.anchorMin=new Vector2(0,0); viewport.anchorMax=new Vector2(1,1); viewport.sizeDelta=new Vector2(-18,-55); viewport.anchoredPosition=new Vector2(0,-5);
            viewport.GetComponent<Image>().raycastTarget=true;
            foreach(var row in v.contents.rows) {
                Place((RectTransform)row.root.transform,0,((RectTransform)row.root.transform).anchoredPosition.y,220,46);
                Place(row.icon.rectTransform,-88,0,30,30); Place(row.label.rectTransform,-26,0,89,42);
                row.quantity=Label("Quantity",row.root.transform,48,0,46,40,"",18);
                row.status=Image("Presence",row.root.transform,87,0,26,26,v.art.Food("success"));
            }
            v.contents.burgerLabel=Label("BurgerTab",v.contents.transform,0,145,130,26,"",16);
            v.contents.burgerPrevious=Button("PreviousBurger",v.contents.transform,-86,145,34,28,"<");
            v.contents.burgerNext=Button("NextBurger",v.contents.transform,86,145,34,28,">");
            Place((RectTransform)v.contents.previous.transform,-68,-145,68,28); Place((RectTransform)v.contents.next.transform,68,-145,68,28); Place(v.contents.pageLabel.rectTransform,0,-145,60,28);
            v.receiptPanel=Image("ReceiptBrowser",canvas,0,0,470,710,v.art.confirmation).gameObject;
            var rr=(RectTransform)v.receiptPanel.transform; rr.anchorMin=rr.anchorMax=rr.pivot=new Vector2(0,1); rr.anchoredPosition=new Vector2(16,-90);
            // ブ러 전용 카메라도 UI와 함께 보관하여 공통 프리팹의 외부 씬 참조를 없앤다.
            v.receipt.blur.requestCamera.transform.SetParent(canvas,true);
            v.receiptImage.transform.SetParent(v.receiptPanel.transform,false); Place(v.receiptImage.rectTransform,0,0,430,574);
            v.receipt.hint.transform.SetParent(v.receiptPanel.transform,false); Place(v.receipt.hint.rectTransform,0,-298,430,42);
            v.receiptCount=Label("ReceiptCount",v.receiptPanel.transform,0,318,340,36,"영수증",22);
            v.receiptList=Image("OrderList",v.receiptPanel.transform,0,0,430,570,null).gameObject; v.receiptList.GetComponent<Image>().color=Color.clear;
            v.receiptEntry=Button("OrderEntry",v.receiptList.transform,0,205,410,70,""); v.receiptEntryLabel=v.receiptEntry.GetComponentInChildren<Text>();
            v.receiptBack=Button("BackToOrders",v.receiptPanel.transform,-140,-328,145,38,"목록");
            v.receiptClose=Button("CloseReceipts",v.receiptPanel.transform,145,-328,145,38,"닫기");
            var top=(RectTransform)v.receiptButton.transform; top.sizeDelta=new Vector2(190,60); var text=v.receiptButton.GetComponentInChildren<Text>(); Place(text.rectTransform,20,0,120,52);
            Image("ReceiptIcon",v.receiptButton.transform,-60,0,35,44,v.art.receipt);
            v.handoffIcon=Image("HandoffBag",canvas,0,0,52,62,v.art.Food("bag")); v.handoffIcon.raycastTarget=false; v.handoffIcon.gameObject.SetActive(false);
            v.speech=Image("CustomerSpeech",canvas,0,0,330,80,v.art.tooltip).rectTransform;
            v.speechText=Label("Response",v.speech,0,0,300,64,"",20); v.speech.gameObject.SetActive(false);
            v.skip=Button("SkipHandoff",canvas,0,-100,160,42,"연출 넘기기"); v.skip.gameObject.SetActive(false);
            v.resultDetails=Button("ResultDetails",v.window.transform,0,-45,220,42,"상세 결과"); v.resultDetails.gameObject.SetActive(false);
            foreach(var t in v.GetComponentsInChildren<Text>(true)) {
                bool heading=t==v.title; bool button=t.GetComponentInParent<Button>()!=null;
                int oldSize=t.fontSize; style.Apply(t,heading,button,t.name=="Quantity");
                if(t.transform.IsChildOf(v.receiptImage.transform)||t.transform.IsChildOf(v.tooltip.transform)||t.transform.IsChildOf(v.bagArea.transform)||t.transform.IsChildOf(v.actionArea.transform)) t.fontSize=Mathf.Min(oldSize,20);
                if(heading||button) { var outline=t.GetComponent<Outline>()??t.gameObject.AddComponent<Outline>(); outline.effectColor=style.ink; outline.effectDistance=new Vector2(1,-1); }
            }
            foreach(var t in minimap.GetComponentsInChildren<Text>(true)) t.font=font;
            c.data.responses=new System.Collections.Generic.List<TutorialDeliveryData.ResponseRule> {
                new TutorialDeliveryData.ResponseRule{reasonContains="양파: 1개 추가",response="양파는 빼달라고 했는데…"},
                new TutorialDeliveryData.ResponseRule{reasonContains="벨 누르기 금지",response="벨은 누르지 말아 달라고 했잖아요."}
            };
            v.window.SetActive(false); v.tooltip.SetActive(false); v.receiptPanel.SetActive(false);
            Refine(c,style);
            EditorUtility.SetDirty(c.data); EditorUtility.SetDirty(style);
            // 공통 표현 UI만 복제해 저장. 고객/주문/월드 참조는 Bind 시 전달한다.
            var copy=Object.Instantiate(v.gameObject); copy.name="DeliveryPresentation";
            var map=copy.GetComponentInChildren<DeliveryMinimap>(true); if(map!=null) Object.DestroyImmediate(map.gameObject);
            var cv=copy.GetComponent<TutorialDeliveryView>();
            copy.GetComponent<Canvas>().sortingOrder=30;
            PrefabUtility.SaveAsPrefabAsset(copy,"Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab"); Object.DestroyImmediate(copy);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            Debug.Log("DELIVERY_EXPERIENCE_SAVED");
        }
        static Transform Point(string name, Transform parent, Vector3 position) { var g=new GameObject(name); g.transform.SetParent(parent,false);g.transform.position=position;return g.transform; }
        static void Refine(TutorialDeliveryController c, DeliveryTextStyle style)
        {
            if(c.doorstep==null) c.doorstep=Point("DoorstepInteraction",c.transform,c.customer.position+Vector3.right*.65f);
            if(c.customerArrival==null) c.customerArrival=Point("CustomerArrival",c.transform,c.customer.position);
            if(c.interactionAnchor==null) c.interactionAnchor=Point("HandDeliveryPoint",c.transform,c.customer.position+Vector3.up*.5f);
            c.emergenceDelay=.6f; c.fadeSeconds=.35f;
            var minimap=Object.FindFirstObjectByType<DeliveryMinimap>(); minimap.deliveryWindow=null; minimap.destination=c.doorstep;
            var canvas=v.transform;
            Place((RectTransform)v.window.transform,0,0,380,390);
            Place(v.title.rectTransform,0,145,315,60); v.title.fontSize=28;
            Place((RectTransform)v.close.transform,155,155,36,36);
            Place((RectTransform)v.bagArea.transform,0,0,335,223);
            Place(v.count.rectTransform,0,-112,270,30);
            Place((RectTransform)v.primary.transform,85,-156,174,56); Place((RectTransform)v.secondary.transform,-95,-156,155,56);
            Place(v.message.rectTransform,0,-90,330,44);
            Place((RectTransform)v.previousPage.transform,-110,-90,75,30); Place((RectTransform)v.nextPage.transform,110,-90,75,30);
            Place(v.selectedBagIcon.rectTransform,134,92,40,40);
            v.actionArea.transform.SetParent(canvas,false); Place((RectTransform)v.actionArea.transform,0,0,260,262);
            v.actionArea.GetComponent<Image>().raycastTarget=true;
            for(int i=0;i<4;i++) {
                var b=v.actionButtons[i]; var background=b.GetComponent<Image>(); background.color=Color.white; background.sprite=v.art.button; background.type=UnityEngine.UI.Image.Type.Sliced; background.raycastTarget=true; b.targetGraphic=background;
                float y=i==0||i==3?65:i==1?0:-65;
                Place((RectTransform)b.transform,0,y,230,58);
                var icon=b.transform.Find("ActionIcon").GetComponent<Image>(); Place(icon.rectTransform,-78,0,44,44); icon.sprite=v.art.actions[i];icon.type=UnityEngine.UI.Image.Type.Simple;icon.preserveAspect=true;icon.raycastTarget=false;
                Place(v.actionLabels[i].rectTransform,22,0,160,50); v.actionLabels[i].text=new[]{"벨 누르기","노크하기","문 앞에 두기","직접 전달"}[i];
                Place(v.actionSelections[i].rectTransform,0,0,230,58); v.actionSelections[i].enabled=false;
            }
            if(v.talkButton==null) {
                v.talkButton=Button("TalkToCustomer",v.actionArea.transform,0,0,230,58,"말 걸기");
                Image("TalkIcon",v.talkButton.transform,-78,0,38,38,v.art.receipt);
                Place(v.talkButton.GetComponentInChildren<Text>().rectTransform,22,0,160,50);
                v.menuClose=Button("CloseInteractionMenu",v.actionArea.transform,111,111,26,26,"X");
                v.menuStatus=Label("InteractionStatus",v.actionArea.transform,-8,108,205,26,"현관",16);
            }
            if(v.customerPortrait==null) { v.customerPortrait=Image("CustomerPortrait",v.window.transform,0,30,96,135,c.happyFrames[0]); v.customerPortrait.type=UnityEngine.UI.Image.Type.Simple; v.customerPortrait.preserveAspect=true; }
            v.customerPortrait.gameObject.SetActive(false);
            Place((RectTransform)v.prompt.transform,0,0,340,88); var p=v.prompt.GetComponentInChildren<Text>(true); p.text="를 눌러 상호작용";Place(p.rectTransform,40,0,245,60);p.fontSize=20;
            Place((RectTransform)v.resultDetails.transform,0,-70,215,38);
            if(v.resultScroll==null) {
                var viewport=Image("ResultViewport",v.window.transform,0,20,324,145,null);viewport.color=new Color(1,.98f,.9f,0);viewport.raycastTarget=true; viewport.gameObject.AddComponent<RectMask2D>();
                v.body.transform.SetParent(viewport.transform,false);v.body.rectTransform.anchorMin=v.body.rectTransform.anchorMax=v.body.rectTransform.pivot=new Vector2(.5f,1);Place(v.body.rectTransform,0,0,310,145);
                v.body.alignment=TextAnchor.UpperLeft;
                v.resultScroll=viewport.gameObject.AddComponent<ScrollRect>();v.resultScroll.viewport=viewport.rectTransform;v.resultScroll.content=v.body.rectTransform;v.resultScroll.horizontal=false;v.resultScroll.movementType=ScrollRect.MovementType.Clamped;
            }
            Place((RectTransform)v.receiptPanel.transform,16,-90,470,740);
            v.receiptPanel.GetComponent<Image>().raycastTarget=true;
            Place(v.receiptImage.rectTransform,0,18,430,574); Place(v.receipt.hint.rectTransform,0,-285,410,40);v.receipt.hint.fontSize=16;
            Place(v.receiptCount.rectTransform,0,310,410,28); Place((RectTransform)v.receiptBack.transform,-132,-334,155,40);Place((RectTransform)v.receiptClose.transform,132,-334,155,40);
            Place(v.contentsTitle.rectTransform,0,151,212,45);v.contentsTitle.fontSize=18;
            Place(v.contents.burgerLabel.rectTransform,0,120,130,25);Place((RectTransform)v.contents.burgerPrevious.transform,-86,120,32,26);Place((RectTransform)v.contents.burgerNext.transform,86,120,32,26);
            v.contents.scroll.viewport.sizeDelta=new Vector2(-18,-84);v.contents.scroll.viewport.anchoredPosition=new Vector2(0,-19);
            foreach(var text in v.GetComponentsInChildren<Text>(true)) {
                text.font=font; text.lineSpacing=1.15f;
                bool button=text.GetComponentInParent<Button>()!=null;
                if(button) {
                    text.color=style.cream;
                    var outline=text.GetComponent<Outline>()??text.gameObject.AddComponent<Outline>();outline.effectColor=style.ink;outline.effectDistance=new Vector2(1,-1);
                    if(text.transform.IsChildOf(v.actionArea.transform)) text.fontSize=20;
                }
            }
            v.body.fontSize=20;v.primaryLabel.fontSize=22;v.secondaryLabel.fontSize=22;
            v.window.SetActive(false);v.actionArea.SetActive(false);v.receiptPanel.SetActive(false);v.tooltip.SetActive(false);v.speech.gameObject.SetActive(false);
            EditorUtility.SetDirty(c); EditorUtility.SetDirty(v); EditorUtility.SetDirty(style);
            // UI만 저장. 월드 고객/현관/주문은 실행 시 Bind로 전달한다.
            var copy=Object.Instantiate(v.gameObject); copy.name="DeliveryPresentation";
            var map=copy.GetComponentInChildren<DeliveryMinimap>(true);if(map!=null)Object.DestroyImmediate(map.gameObject);
            PrefabUtility.SaveAsPrefabAsset(copy,"Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab");Object.DestroyImmediate(copy);
        }
        static void Place(RectTransform r,float x,float y,float w,float h) { r.anchoredPosition=new Vector2(x,y); r.sizeDelta=new Vector2(w,h); }
        static Image Image(string n,Transform p,float x,float y,float w,float h,Sprite s) { var g=new GameObject(n,typeof(RectTransform),typeof(Image)); g.transform.SetParent(p,false); var i=g.GetComponent<Image>(); i.sprite=s; i.type=s==null?UnityEngine.UI.Image.Type.Simple:UnityEngine.UI.Image.Type.Sliced; i.raycastTarget=false; Place(i.rectTransform,x,y,w,h); return i; }
        static Text Label(string n,Transform p,float x,float y,float w,float h,string value,int size) { var g=new GameObject(n,typeof(RectTransform),typeof(Text)); g.transform.SetParent(p,false); var t=g.GetComponent<Text>(); t.font=font;t.fontSize=size;t.text=value;t.color=new Color(.22f,.14f,.08f);t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;Place(t.rectTransform,x,y,w,h);return t; }
        static Button Button(string n,Transform p,float x,float y,float w,float h,string value) { var i=Image(n,p,x,y,w,h,v.art.button);i.raycastTarget=true;var b=i.gameObject.AddComponent<Button>();b.targetGraphic=i;Label("Label",i.transform,0,0,w-12,h-4,value,20);return b; }
    }
}
