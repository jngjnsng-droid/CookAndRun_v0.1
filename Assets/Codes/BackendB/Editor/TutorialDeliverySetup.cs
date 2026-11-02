using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CookAndRun.Delivery.Editor
{
    /// <summary>편집 시점 전용. 기존 씬 오브젝트를 복제/이동하지 않고 전용 UI 루트만 추가한다.</summary>
    public static class TutorialDeliverySetup
    {
        const string ScenePath = "Assets/Scenes/Tutorial_delivery.unity";
        static Font font;
        static Color cream = new Color(1f, .97f, .86f);
        static Color ink = new Color(.22f, .15f, .06f);
        [MenuItem("CookAndRun/Delivery/Save Tutorial Setup")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (scene.GetRootGameObjects().Any(g => g.name == "TutorialDelivery"))
            { Debug.Log("TutorialDelivery already saved; keeping Inspector edits."); return; }
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var player = scene.GetRootGameObjects().Single(g => g.name == "Player");
            var npc = scene.GetRootGameObjects().Single(g => g.name == "tutorial_NPC");
            var root = new GameObject("TutorialDelivery");
            var controller = root.AddComponent<TutorialDeliveryController>();
            controller.player = player.transform; controller.customer = npc.transform;
            controller.playerMovement = player.GetComponents<Behaviour>().First(b => b.GetType().Name == "PlayerMovement");
            controller.playerBody = player.GetComponent<Rigidbody2D>(); controller.playerAnimator = player.GetComponent<Animator>();
            controller.npcRenderer = npc.GetComponent<SpriteRenderer>(); controller.npcAnimator = npc.GetComponent<Animator>();
            controller.shopScene = "Kitchen";
            controller.data = Sample();
            var canvasGO = new GameObject("DeliveryCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGO.transform.SetParent(root.transform, false);
            var canvas = canvasGO.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30;
            var scaler = canvasGO.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 900); scaler.matchWidthOrHeight = .5f;
            var view = canvasGO.AddComponent<TutorialDeliveryView>(); controller.view = view;
            view.prompt = Box("F Prompt", canvasGO.transform, 0, -340, 360, 64, cream);
            Label("Text", view.prompt.transform, 0, 0, 350, 60, "F를 눌러 상호작용", 24, TextAnchor.MiddleCenter);
            var window = Box("DeliveryWindow", canvasGO.transform, 0, 0, 1180, 820, new Color(.97f, .79f, .30f)); view.window = window;
            view.title = Label("Title", window.transform, 0, 357, 1000, 56, "배달", 32, TextAnchor.MiddleCenter);
            var receipt = Box("Receipt", window.transform, -280, 30, 530, 570, cream);
            view.receiptImage = receipt.GetComponent<Image>();
            view.body = Label("OrderAndContents", receipt.transform, 0, 0, 490, 530, "", 22);
            view.message = Label("Message", window.transform, 0, -303, 1080, 52, "", 20, TextAnchor.MiddleCenter);
            view.message.color = new Color(.65f, .08f, .04f);
            view.count = Label("RemainingBags", window.transform, 290, -245, 500, 45, "", 21, TextAnchor.MiddleCenter);
            view.primary = Button("Primary", window.transform, 270, -365, 480, 60, "계속", out view.primaryLabel);
            view.secondary = Button("Secondary", window.transform, -270, -365, 480, 60, "취소", out view.secondaryLabel);
            view.close = Button("Close", window.transform, 546, 366, 55, 55, "X", out _);
            view.bagArea = Box("BagArea", window.transform, 290, 50, 510, 490, new Color(.51f, .79f, .70f));
            view.bagImage = view.bagArea.GetComponent<Image>();
            Label("BagTitle", view.bagArea.transform, 0, 210, 460, 50, "봉투를 골라주세요", 24, TextAnchor.MiddleCenter);
            view.slots = new DeliveryBagSlot[5];
            for (int i = 0; i < 5; i++)
            {
                float x = i < 3 ? (i - 1) * 160 : (i == 3 ? -80 : 80);
                float y = i < 3 ? 80 : -100;
                var button = Button("BagSlot" + i, view.bagArea.transform, x, y, 145, 145, "봉투", out var label);
                label.fontSize = 18;
                var slot = button.gameObject.AddComponent<DeliveryBagSlot>(); slot.button = button; slot.label = label;
                var border = Box("Selected", button.transform, 0, 64, 145, 8, new Color(.94f, .32f, .08f));
                slot.selection = border.GetComponent<Image>(); slot.selection.raycastTarget = false;
                slot.selection.enabled = false; view.slots[i] = slot;
            }
            view.actionArea = Box("ActionArea", window.transform, 290, 50, 510, 490, cream);
            view.actionButtons = new Button[4]; view.actionLabels = new Text[4];
            for (int i = 0; i < 4; i++)
                view.actionButtons[i] = Button("Action" + i, view.actionArea.transform, 0, 165 - i * 108, 460, 80,
                    DeliveryJudge.ActionName((DeliveryAction)(1 << i)), out view.actionLabels[i]);
            view.previousPage = Button("PreviousPage", window.transform, 145, -200, 195, 50, "이전 봉투", out _);
            view.nextPage = Button("NextPage", window.transform, 400, -200, 195, 50, "다음 봉투", out _);
            // 고정 패널 내부에 배치하므로 마우스 위치나 화면 모서리에 의해 잘리지 않는다.
            view.tooltip = Box("BagTooltip", window.transform, 290, 30, 510, 430, new Color(1f, 1f, .94f));
            view.tooltip.GetComponent<Image>().raycastTarget = false;
            view.tooltipText = Label("TooltipText", view.tooltip.transform, 0, 0, 470, 390, "", 21);
            var es = new GameObject("DeliveryEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(root.transform, false);
            view.window.SetActive(false); view.prompt.SetActive(false); view.tooltip.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("DELIVERY_SETUP_SAVED");
        }
        static GameObject Box(string name, Transform parent, float x, float y, float width, float height, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(width, height); rect.anchoredPosition = new Vector2(x, y);
            go.GetComponent<Image>().color = color; return go;
        }
        static Text Label(string name, Transform parent, float x, float y, float width, float height, string value, int size, TextAnchor alignment = TextAnchor.UpperLeft)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(width, height); rect.anchoredPosition = new Vector2(x, y);
            var text = go.GetComponent<Text>(); text.font = font; text.text = value; text.fontSize = size; text.color = ink;
            text.alignment = alignment; text.raycastTarget = false; text.resizeTextForBestFit = true; text.resizeTextMinSize = 12; text.resizeTextMaxSize = size;
            return text;
        }
        static Button Button(string name, Transform parent, float x, float y, float width, float height, string value, out Text label)
        {
            var go = Box(name, parent, x, y, width, height, cream);
            var button = go.AddComponent<Button>(); button.targetGraphic = go.GetComponent<Image>();
            var colors = button.colors; colors.highlightedColor = new Color(1f, .87f, .56f); colors.pressedColor = new Color(.85f, .65f, .24f); button.colors = colors;
            label = Label("Label", go.transform, 0, 0, width - 16, height - 8, value, 23, TextAnchor.MiddleCenter); return button;
        }
        static TutorialDeliveryData Sample()
        {
            const string path = "Assets/Codes/BackendB/TutorialZeroCola.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>(path); if (existing != null) return existing;
            var data = ScriptableObject.CreateInstance<TutorialDeliveryData>();
            var recipe = new List<Amount> { new Amount("bun", "빵", 2), new Amount("patty", "패티"), new Amount("cheese", "치즈"), new Amount("lettuce", "양상추"), new Amount("tomato", "토마토") };
            var meal = new Meal { foods = new List<Amount> { new Amount("burger", "햄버거"), new Amount("zero-cola", "제로 콜라 캔"), new Amount("fries", "감자튀김") },
                burgers = new List<Burger> { new Burger { ingredients = recipe } } };
            data.order = new DeliveryOrder { customerId = "tutorial-customer", destinationId = "tutorial-door", orderId = "practice-001", displayPrice = 8000,
                expected = meal, requestText = "양파 없이 만들어주세요. 벨을 누르지 말고 문 앞에 놓아주세요.", required = DeliveryAction.Door, forbidden = DeliveryAction.Bell };
            // 정답 위치를 UI에서 알려주지 않는다. 아래 5개는 편집 가능한 연습 데이터다.
            for (int i = 0; i < 5; i++)
            {
                var copy = JsonUtility.FromJson<Meal>(JsonUtility.ToJson(meal));
                if (i == 0) copy.burgers[0].ingredients.Add(new Amount("onion", "양파"));
                if (i == 1) copy.foods.RemoveAll(a => a.id == "zero-cola");
                if (i == 3) copy.foods.Add(new Amount("zero-cola", "제로 콜라 캔"));
                if (i == 4) copy.burgers[0].ingredients.RemoveAll(a => a.id == "cheese");
                data.practiceBags.Add(new Bag { id = "봉투-" + (i + 1).ToString("00"), contents = copy });
            }
            AssetDatabase.CreateAsset(data, path); return data;
        }
    }
}
