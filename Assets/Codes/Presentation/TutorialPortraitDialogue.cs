using CookAndRun.Delivery;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CookAndRun.Presentation
{
    // 오프닝과 주방에서 같은 발화 위치와 초상화 기준선을 사용한다.
    internal sealed class TutorialPortraitDialogue : MonoBehaviour
    {
        const float PanelHeight = 170;
        RawImage portrait;
        Text speaker, dialogue;
        Button nextButton;
        bool fitDialogue;
        float fittedWidth;

        internal static TutorialPortraitDialogue Create(Transform parent, string name, UnityAction onNext = null,
            string dialogueName = "Dialogue", bool fitAutomaticDialogue = false)
        {
            var panel = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(parent, false);
            panel.anchorMin = new Vector2(.12f, 0);
            panel.anchorMax = new Vector2(.88f, 0);
            panel.pivot = new Vector2(.5f, 0);
            panel.anchoredPosition = new Vector2(0, onNext == null ? 78 : 32);
            panel.sizeDelta = new Vector2(0, PanelHeight);
            DeliveryReadableStyle.FramePanel(panel.gameObject);
            var view = panel.gameObject.AddComponent<TutorialPortraitDialogue>();
            view.portrait = Child<RawImage>("ChefPortrait", panel);
            // 여섯 원본 모두 같은 정사각형 구도다. 아래 투명 여백만큼 내려 밑단을 창에 맞춘다.
            var bust = view.portrait.rectTransform;
            bust.anchorMin = bust.anchorMax = bust.pivot = Vector2.zero;
            bust.anchoredPosition = new Vector2(-38, -8);
            bust.sizeDelta = Vector2.one * 264;
            view.portrait.raycastTarget = false;

            var speaker = view.speaker = Child<Text>("Speaker", panel);
            DeliveryReadableStyle.TextStyle(speaker, 24);
            speaker.text = "버거 셰프";
            speaker.color = new Color(.52f, .21f, .06f);
            speaker.alignment = TextAnchor.MiddleLeft;
            SetTextBounds(speaker, 113, 148, false);

            view.dialogue = Child<Text>(dialogueName, panel);
            DeliveryReadableStyle.TextStyle(view.dialogue, 32);
            view.dialogue.alignment = TextAnchor.UpperLeft;
            SetTextBounds(view.dialogue, onNext == null ? 12 : 46, 114, true);
            view.fitDialogue = onNext != null || fitAutomaticDialogue;

            if (onNext != null)
            {
                // 설명과 표식은 클릭을 통과시키고 대사창의 버튼만 입력을 받는다.
                panel.gameObject.AddComponent<Canvas>().overrideSorting = true;
                panel.GetComponent<Canvas>().sortingOrder = parent.GetComponentInParent<Canvas>().sortingOrder + 1;
                panel.gameObject.AddComponent<GraphicRaycaster>();
                var button = DeliveryReadableStyle.CreateButton(panel, "DialogueNext", "space-다음으로");
                view.nextButton = button;
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 0);
                rect.sizeDelta = new Vector2(188, 42);
                rect.anchoredPosition = new Vector2(-18, 10);
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(onNext);
            }

            panel.gameObject.SetActive(false);
            return view;
        }

        static T Child<T>(string name, RectTransform parent) where T : Graphic
        {
            var child = new GameObject(name, typeof(RectTransform)).AddComponent<T>();
            child.transform.SetParent(parent, false);
            return child;
        }

        static void SetTextBounds(Text text, float bottom, float top, bool stretchVertically)
        {
            var rect = text.rectTransform;
            rect.anchorMin = stretchVertically ? Vector2.zero : Vector2.up;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(208, stretchVertically ? bottom : bottom - PanelHeight);
            rect.offsetMax = new Vector2(-30, top - PanelHeight);
            text.raycastTarget = false;
        }

        internal void Show(string line, Texture2D expression, bool showNext = true, string speakerName = "버거 셰프")
        {
            portrait.texture = expression;
            portrait.enabled = expression != null;
            speaker.text = speakerName;
            dialogue.text = line;
            if (nextButton != null) nextButton.gameObject.SetActive(showNext);
            gameObject.SetActive(true);
            fittedWidth = -1;
            ResizeDialogue();
        }

        internal void SetCompact(bool compact)
        {
            var panel = (RectTransform)transform;
            panel.anchorMin = new Vector2(compact ? 0 : .12f,0);
            panel.anchorMax = new Vector2(compact ? .49f : .88f,0);
            panel.pivot = new Vector2(compact ? 0 : .5f,0);
            panel.anchoredPosition = new Vector2(compact ? 32 : 0,32);
            panel.sizeDelta = new Vector2(compact ? -48 : 0,panel.sizeDelta.y);
        }

        void LateUpdate() => ResizeDialogue();

        void ResizeDialogue()
        {
            if (!fitDialogue) return;
            var textRect = dialogue.rectTransform.rect;
            if (Mathf.Approximately(textRect.width, fittedWidth)) return;
            fittedWidth = textRect.width;
            var panel = (RectTransform)transform;
            float margins = panel.rect.height - textRect.height;
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(PanelHeight, margins + Mathf.Ceil(dialogue.preferredHeight)));
        }
    }
}
