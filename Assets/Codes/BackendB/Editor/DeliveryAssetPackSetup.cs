using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace CookAndRun.Delivery.Editor
{
    /// <summary>제공 PNG를 원본 바이트 그대로 임포트하고 튜토리얼 씬/공통 프리팹에 편집 시점으로 연결한다.</summary>
    public static class DeliveryAssetPackSetup
    {
        [Serializable] class Manifest { public FileArt[] files; }
        [Serializable] class FileArt { public string path,sha256; public float ppu; public Slice[] slices; }
        [Serializable] class Slice { public string name; public float x,y,w,h,px,py; }
        const string Common="Assets/Sprites/Common/Delivery/";
        static TutorialDeliveryView v;
        static Font font;
        static readonly Color Ink=new Color(.20f,.09f,.04f);
        static Sprite Sprite(string name,string state="art") => AssetDatabase.LoadAllAssetsAtPath(PathFor(name)).OfType<Sprite>().Single(s=>s.name==state);
        static string PathFor(string name) => manifest.files.Single(f=>Path.GetFileNameWithoutExtension(f.path)==name).path;
        static Manifest manifest;
        static DeliveryAssetPack.ButtonArt Art(string name) => new DeliveryAssetPack.ButtonArt {normal=Sprite(name,"normal"),highlighted=Sprite(name,"highlighted"),pressed=Sprite(name,"pressed")};
        [MenuItem("CookAndRun/Delivery/Apply Provided Asset Pack")]
        public static void Build()
        {
            if(AssetDatabase.LoadAssetAtPath<DeliveryAssetPack>(Common+"DeliveryAssetPack.asset")!=null)
                throw new InvalidOperationException("이미 연결된 에셋 팩입니다. 중복 UI 생성을 막기 위해 다시 적용하지 않습니다.");
            manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText("Documentation/DeliveryAssetPack/manifest.json"));
            foreach(var f in manifest.files) {
                using(var sha=System.Security.Cryptography.SHA256.Create()) {
                    string hash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(f.path))).Replace("-","").ToLowerInvariant();
                    if(hash!=f.sha256) throw new InvalidOperationException("원본 PNG 변경 감지: "+f.path);
                }
                AssetDatabase.ImportAsset(f.path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(f.path);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
                importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.maxTextureSize=4096;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.spritePixelsPerUnit=f.ppu;
                #pragma warning disable 618
                importer.spritesheet=f.slices.Select(s=>new SpriteMetaData {name=s.name,rect=new Rect(s.x,s.y,s.w,s.h),alignment=9,pivot=new Vector2(s.px,s.py)}).ToArray();
                #pragma warning restore 618
                importer.SaveAndReimport();
            }
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
            var c=Object.FindFirstObjectByType<TutorialDeliveryController>();v=c.view;font=v.title.font;
            var pack=AssetDatabase.LoadAssetAtPath<DeliveryAssetPack>(Common+"DeliveryAssetPack.asset");
            if(pack==null) {pack=ScriptableObject.CreateInstance<DeliveryAssetPack>();AssetDatabase.CreateAsset(pack,Common+"DeliveryAssetPack.asset");}
            pack.knock=Art("ui_action_knock_1_states");pack.bell=Art("ui_action_bell_2_states");
            pack.doorstepInside=Art("ui_action_leave_at_door_3_states");pack.hand=Art("ui_action_hand_over_1_states");pack.doorstepOutside=Art("ui_action_leave_at_door_2_states");
            pack.prompt=Art("ui_prompt_f_interact_states");pack.receipt=Art("ui_receipt_button_states");pack.listItem=Art("ui_receipt_list_item_states");pack.back=Art("ui_receipt_back_button_states");pack.close=Art("ui_receipt_close_button_states");
            pack.review=Art("ui_delivery_review_button_states");pack.confirm=Art("ui_delivery_confirm_button_states");pack.reselect=Art("ui_delivery_reselect_button_states");
            pack.details=Art("ui_delivery_details_button_states");pack.reaction=Art("ui_delivery_reaction_button_states");pack.returning=Art("ui_delivery_return_button_states");
            pack.listPanel=Sprite("ui_receipt_list_panel");pack.receiptPanel=Sprite("ui_receipt_detail_panel");pack.bagPanel=Sprite("ui_delivery_bag_panel");pack.bag=Sprite("delivery_bag_empty");pack.envelope=Sprite("delivery_envelope");
            pack.selection=Sprite("ui_selected_slot_frame");pack.check=Sprite("ui_selection_check");pack.contentsPanel=Sprite("ui_envelope_contents_panel");pack.confirmPanel=Sprite("ui_delivery_confirm_panel");pack.resultPanel=Sprite("ui_delivery_result_panel");
            v.assetPack=pack;EditorUtility.SetDirty(pack);
            v.art.foods[0]=pack.envelope;v.art.selection=pack.selection;EditorUtility.SetDirty(v.art);
            ConfigureMenu(pack);
            ConfigureReceipt(pack);
            ConfigureProcess(pack);
            ConfigureEntrance(c);
            v.Hide();v.receiptPanel.SetActive(false);v.speech.gameObject.SetActive(false);
            EditorUtility.SetDirty(c);EditorUtility.SetDirty(v);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            var copy=Object.Instantiate(v.gameObject);copy.name="DeliveryPresentation";
            var map=copy.GetComponentInChildren<DeliveryMinimap>(true);if(map!=null)Object.DestroyImmediate(map.gameObject);
            copy.GetComponent<TutorialDeliveryView>().minimapHud=null;
            PrefabUtility.SaveAsPrefabAsset(copy,"Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab");Object.DestroyImmediate(copy);
            AssetDatabase.SaveAssets();RefineSaved();Debug.Log("DELIVERY_ASSET_PACK_READY: 30 originals, saved scene + shared prefab");
        }
        static void ConfigureMenu(DeliveryAssetPack p)
        {
            Place((RectTransform)v.actionArea.transform,0,0,340,278);
            for(int i=0;i<v.actionButtons.Length;i++) {
                var b=v.actionButtons[i];Place((RectTransform)b.transform,0,i==1?88:i==2?-64:12,330,66);
                (i==0?p.bell:i==1?p.knock:i==2?p.doorstepInside:p.hand).Apply(b);
                foreach(Transform child in b.transform) child.gameObject.SetActive(false);
            }
            Skin(v.menuClose,p.close);Place((RectTransform)v.menuClose.transform,139,-126,30,30);
            v.prompt.GetComponent<Image>().sprite=p.prompt.normal;v.prompt.GetComponent<Image>().preserveAspect=true;
            foreach(Transform child in v.prompt.transform)child.gameObject.SetActive(false);
            Place((RectTransform)v.prompt.transform,0,0,340,64);
        }
        static void ConfigureReceipt(DeliveryAssetPack p)
        {
            Skin(v.receiptButton,p.receipt);Place((RectTransform)v.receiptButton.transform,18,-16,215,62);
            foreach(Transform child in v.receiptButton.transform) child.gameObject.SetActive(false);
            var badge=v.receiptOrderBadge.rectTransform;badge.SetParent(v.receiptButton.transform,false);badge.gameObject.SetActive(true);Place(badge,99,16,25,24);TextStyle(v.receiptOrderBadge,18);
            var root=(RectTransform)v.receiptPanel.transform;root.sizeDelta=new Vector2(470,740);
            SetImage(v.receiptPanel.GetComponent<Image>(),p.listPanel,true);
            Place(v.receiptImage.rectTransform,0,18,430,658);SetImage(v.receiptImage,p.receiptPanel,true);
            Place(v.receiptCount.rectTransform,0,224,385,40);TextStyle(v.receiptCount,20);
            Skin(v.receiptEntry,p.listItem);v.receiptEntryLabel.gameObject.SetActive(true);Place((RectTransform)v.receiptEntry.transform,0,145,400,66);Place(v.receiptEntryLabel.rectTransform,5,0,290,48);TextStyle(v.receiptEntryLabel,18);
            Skin(v.receiptBack,p.back);Place((RectTransform)v.receiptBack.transform,-75,-328,255,48);
            Skin(v.receiptClose,p.close);Place((RectTransform)v.receiptClose.transform,206,312,36,36);
            var r=v.receipt;Place(r.orderNumber.rectTransform,92,221,205,35);TextStyle(r.orderNumber,17);
            r.destination=Label("DeliveryDestination",v.receiptImage.transform,92,181,205,35,17);
            Place(r.foodNames.rectTransform,-110,-20,155,110);TextStyle(r.foodNames,18);r.foodNames.alignment=TextAnchor.UpperLeft;
            Place(r.quantities.rectTransform,166,-20,58,110);TextStyle(r.quantities,18);r.quantities.alignment=TextAnchor.UpperCenter;
            r.options=Label("RecipeOptions",v.receiptImage.transform,0,-95,360,80,16);r.options.alignment=TextAnchor.UpperLeft;
            Place(r.total.rectTransform,126,-161,148,35);TextStyle(r.total,18);
            foreach(var t in new[]{r.unitPrices,r.linePrices,r.payment,r.tax,r.taxable})t.gameObject.SetActive(false);
            Place((RectTransform)r.requestScroll.transform,0,-282,380,54);
            var vp=r.requestScroll.viewport;if(vp!=r.requestScroll.transform) {vp.anchorMin=Vector2.zero;vp.anchorMax=Vector2.one;vp.offsetMin=Vector2.zero;vp.offsetMax=Vector2.zero;}
            var requestBackground=r.requestScroll.GetComponent<Image>();if(requestBackground!=null)requestBackground.color=Color.clear;
            TextStyle(r.requestText,17);r.requestText.alignment=TextAnchor.UpperLeft;
            r.blur.output.gameObject.SetActive(false);r.hint.gameObject.SetActive(false);
        }
        static void ConfigureProcess(DeliveryAssetPack p)
        {
            Place((RectTransform)v.window.transform,0,0,380,450);SetImage(v.window.GetComponent<Image>(),p.bagPanel,true);
            Place(v.title.rectTransform,0,128,315,42);TextStyle(v.title,25);
            Place((RectTransform)v.close.transform,150,154,30,30);Skin(v.close,p.close);
            Place((RectTransform)v.bagArea.transform,0,10,340,300);Place(v.bagImage.rectTransform,0,0,340,293);SetImage(v.bagImage,p.bag,false);
            for(int i=0;i<v.slots.Length;i++) {
                var slot=v.slots[i];Place((RectTransform)slot.transform,i<3?(i-1)*82:(i==3?-58:58),i<3?-4:-80,64,70);
                if(slot.icon.transform!=slot.transform)Place(slot.icon.rectTransform,0,0,58,64);SetImage(slot.icon,p.envelope,false);
                slot.button.targetGraphic.raycastTarget=true;
                Place(slot.selection.rectTransform,0,0,69,73);SetImage(slot.selection,p.selection,false);
                slot.label.gameObject.SetActive(true);Place(slot.label.rectTransform,0,40,85,26);TextStyle(slot.label,14);
                slot.selectedCheck=Image("SelectedCheck",slot.transform,p.check);Place(slot.selectedCheck.rectTransform,27,25,22,22);slot.selectedCheck.enabled=false;
            }
            Place(v.count.rectTransform,0,-127,305,28);TextStyle(v.count,17);
            Place(v.message.rectTransform,0,-102,300,45);TextStyle(v.message,17);
            Place((RectTransform)v.previousPage.transform,-135,-80,44,28);Place((RectTransform)v.nextPage.transform,135,-80,44,28);
            Place((RectTransform)v.resultDetails.transform,0,-110,285,48);Skin(v.resultDetails,p.details);
            Place(v.selectedBagIcon.rectTransform,124,-45,45,52);SetImage(v.selectedBagIcon,p.envelope,false);
            Place((RectTransform)v.resultScroll.transform,0,20,300,150);Place(v.body.rectTransform,0,0,295,150);TextStyle(v.body,18);
            v.confirmationDestination=Label("ConfirmedDestination",v.window.transform,0,70,290,50,18);
            v.confirmationBag=Label("ConfirmedEnvelope",v.window.transform,v.confirmationContentsPosition.x,v.confirmationContentsPosition.y,246,44,18);
            v.confirmationPlan=Label("ConfirmedActions",v.window.transform,0,-140,288,40,17);
            Place(v.customerPortrait.rectTransform,0,22,100,125);
            SetImage(v.tooltip.GetComponent<Image>(),p.contentsPanel,true);v.tooltip.GetComponent<Image>().raycastTarget=true;
            Place(v.contentsTitle.rectTransform,0,125,200,24);TextStyle(v.contentsTitle,16);
            Place((RectTransform)v.contents.transform,0,-32,225,250);
            Place(v.contents.burgerLabel.rectTransform,0,-2,120,25);TextStyle(v.contents.burgerLabel,14);
            Place((RectTransform)v.contents.burgerPrevious.transform,-86,-2,27,25);Place((RectTransform)v.contents.burgerNext.transform,86,-2,27,25);
            var vp=v.contents.scroll.viewport;vp.anchorMin=vp.anchorMax=new Vector2(.5f,.5f);Place(vp,0,-52,215,82);
            v.contents.content.anchorMin=v.contents.content.anchorMax=v.contents.content.pivot=new Vector2(.5f,1);v.contents.content.anchoredPosition=Vector2.zero;
            var layout=v.contents.content.GetComponent<VerticalLayoutGroup>();if(layout!=null)layout.enabled=false;
            v.contents.rowHeight=28;
            foreach(var row in v.contents.rows)ConfigureRow(row);
            var foodViewport=Image("FoodsViewport",v.tooltip.transform,null).rectTransform;Place(foodViewport,0,53,215,84);foodViewport.GetComponent<Image>().color=Color.clear;foodViewport.GetComponent<Image>().raycastTarget=true;foodViewport.gameObject.AddComponent<RectMask2D>();
            var foodContent=new GameObject("FoodsContent",typeof(RectTransform)).GetComponent<RectTransform>();foodContent.SetParent(foodViewport,false);foodContent.anchorMin=foodContent.anchorMax=foodContent.pivot=new Vector2(.5f,1);foodContent.anchoredPosition=Vector2.zero;foodContent.sizeDelta=new Vector2(215,90);
            v.contents.foodContent=foodContent;v.contents.foodRows=new DeliveryItemList.Row[v.contents.rows.Length];
            for(int i=0;i<v.contents.foodRows.Length;i++) {var root=new GameObject("FoodRow"+i,typeof(RectTransform));root.transform.SetParent(foodContent,false);var row=new DeliveryItemList.Row {root=root,icon=Image("Icon",root.transform,null),label=Label("Name",root.transform,0,0,100,28,15),quantity=Label("Count",root.transform,0,0,35,28,15)};ConfigureRow(row);v.contents.foodRows[i]=row;}
            var fs=foodViewport.gameObject.AddComponent<ScrollRect>();fs.viewport=foodViewport;fs.content=foodContent;fs.horizontal=false;fs.movementType=ScrollRect.MovementType.Clamped;
            Place((RectTransform)v.contents.previous.transform,-70,-125,60,25);Place((RectTransform)v.contents.next.transform,70,-125,60,25);Place(v.contents.pageLabel.rectTransform,0,-125,65,24);TextStyle(v.contents.pageLabel,13);
        }
        static void ConfigureRow(DeliveryItemList.Row row)
        {
            var r=(RectTransform)row.root.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,1);r.sizeDelta=new Vector2(210,28);
            Place(row.icon.rectTransform,-89,-14,24,24);Place(row.label.rectTransform,-27,-14,95,28);TextStyle(row.label,15);
            Place(row.quantity.rectTransform,49,-14,37,28);TextStyle(row.quantity,15);
            if(row.status!=null)Place(row.status.rectTransform,88,-14,20,20);
        }
        static void ConfigureEntrance(TutorialDeliveryController c)
        {
            if(c.entrance!=null) throw new InvalidOperationException("문 연출은 이미 연결되어 있습니다. 기존 정렬을 확인한 뒤 수정하세요.");
            var root=new GameObject("TutorialEntrance");root.transform.SetParent(c.transform,false);
            float floor=c.customerArrival.position.y+c.customer.GetComponent<DeliveryCharacterPresentation>().footOffset;
            root.transform.position=new Vector3(c.doorstep.position.x,floor-.025f,0);
            var ep=root.AddComponent<TutorialEntrancePresentation>();c.entrance=ep;
            int order=c.npcRenderer.sortingOrder;ep.insideOrder=order;ep.outsideOrder=order+4;
            var inside=Renderer("DoorwayInside",root.transform,Sprite("tutorial_doorway_base"),order-1,c.npcRenderer.sortingLayerID);Size(inside,1.42f);
            var front=Renderer("DoorframeForeground",root.transform,Sprite("tutorial_doorframe_foreground"),order+2,c.npcRenderer.sortingLayerID);Size(front,1.45f);
            ep.door=Renderer("OpeningDoor",root.transform,Sprite("tutorial_door_opening_sheet","door0"),order+1,c.npcRenderer.sortingLayerID);
            ep.door.transform.localPosition=new Vector3(-.36f,.22f,0);ep.doorHeight=1.10f;Size(ep.door,ep.doorHeight);
            ep.doorFrames=Enumerable.Range(0,4).Select(i=>Sprite("tutorial_door_opening_sheet","door"+i)).ToArray();
            ep.walkFrames=Enumerable.Range(0,4).Select(i=>Sprite("tutorial_npc_exit_walk_sheet","walk"+i)).ToArray();
            ep.insidePoint=new GameObject("NpcInsidePoint").transform;ep.insidePoint.SetParent(root.transform,false);ep.insidePoint.position=new Vector3(c.doorstep.position.x,c.customerArrival.position.y+.10f,0);
        }
        public static void RefineSaved()
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
            var c=Object.FindFirstObjectByType<TutorialDeliveryController>();v=c.view;
            Place(v.confirmationDestination.rectTransform,0,70,290,50);
            Place(v.confirmationBag.rectTransform,v.confirmationContentsPosition.x,v.confirmationContentsPosition.y,246,44);
            Place(v.confirmationPlan.rectTransform,0,-140,288,40);
            Place(v.selectedBagIcon.rectTransform,124,-45,45,52);
            var food=v.tooltip.transform.Find("FoodsViewport").GetComponent<Image>();food.color=Color.clear;food.raycastTarget=true;
            v.contents.foodContent.anchoredPosition=Vector2.zero;
            Place(v.contentsTitle.rectTransform,0,125,200,24);
            Place(v.contents.burgerLabel.rectTransform,0,-2,120,25);
            Place((RectTransform)v.contents.burgerPrevious.transform,-86,-2,27,25);Place((RectTransform)v.contents.burgerNext.transform,86,-2,27,25);
            Place(v.contents.scroll.viewport,0,-52,215,82);
            foreach(var row in v.contents.foodRows) {Place(row.icon.rectTransform,-89,-12,20,20);Place(row.label.rectTransform,-27,-12,95,24);Place(row.quantity.rectTransform,49,-12,37,24);}
            for(int i=0;i<v.slots.Length;i++) {var slot=v.slots[i];slot.button.targetGraphic.raycastTarget=true;Place((RectTransform)slot.transform,i<3?(i-1)*82:(i==3?-58:58),i<3?-4:-80,64,70);slot.label.gameObject.SetActive(true);}
            Place(food.rectTransform,0,53,215,84);
            Place(v.receipt.foodNames.rectTransform,-110,-20,155,110);Place(v.receipt.quantities.rectTransform,166,-20,58,110);Place(v.receipt.options.rectTransform,0,-95,360,80);
            var rs=v.receipt.requestScroll;Place((RectTransform)rs.transform,0,-282,380,54);
            ((RectTransform)rs.transform).anchorMin=((RectTransform)rs.transform).anchorMax=new Vector2(.5f,.5f);((RectTransform)rs.transform).pivot=new Vector2(.5f,.5f);
            Place((RectTransform)rs.transform,0,-282,380,54);
            if(rs.GetComponent<Image>() is Image requestBackground)requestBackground.color=Color.clear;
            c.data.destinationDisplayName="튜토리얼 주택";c.data.customerDisplayName="주문 고객";EditorUtility.SetDirty(c.data);
            var ep=c.entrance;Size(ep.transform.Find("DoorwayInside").GetComponent<SpriteRenderer>(),1.42f);Size(ep.transform.Find("DoorframeForeground").GetComponent<SpriteRenderer>(),1.45f);
            ep.doorHeight=1.10f;ep.door.transform.localPosition=new Vector3(-.36f,.22f,0);Size(ep.door,ep.doorHeight);
            ep.insidePoint.position=new Vector3(c.doorstep.position.x,c.customerArrival.position.y+.10f,0);
            EditorUtility.SetDirty(ep);
            EditorUtility.SetDirty(v);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            var copy=Object.Instantiate(v.gameObject);copy.name="DeliveryPresentation";
            var map=copy.GetComponentInChildren<DeliveryMinimap>(true);if(map!=null)Object.DestroyImmediate(map.gameObject);
            copy.GetComponent<TutorialDeliveryView>().minimapHud=null;
            PrefabUtility.SaveAsPrefabAsset(copy,"Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab");Object.DestroyImmediate(copy);AssetDatabase.SaveAssets();
        }
        static SpriteRenderer Renderer(string name,Transform parent,Sprite sprite,int order,int layer) {var g=new GameObject(name,typeof(SpriteRenderer));g.transform.SetParent(parent,false);var r=g.GetComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;r.sortingLayerID=layer;return r;}
        static void Size(SpriteRenderer r,float height) {r.transform.localScale=Vector3.one*(height/r.sprite.bounds.size.y);}
        static void Place(RectTransform r,float x,float y,float w,float h) {r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
        static void SetImage(Image i,Sprite s,bool raycast) {i.sprite=s;i.type=UnityEngine.UI.Image.Type.Simple;i.preserveAspect=true;i.color=Color.white;i.raycastTarget=raycast;}
        static void TextStyle(Text t,int size) {t.font=font;t.fontSize=size;t.color=Ink;t.raycastTarget=false;t.resizeTextForBestFit=false;var o=t.GetComponent<Outline>();if(o!=null)o.enabled=false;}
        static void Skin(Button b,DeliveryAssetPack.ButtonArt art) {art.Apply(b);foreach(Transform child in b.transform)child.gameObject.SetActive(false);}
        static Text Label(string name,Transform parent,float x,float y,float w,float h,int size) {var g=new GameObject(name,typeof(RectTransform),typeof(Text));g.transform.SetParent(parent,false);var t=g.GetComponent<Text>();Place(t.rectTransform,x,y,w,h);t.alignment=TextAnchor.MiddleCenter;TextStyle(t,size);return t;}
        static Image Image(string name,Transform parent,Sprite sprite) {var g=new GameObject(name,typeof(RectTransform),typeof(Image));g.transform.SetParent(parent,false);var i=g.GetComponent<Image>();SetImage(i,sprite,false);return i;}
    }
}
