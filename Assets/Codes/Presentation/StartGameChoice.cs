using CookAndRun.Delivery;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CookAndRun.Presentation
{
    /// <summary>프론트 시작 선택 화면. 메뉴의 게임 시작에서 Open을 호출하며 진행 변경은 A 브리지에 요청한다.</summary>
    public sealed class StartGameChoice : MonoBehaviour
    {
        GameObject view;
        RectTransform panel;
        Text title, description;
        Button fresh, resume, back;
        InputField playerName;
        bool confirming, busy;
        Sprite buttonSprite, backSprite;
        const float PanelWidth = 620, PanelHeight = 720;

        /// <summary>메인 메뉴의 게임 시작 버튼 담당 호출. 인자/반환값 없음. 이미 열렸으면 중복 생성하지 않는다.
        /// 열 때 현재 이어하기 가능 여부를 조회하므로 이벤트 구독/해제는 필요 없다. 시간·재화는 변경하지 않는다.</summary>
        public void Open()
        {
            if (busy || GameplayLoadingBridge.IsTransitionActive) return;
            if (view == null) Build();
            view.SetActive(true); ShowChoices();
        }

        void ShowChoices()
        {
            confirming = false;
            playerName.gameObject.SetActive(false);
            title.text = "게임 시작";
            bool canContinue = GameplayLoadingBridge.CanContinueGame;
            description.text = canContinue
                ? "처음부터 새로 시작하거나 이전 진행을 이어가세요.\n재실행 후에는 저장된 스테이지 선택부터 이어집니다.\n튜토리얼 미완료 시에는 튜토리얼부터 시작합니다."
                : "새로운 이야기를 시작해 보세요.\n아직 이어갈 저장 기록이 없습니다.";
            fresh.GetComponentInChildren<Text>().text = "처음부터";
            ((RectTransform)fresh.transform).anchoredPosition = new Vector2(0, 22);
            fresh.interactable = true;
            resume.gameObject.SetActive(true); resume.interactable = canContinue;
            back.GetComponentInChildren<Text>().text = "뒤로";
            Select(canContinue ? resume : fresh);
        }

        void StartFresh()
        {
            if (busy) return;
            if (!confirming)
            {
                confirming = true;
                bool replacesSave = GameplayLoadingBridge.CanContinueGame;
                title.text = "주인공 이름을 입력하세요";
                description.text = replacesSave
                    ? "기존 재화, 구매, 스테이지 해금 기록이 초기화됩니다.\n튜토리얼부터 다시 시작합니다."
                    : "입력한 이름은 주인공 대사창에 표시됩니다.";
                fresh.GetComponentInChildren<Text>().text = replacesSave ? "초기화하고 시작" : "시작하기";
                ((RectTransform)fresh.transform).anchoredPosition = new Vector2(0, -62);
                resume.gameObject.SetActive(false);
                back.GetComponentInChildren<Text>().text = "취소";
                playerName.SetTextWithoutNotify("");
                playerName.gameObject.SetActive(true);
                fresh.interactable = false;
                playerName.Select();
                playerName.ActivateInputField();
                return;
            }
            var oldRun = Stage1Run.Instance;
            if (!GameplayLoadingBridge.StartFreshTutorial(playerName.text)) return;
            // A가 새 회차를 수락한 뒤 이전 B/HUD를 제거한다. 새 시작 씬이 새 Run을 생성한다.
            if (oldRun != null) Destroy(oldRun.gameObject);
            CookAndRun.Opening.KitchenOpening.AllowReplay();
            CookAndRun.Cooking.KitchenStage1Link.ResetFoods();
            Accepted();
        }

        void Continue()
        {
            if (busy) return;
            bool active = GameplayLoadingBridge.HasBusinessRun;
            if (!GameplayLoadingBridge.ContinueSavedGame()) return;
            if (!active && GameplayLoadingBridge.IsTutorialMode)
            {
                CookAndRun.Opening.KitchenOpening.AllowReplay();
                CookAndRun.Cooking.KitchenStage1Link.ResetFoods();
            }
            Accepted();
        }

        void Accepted()
        {
            busy = true;
            playerName.DeactivateInputField();
            playerName.interactable = fresh.interactable = resume.interactable = back.interactable = false;
        }
        void Back() { if (busy) return; if (confirming) ShowChoices(); else view.SetActive(false); }
        static void Select(Button button) { if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject); }

        void Update()
        {
            if (view == null || !view.activeSelf) return;
            var root = (RectTransform)view.transform;
            panel.localScale = Vector3.one * Mathf.Max(.1f, Mathf.Min(1, (root.rect.width - 32) / PanelWidth, (root.rect.height - 32) / PanelHeight));
            var keyboard = Keyboard.current;
            if (busy || keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame) Back();
            else if (confirming && fresh.interactable && string.IsNullOrEmpty(Input.compositionString) &&
                (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                StartFresh();
        }

        void Build()
        {
            view = new GameObject("StartGameChoices", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            view.transform.SetParent(transform, false);
            var canvas = view.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32500;
            var scaler = view.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var dim = Rect("Dim", view.transform, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, .65f); dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = dim.rectTransform.offsetMax = Vector2.zero;
            // 기존 일시정지 메뉴 아틀라스의 창/버튼을 참조한다. 씬이나 원본 프리팹은 수정하지 않는다.
            var menuArt = Resources.Load<GlobalPauseMenu>("GlobalPauseMenu");
            buttonSprite = menuArt.choices.transform.Find("PauseChoice0").GetComponent<Image>().sprite;
            backSprite = menuArt.settingsPanel.transform.Find("BackToPause").GetComponent<Image>().sprite;
            panel = Rect("Choices", view.transform, Vector2.zero, new Vector2(PanelWidth, PanelHeight));
            var background = panel.gameObject.AddComponent<Image>();
            background.sprite = menuArt.choices.transform.Find("Window").GetComponent<Image>().sprite;
            background.color = Color.white;
            title = Label("Title", panel, new Vector2(0, 233), new Vector2(540, 60), 36);
            title.color = new Color(1, .94f, .77f);
            description = Label("Description", panel, new Vector2(0, 135), new Vector2(510, 116), 22);
            description.color = new Color(.94f, .85f, .67f);
            description.lineSpacing = 1.25f;
            fresh = MakeButton("Fresh", "처음부터", 22, StartFresh);
            BuildNameField();
            resume = MakeButton("Continue", "이어하기", -78, Continue);
            back = MakeButton("Back", "뒤로", -224, Back);
            back.GetComponent<Image>().sprite = backSprite;
            back.GetComponent<RectTransform>().sizeDelta = new Vector2(280, 62);
            back.GetComponentInChildren<Text>().rectTransform.sizeDelta = new Vector2(240, 50);
            back.GetComponentInChildren<Text>().fontSize = 25;
        }

        void BuildNameField()
        {
            var rect = Rect("PlayerName", panel, new Vector2(0, 44), new Vector2(440, 56));
            var frame = rect.gameObject.AddComponent<Image>();
            frame.sprite = buttonSprite;
            playerName = rect.gameObject.AddComponent<InputField>();
            playerName.targetGraphic = frame;
            playerName.characterLimit = GameplayLoadingBridge.PlayerNameLimit;
            playerName.lineType = InputField.LineType.SingleLine;

            var input = Label("NameText", rect, Vector2.zero, new Vector2(396, 38), 24);
            input.color = DeliveryReadableStyle.Ink;
            input.supportRichText = false;
            var placeholder = Label("Placeholder", rect, Vector2.zero, new Vector2(396, 38), 22);
            placeholder.color = new Color(.44f, .35f, .25f);
            placeholder.text = "이름 입력";
            playerName.textComponent = input;
            playerName.placeholder = placeholder;
            playerName.onValueChanged.AddListener(value => fresh.interactable = !string.IsNullOrWhiteSpace(value));
            playerName.gameObject.SetActive(false);
        }

        Button MakeButton(string name, string text, float y, UnityEngine.Events.UnityAction action)
        {
            var rect = Rect(name, panel, new Vector2(0, y), new Vector2(440, 80));
            var image = rect.gameObject.AddComponent<Image>(); image.sprite = buttonSprite; image.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.selectedColor = colors.highlightedColor = new Color(1, .9f, .65f);
            colors.pressedColor = new Color(.85f, .67f, .39f);
            colors.disabledColor = new Color(.48f, .44f, .37f); button.colors = colors;
            var label = Label("Label", rect, Vector2.zero, new Vector2(400, 60), 30);
            label.text = text; label.color = new Color(.24f, .12f, .045f);
            button.onClick.AddListener(action); return button;
        }
        static Text Label(string name, Transform parent, Vector2 position, Vector2 size, int fontSize)
        {
            var text = Rect(name, parent, position, size).gameObject.AddComponent<Text>();
            text.font = DeliveryReadableStyle.GameFont; text.fontSize = fontSize; text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false; return text;
        }
        static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
    }
}
