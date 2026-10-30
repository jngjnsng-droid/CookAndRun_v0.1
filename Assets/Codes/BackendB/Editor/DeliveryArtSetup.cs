using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery.Editor
{
    /// <summary>튜토리얼 전용 에셋 분할과 저장된 UI 연결. 기존 맵/Player/대기 Sprite의 Importer는 수정하지 않는다.</summary>
    public static class DeliveryArtSetup
    {
        const string Folder = "Assets/Sprites/Tutorial/Delivery/";
        static Font font;
        static DeliveryArtAssets art;
        static readonly Color Ink = new Color(.2f, .13f, .06f);
        struct Cut
        {
            public string name; public Rect rect; public Vector2 pivot; public Vector4 border;
            public Cut(string name, Rect rect, Vector4 border = default) { this.name = name; this.rect = rect; this.border = border; pivot = Vector2.one * .5f; }
        }
        static Texture2D Read(string path)
        {
            var texture = new Texture2D(2, 2); ImageConversion.LoadImage(texture, System.IO.File.ReadAllBytes(path)); return texture;
        }
        // 시각적으로 확인한 부품 사이 빈 구역을 기준으로 후보 창을 지정한 뒤 실제 알파 경계를 측정한다.
        static Rect Trim(Texture2D image, Rect window)
        {
            int left = image.width, right = -1, bottom = image.height, top = -1;
            var pixels = image.GetPixels32();
            for (int y = (int)window.yMin; y < (int)window.yMax; y++) for (int x = (int)window.xMin; x < (int)window.xMax; x++)
                if (pixels[y * image.width + x].a >= 64) { left = Math.Min(left, x); right = Math.Max(right, x); bottom = Math.Min(bottom, y); top = Math.Max(top, y); }
            if (right < left) throw new InvalidOperationException("빈 Sprite 후보 영역 " + window);
            left = Math.Max((int)window.xMin, left - 3); right = Math.Min((int)window.xMax - 1, right + 3);
            bottom = Math.Max((int)window.yMin, bottom - 3); top = Math.Min((int)window.yMax - 1, top + 3);
            return UnityEngine.Rect.MinMaxRect(left, bottom, right + 1, top + 1);
        }
        static Cut TopCut(Texture2D image, string name, int x, int y, int width, int height, bool sliced = false)
        { return new Cut(name, Trim(image, new Rect(x, image.height - y - height, width, height)), sliced ? new Vector4(40, 30, 40, 30) : Vector4.zero); }
        static Sprite[] Import(string name, Texture2D source, IEnumerable<Cut> cuts, float ppu = 100)
        {
            var path = Folder + name + ".png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = ppu;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
            importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 4096;
            var array = cuts.ToArray();
#pragma warning disable 618
            importer.spritesheet = array.Select(c => new SpriteMetaData { name = c.name, rect = c.rect, alignment = (int)SpriteAlignment.Custom, pivot = c.pivot, border = c.border }).ToArray();
#pragma warning restore 618
            importer.SaveAndReimport();
            var loaded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            foreach (var cut in array) Debug.Log("ART_SLICE " + name + "/" + cut.name + " " + cut.rect + " pivot=" + cut.pivot);
            UnityEngine.Object.DestroyImmediate(source);
            return array.Select(c => loaded.Single(s => s.name == c.name)).ToArray();
        }
        static void ImportArt(TutorialDeliveryController controller)
        {
            var receipt = Read(Folder + "delivery_receipt.png"); var bag = Read(Folder + "delivery_bag.png");
            art.receipt = Import("delivery_receipt", receipt, new[] { new Cut("Receipt", new Rect(0, 0, receipt.width, receipt.height)) })[0];
            art.bag = Import("delivery_bag", bag, new[] { new Cut("Bag", new Rect(0, 0, bag.width, bag.height)) })[0];
            var foods = Read(Folder + "delivery_food_icons.png");
            string[] ids = { "bag", "burger", "cola", "fries", "bun", "patty", "cheese", "lettuce", "tomato", "onion", "success", "failure" };
            int[] columns = { 0, 380, 755, 1095, 1448 }; int[] rows = { 0, 452, 770, 1086 };
            var foodCuts = new List<Cut>();
            for (int row = 0; row < 3; row++) for (int col = 0; col < 4; col++)
                foodCuts.Add(TopCut(foods, ids[row * 4 + col], columns[col], rows[row], columns[col + 1] - columns[col], rows[row + 1] - rows[row]));
            art.foods = Import("delivery_food_icons", foods, foodCuts);
            var actions = Read(Folder + "delivery_action_icons.png");
            art.actions = Import("delivery_action_icons", actions, new[] {
                TopCut(actions,"Bell",280,55,480,455), TopCut(actions,"Knock",780,55,470,455),
                TopCut(actions,"Door",280,520,480,455), TopCut(actions,"Hand",780,520,470,455) });
            var ui = Read(Folder + "delivery_ui.png");
            var parts = Import("delivery_ui", ui, new[] {
                TopCut(ui,"Tooltip",20,60,680,230,true), TopCut(ui,"Confirmation",715,60,680,230,true),
                TopCut(ui,"Result",20,325,680,230,true), TopCut(ui,"Button",720,325,675,230,true),
                TopCut(ui,"Highlighted",20,585,680,230,true), TopCut(ui,"Pressed",720,585,675,230,true),
                TopCut(ui,"Prompt",20,840,710,240), TopCut(ui,"Close",745,845,205,225), TopCut(ui,"Selection",950,845,445,225,true) });
            art.tooltip=parts[0]; art.confirmation=parts[1]; art.result=parts[2]; art.button=parts[3]; art.highlightedButton=parts[4]; art.pressedButton=parts[5];
            art.prompt=parts[6]; art.close=parts[7]; art.selection=parts[8];
            var idle = controller.npcRenderer.sprite;
            var idleTexture = Read(AssetDatabase.GetAssetPath(idle.texture));
            var idleBounds = Trim(idleTexture, idle.rect);
            float footLocalY = (idleBounds.yMin + 3 - idle.rect.yMin - idle.pivot.y) / idle.pixelsPerUnit;
            float footLocalX = FootCenter(idleTexture, idleBounds) - idle.rect.xMin - idle.pivot.x;
            var reactions = Read(Folder + "tutorial_npc_reactions.png");
            int[] xs = { 0, 450, 900, 1335, 1774 }; int[] ys = { 0, 460, 887 };
            var reactionCuts = new List<Cut>(); float reactionPPU = idle.pixelsPerUnit;
            for (int row = 0; row < 2; row++) for (int col = 0; col < 4; col++)
            {
                var cut = TopCut(reactions, (row == 0 ? "Happy" : "Angry") + col, xs[col], ys[row], xs[col + 1] - xs[col], ys[row + 1] - ys[row]);
                if (row == 0 && col == 0) reactionPPU *= (cut.rect.height - 6) / (idleBounds.height - 6);
                cut.pivot = new Vector2((FootCenter(reactions, cut.rect) - cut.rect.xMin - footLocalX * reactionPPU / idle.pixelsPerUnit) / cut.rect.width,
                    (3 - footLocalY * reactionPPU) / cut.rect.height);
                reactionCuts.Add(cut);
            }
            var frames = Import("tutorial_npc_reactions", reactions, reactionCuts, reactionPPU);
            controller.happyFrames = frames.Take(4).ToArray(); controller.angryFrames = frames.Skip(4).ToArray();
            UnityEngine.Object.DestroyImmediate(idleTexture);
            Debug.Log("ART_REACTION_ALIGNMENT idleFootLocalY=" + footLocalY + " reactionPPU=" + reactionPPU);
        }
        static float FootCenter(Texture2D image, Rect rect)
        {
            int min = image.width, max = -1;
            for (int y = (int)rect.yMin + 3; y < Math.Min(rect.yMin + 32, image.height); y++)
                for (int x = (int)rect.xMin; x < (int)rect.xMax; x++) if (image.GetPixel(x, y).a > .5f) { min = Math.Min(min, x); max = Math.Max(max, x); }
            return max >= min ? (min + max + 1) * .5f : rect.center.x;
        }
        [MenuItem("CookAndRun/Delivery/Apply Prepared Artwork")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity", OpenSceneMode.Single);
            var controller = UnityEngine.Object.FindFirstObjectByType<TutorialDeliveryController>(); var view = controller.view;
            if (view.receiptPanel != null) { Debug.Log("새 배달 UI가 저장되어 있습니다. 기존 레이아웃 보정을 적용하지 않습니다."); return; }
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (view.receipt != null)
            {
                Polish(view); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
                Debug.Log("ART_UI_LAYOUT_SAVED"); return;
            }
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            art = ScriptableObject.CreateInstance<DeliveryArtAssets>();
            ImportArt(controller);
            AssetDatabase.CreateAsset(art, Folder + "DeliveryArtwork.asset"); view.art = art;
            var canvas = view.transform;
            SetImage(view.window.GetComponent<Image>(), art.confirmation, true);
            Rect(view.receiptImage.rectTransform, -310, 40, 430, 574); SetImage(view.receiptImage, art.receipt, false);
            // 기존 표시 텍스트는 오른쪽 안내로 재배치하고 영수증은 실제 인쇄 영역을 사용한다.
            view.body.transform.SetParent(view.window.transform, false); Rect(view.body.rectTransform, 270, 195, 540, 120);
            view.body.resizeTextForBestFit = false; view.body.fontSize = 22;
            Rect(view.bagImage.rectTransform, 270, 80, 580, 387); SetImage(view.bagImage, art.bag, false);
            var oldBagTitle = view.bagArea.transform.Find("BagTitle"); if (oldBagTitle != null) UnityEngine.Object.DestroyImmediate(oldBagTitle.gameObject);
            float[] slotX = { -105, 0, 105, -82, 82 }; float[] slotY = { 5, 5, 5, -92, -92 };
            for (int i = 0; i < view.slots.Length; i++)
            {
                var slot = view.slots[i]; Rect((RectTransform)slot.transform, slotX[i], slotY[i], 90, 105);
                SetImage(slot.button.image, art.Food("bag"), false); slot.icon = slot.button.image;
                Rect(slot.label.rectTransform, 0, -57, 120, 24); slot.label.fontSize = 17; slot.label.resizeTextForBestFit = false;
                SetImage(slot.selection, art.selection, true); Rect(slot.selection.rectTransform, 0, 0, 108, 130); slot.selection.enabled = false;
            }
            SetImage(view.prompt.GetComponent<Image>(), art.prompt, false); Rect((RectTransform)view.prompt.transform, 0, -340, 390, 116);
            var promptText = view.prompt.GetComponentInChildren<Text>(true); promptText.text = "를 눌러 말 걸기"; promptText.fontSize = 23;
            Rect(promptText.rectTransform, 45, 0, 245, 65);
            foreach (var button in new[] {view.primary,view.secondary,view.previousPage,view.nextPage}) SkinButton(button);
            SetImage(view.close.image, art.close, false); foreach (var label in view.close.GetComponentsInChildren<Text>(true)) label.gameObject.SetActive(false);
            view.actionSelections = new Image[4];
            SetImage(view.actionArea.GetComponent<Image>(), art.tooltip, true); Rect((RectTransform)view.actionArea.transform, 270, 40, 560, 430);
            for (int i = 0; i < 4; i++)
            {
                var button = view.actionButtons[i]; Rect((RectTransform)button.transform, i % 2 == 0 ? -130 : 130, i < 2 ? 95 : -100, 205, 175);
                button.image.color = Color.clear;
                var icon = Image("ActionIcon", button.transform, 0, 16, 125, 125, art.actions[i]);
                button.targetGraphic = icon;
                Rect(view.actionLabels[i].rectTransform, 0, -67, 190, 36); view.actionLabels[i].fontSize = 22;
                var selection = Image("Selection", button.transform, 0, 0, 205, 175, art.selection, true); selection.enabled = false;
                view.actionSelections[i] = selection;
            }
            SetImage(view.tooltip.GetComponent<Image>(), art.tooltip, true); Rect((RectTransform)view.tooltip.transform, 270, 40, 560, 430);
            view.tooltipText.gameObject.SetActive(false); // 숨은 요약은 접근성/검증용, 요청사항은 담지 않는다.
            view.contents = ItemList("ActualBagContents", view.tooltip.transform, 0, 0, 490, 340);
            foreach (var graphic in view.tooltip.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            view.details = ItemList("FoodDetails", view.window.transform, 270, 5, 490, 340);
            view.ingredientsButton = Button("OrderIngredients", view.window.transform, 270, -230, 280, 48, "주문 재료 보기");
            view.resultIcon = Image("OutcomeIcon", view.window.transform, 0, 248, 90, 90, art.Food("success")); view.resultIcon.gameObject.SetActive(false);
            view.selectedBagIcon = Image("SelectedBagIcon", view.window.transform, 485, 215, 65, 65, art.Food("bag")); view.selectedBagIcon.gameObject.SetActive(false);
            view.confirmationActions = new Image[4];
            for (int i = 0; i < 4; i++) { view.confirmationActions[i] = Image("PlannedAction" + i, view.window.transform, 90 + i * 115, -220, 65, 65, art.actions[i]); view.confirmationActions[i].gameObject.SetActive(false); }
            view.receiptButton = Button("OpenTravelReceipt", canvas, 0, 0, 245, 58, "영수증 보기");
            var travelRect = (RectTransform)view.receiptButton.transform; travelRect.anchorMin = travelRect.anchorMax = travelRect.pivot = new Vector2(0,1); travelRect.anchoredPosition = new Vector2(16,-16);
            view.receipt = BuildReceipt(controller, view);
            Polish(view);
            view.details.gameObject.SetActive(false); view.window.SetActive(false); view.tooltip.SetActive(false); view.prompt.SetActive(false);
            EditorUtility.SetDirty(art); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            Debug.Log("ART_UI_SAVED");
        }
        static DeliveryReceiptView BuildReceipt(TutorialDeliveryController controller, TutorialDeliveryView view)
        {
            var receipt = view.receiptImage.gameObject.AddComponent<DeliveryReceiptView>(); var parent = receipt.transform;
            receipt.foodNames = Label("FoodNames", parent, -112, 58, 170, 95, "", 18, TextAnchor.UpperLeft);
            receipt.unitPrices = Label("UnitPrices", parent, 1, 58, 60, 95, "", 18, TextAnchor.UpperCenter);
            receipt.quantities = Label("Quantities", parent, 90, 58, 40, 95, "", 18, TextAnchor.UpperCenter);
            receipt.linePrices = Label("LinePrices", parent, 160, 58, 60, 95, "", 18, TextAnchor.UpperCenter);
            receipt.taxable = Label("Taxable", parent, 135, -15, 120, 24, "", 18, TextAnchor.MiddleRight);
            receipt.tax = Label("Tax", parent, 135, -40, 120, 24, "", 18, TextAnchor.MiddleRight);
            receipt.total = Label("Total", parent, 135, -65, 120, 24, "", 18, TextAnchor.MiddleRight);
            receipt.payment = Label("Payment", parent, 135, -90, 120, 24, "", 18, TextAnchor.MiddleRight);
            receipt.orderNumber = Label("OrderNumber", parent, 113, -235, 160, 30, "", 17, TextAnchor.MiddleLeft);
            // 요청사항 본문에만 적용. 인쇄된 제목과 음식 목록은 블러의 대상이 아니다.
            var requestViewport = Image("RequestViewport", parent, 0, -176, 355, 64, null); requestViewport.color = new Color(.99f,.99f,.99f); requestViewport.raycastTarget = true;
            requestViewport.gameObject.AddComponent<RectMask2D>();
            receipt.requestText = Label("RequestBody", requestViewport.transform, 0, 0, 355, 64, "", 18, TextAnchor.UpperLeft);
            receipt.requestText.rectTransform.anchorMin = receipt.requestText.rectTransform.anchorMax = new Vector2(.5f,1); receipt.requestText.rectTransform.pivot = new Vector2(.5f,1);
            receipt.requestScroll = requestViewport.gameObject.AddComponent<ScrollRect>(); receipt.requestScroll.viewport = requestViewport.rectTransform;
            receipt.requestScroll.content = receipt.requestText.rectTransform; receipt.requestScroll.horizontal = false; receipt.requestScroll.movementType = ScrollRect.MovementType.Clamped;
            receipt.hint = Label("RequestHint", view.window.transform, -310, -280, 430, 48, "고객에게 말을 걸어 요청사항을 확인하세요.", 17, TextAnchor.MiddleCenter);
            var blur = parent.gameObject.AddComponent<DeliveryRequestBlur>(); receipt.blur = blur;
            var output = new GameObject("BlurredRequestBody", typeof(RectTransform), typeof(RawImage)); output.transform.SetParent(parent, false);
            blur.output = output.GetComponent<RawImage>(); blur.output.raycastTarget = false; Rect(blur.output.rectTransform, 0, -176, 355, 64);
            var cameraObject = new GameObject("RequestBlurCamera", typeof(Camera)); cameraObject.transform.SetParent(controller.transform, false); cameraObject.transform.position = new Vector3(10000,10000,-100);
            var camera = cameraObject.GetComponent<Camera>(); camera.enabled = false; camera.orthographic = true; camera.orthographicSize = 1; camera.nearClipPlane = .1f; camera.farClipPlane = 5;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.99f,.99f,.99f,1); camera.cullingMask = 1 << 5; camera.allowHDR = false; camera.allowMSAA = false;
            var canvasObject = new GameObject("RequestBlurCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)); canvasObject.layer = 5; canvasObject.transform.SetParent(cameraObject.transform,false);
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            var scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(512,128); scaler.matchWidthOrHeight = 1;
            blur.sourceText = Label("OffscreenRequestOnly", canvas.transform, 0, 0, 490, 116, "", 26, TextAnchor.UpperLeft); blur.sourceText.gameObject.layer = 5;
            blur.requestCamera = camera;
            var material = new Material(Shader.Find("Hidden/CookAndRun/RequestGaussianBlur")); AssetDatabase.CreateAsset(material, Folder+"RequestBlur.mat"); blur.blurMaterial = material;
            return receipt;
        }
        static void Polish(TutorialDeliveryView view)
        {
            Rect(view.receipt.foodNames.rectTransform,-91,58,160,95);
            foreach(var text in new[]{view.receipt.foodNames,view.receipt.quantities,view.receipt.unitPrices,view.receipt.linePrices,view.receipt.total,view.receipt.payment,view.receipt.tax,view.receipt.taxable}) text.fontSize=20;
            Rect(view.receipt.hint.rectTransform,-310,-304,430,36);
            Rect(view.message.rectTransform,270,-303,540,52);
            view.prompt.GetComponent<Image>().raycastTarget=false;
            foreach(var slot in view.slots)
            {
                slot.GetComponent<RectTransform>().sizeDelta=new Vector2(70,78);
                Rect(slot.label.rectTransform,0,50,120,24);
                Rect(slot.selection.rectTransform,0,13,80,110); slot.selection.pixelsPerUnitMultiplier=1.5f;
                slot.selection.transform.SetAsFirstSibling();
            }
            for(int i=0;i<view.actionButtons.Length;i++)
            {
                if(i>=2) view.actionButtons[i].GetComponent<RectTransform>().anchoredPosition=new Vector2(i%2==0?-130:130,-85);
                view.actionSelections[i].transform.SetAsFirstSibling();
            }
            Rect(view.ingredientsButton.GetComponent<RectTransform>(),270,-220,280,60);
            if(view.contentsTitle==null) view.contentsTitle=Label("BagIdentity",view.tooltip.transform,0,177,480,28,"",21,TextAnchor.MiddleCenter);
            for(int i=0;i<view.confirmationActions.Length;i++)
                if(view.confirmationActions[i].GetComponentInChildren<Text>(true)==null)
                    Label("ActionName",view.confirmationActions[i].transform,0,-48,115,26,DeliveryJudge.ActionName((DeliveryAction)(1<<i)),16,TextAnchor.MiddleCenter);
            foreach(var button in new[]{view.primary,view.secondary,view.previousPage,view.nextPage,view.receiptButton,view.ingredientsButton})
                button.image.pixelsPerUnitMultiplier=1.5f;
            view.primary.GetComponent<RectTransform>().sizeDelta=new Vector2(480,72);
            view.secondary.GetComponent<RectTransform>().sizeDelta=new Vector2(480,72);
            foreach(var list in new[]{view.contents,view.details})
            { list.previous.image.pixelsPerUnitMultiplier=1.5f; list.next.image.pixelsPerUnitMultiplier=1.5f; }
        }
        static DeliveryItemList ItemList(string name, Transform parent, float x, float y, float width, float height)
        {
            var root = new GameObject(name, typeof(RectTransform)); root.transform.SetParent(parent,false); Rect((RectTransform)root.transform,x,y,width,height);
            var list = root.AddComponent<DeliveryItemList>(); list.art = art;
            var viewport = Image("Viewport",root.transform,0,12,width,height-45,null); viewport.color = new Color(1,.98f,.9f,.98f); viewport.gameObject.AddComponent<RectMask2D>(); viewport.raycastTarget = true;
            var contentObject = new GameObject("Content", typeof(RectTransform)); contentObject.transform.SetParent(viewport.transform,false);
            var content = (RectTransform)contentObject.transform; content.anchorMin = new Vector2(0,1); content.anchorMax = new Vector2(1,1); content.pivot = new Vector2(.5f,1); content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(0,1);
            var scroll = root.AddComponent<ScrollRect>(); scroll.viewport = viewport.rectTransform; scroll.content = content; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            list.scroll = scroll; list.content = content; list.rows = new DeliveryItemList.Row[16];
            for (int i = 0; i < list.rows.Length; i++)
            {
                var row = new GameObject("Row"+i,typeof(RectTransform)); row.transform.SetParent(content,false); var rect=(RectTransform)row.transform; rect.anchorMin=rect.anchorMax=new Vector2(.5f,1); Rect(rect,0,-23-i*46,width,46);
                var icon=Image("Icon",row.transform,-width*.5f+23,0,38,38,null);
                var label=Label("NameQuantity",row.transform,24,0,width-65,44,"",20,TextAnchor.MiddleLeft);
                list.rows[i]=new DeliveryItemList.Row{root=row,icon=icon,label=label}; row.SetActive(false);
            }
            list.previous=Button("Previous",root.transform,-width*.5f+48,-height*.5f+8,90,34,"이전");
            list.next=Button("Next",root.transform,width*.5f-48,-height*.5f+8,90,34,"다음");
            list.pageLabel=Label("Page",root.transform,0,-height*.5f+8,180,32,"",16,TextAnchor.MiddleCenter);
            list.previous.gameObject.SetActive(false); list.next.gameObject.SetActive(false); return list;
        }
        static void Rect(RectTransform rect,float x,float y,float width,float height) { rect.anchoredPosition=new Vector2(x,y); rect.sizeDelta=new Vector2(width,height); }
        static void SetImage(Image image,Sprite sprite,bool sliced) { image.sprite=sprite; image.color=Color.white; image.type=sliced?UnityEngine.UI.Image.Type.Sliced:UnityEngine.UI.Image.Type.Simple; image.preserveAspect=!sliced; }
        static Image Image(string name,Transform parent,float x,float y,float width,float height,Sprite sprite,bool sliced=false)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false); var image=go.GetComponent<Image>(); Rect(image.rectTransform,x,y,width,height); SetImage(image,sprite,sliced); image.raycastTarget=false; return image;
        }
        static Text Label(string name,Transform parent,float x,float y,float width,float height,string value,int size,TextAnchor alignment)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false); var text=go.GetComponent<Text>(); Rect(text.rectTransform,x,y,width,height);
            text.font=font; text.fontSize=size; text.text=value; text.color=Ink; text.alignment=alignment; text.raycastTarget=false; return text;
        }
        static Button Button(string name,Transform parent,float x,float y,float width,float height,string value)
        {
            var image=Image(name,parent,x,y,width,height,art.button,true); image.raycastTarget=true; var button=image.gameObject.AddComponent<Button>(); button.targetGraphic=image;
            Label("Label",image.transform,0,0,width-22,height-4,value,20,TextAnchor.MiddleCenter); SkinButton(button); return button;
        }
        static void SkinButton(Button button)
        {
            SetImage(button.image,art.button,true); button.transition=Selectable.Transition.SpriteSwap;
            button.spriteState=new SpriteState{highlightedSprite=art.highlightedButton,pressedSprite=art.pressedButton,selectedSprite=art.highlightedButton,disabledSprite=art.button};
        }
    }
}
