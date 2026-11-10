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
        bool confirming, busy;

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
            title.text = "게임 시작";
            bool canContinue = GameplayLoadingBridge.CanContinueGame;
            description.text = canContinue
                ? "처음부터 새로 시작하거나 이전 진행을 이어가세요.\n재실행 후에는 저장된 스테이지 선택부터 이어집니다.\n튜토리얼 미완료 시에는 튜토리얼부터 시작합니다."
                : "새로운 이야기를 시작해 보세요.\n아직 이어갈 저장 기록이 없습니다.";
            fresh.GetComponentInChildren<Text>().text = "처음부터";
            resume.gameObject.SetActive(true); resume.interactable = canContinue;
            back.GetComponentInChildren<Text>().text = "뒤로";
            Select(canContinue ? resume : fresh);
        }

        void StartFresh()
        {
            if (busy) return;
            if (!confirming && GameplayLoadingBridge.CanContinueGame)
            {
                confirming = true;
                title.text = "처음부터 시작할까요?";
                description.text = "기존 재화, 구매, 스테이지 해금 기록이 초기화됩니다.\n튜토리얼부터 다시 시작합니다.";
                fresh.GetComponentInChildren<Text>().text = "초기화하고 시작";
                resume.gameObject.SetActive(false);
                back.GetComponentInChildren<Text>().text = "취소";
                Select(back); return;
            }
            var oldRun = Stage1Run.Instance;
            if (!GameplayLoadingBridge.StartFreshTutorial()) return;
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

        void Accepted() { busy = true; fresh.interactable = resume.interactable = back.interactable = false; }
        void Back() { if (busy) return; if (confirming) ShowChoices(); else view.SetActive(false); }
        static void Select(Button button) { if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject); }

        void Update()
        {
            if (view == null || !view.activeSelf) return;
            var root = (RectTransform)view.transform;
            panel.localScale = Vector3.one * Mathf.Max(.1f, Mathf.Min(1, (root.rect.width - 32) / 720, (root.rect.height - 32) / 570));
            if (!busy && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Back();
        }

        void Build()
        {
            view = new GameObject("StartGameChoices", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            view.transform.SetParent(transform, false);
            var canvas = view.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32500;
            var scaler = view.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var dim = Rect("Dim", view.transform, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, .88f); dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = dim.rectTransform.offsetMax = Vector2.zero;
            panel = Rect("Choices", view.transform, Vector2.zero, new Vector2(720, 570));
            var background = panel.gameObject.AddComponent<Image>(); background.color = new Color(.1f, .085f, .075f);
            title = Label("Title", panel, new Vector2(0, 205), new Vector2(680, 60), 38);
            description = Label("Description", panel, new Vector2(0, 115), new Vector2(680, 110), 23);
            description.color = new Color(.82f, .8f, .76f);
            fresh = MakeButton("Fresh", "처음부터", 15, StartFresh);
            resume = MakeButton("Continue", "이어하기", -75, Continue);
            back = MakeButton("Back", "뒤로", -185, Back);
        }

        Button MakeButton(string name, string text, float y, UnityEngine.Events.UnityAction action)
        {
            var rect = Rect(name, panel, new Vector2(0, y), new Vector2(460, 72));
            var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(.6f, .43f, .23f);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.selectedColor = colors.highlightedColor = new Color(1, .88f, .65f);
            colors.disabledColor = new Color(.35f, .35f, .35f); button.colors = colors;
            Label("Label", rect, Vector2.zero, rect.sizeDelta, 28).text = text;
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
