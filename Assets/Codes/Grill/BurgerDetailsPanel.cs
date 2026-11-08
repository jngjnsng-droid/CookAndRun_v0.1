using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Cooking
{
    /// <summary>기존 인벤토리 Canvas 안에서만 여는 버거 상세 창. 저장된 기록을 읽으며 재료나 재고를 변경하지 않는다.</summary>
    public sealed class BurgerDetailsPanel : MonoBehaviour
    {
        private RectTransform panel;
        private Text title, description;
        private ScrollRect scroll;
        private Font font;
        private Vector2 lastAvailableSize;

        /// <summary>인벤토리 표시 담당이 생성 직후 한 번 호출. 기존 닫기 Sprite를 재사용하고 닫힌 상태로 준비한다.</summary>
        public void Initialize(Sprite closeIcon)
        {
            var root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var shade = gameObject.AddComponent<Image>();
            shade.color = new Color(0, 0, 0, 0.6f);
            font = CookAndRun.Delivery.DeliveryReadableStyle.GameFont;
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            panel = MakeRect("Panel", root, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            panel.sizeDelta = new Vector2(640, 690);
            panel.gameObject.AddComponent<Image>().color = new Color(1, 0.95f, 0.84f);
            var border = panel.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(0.25f, 0.1f, 0.03f);
            border.effectDistance = new Vector2(3, -3);
            title = MakeText("Title", panel, new Vector2(0, 1), Vector2.one,
                new Vector2(24, -74), new Vector2(-90, -16), 28);
            title.alignment = TextAnchor.MiddleLeft;
            title.fontStyle = FontStyle.Bold;

            var closeRect = MakeRect("CloseBurgerDetails", panel, Vector2.one, Vector2.one,
                new Vector2(-74, -72), new Vector2(-16, -14));
            var closeImage = closeRect.gameObject.AddComponent<Image>();
            closeImage.sprite = closeIcon;
            closeImage.preserveAspect = true;
            var close = closeRect.gameObject.AddComponent<Button>();
            close.targetGraphic = closeImage;
            close.navigation = new Navigation { mode = Navigation.Mode.None };
            close.onClick.AddListener(Close);
            if (closeIcon == null)
            {
                var label = MakeText("Label", closeRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 18);
                label.text = "닫기";
                label.alignment = TextAnchor.MiddleCenter;
            }

            var scrollRoot = MakeRect("IngredientsScroll", panel, Vector2.zero, Vector2.one,
                new Vector2(24, 58), new Vector2(-24, -88));
            scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32;
            var viewport = MakeRect("Viewport", scrollRoot, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-18, 0));
            viewport.gameObject.AddComponent<Image>().color = new Color(1, 0.97f, 0.91f);
            viewport.gameObject.AddComponent<RectMask2D>();
            description = MakeText("Ingredients", viewport, new Vector2(0, 1), Vector2.one,
                new Vector2(10, 0), new Vector2(-10, 0), 24);
            description.rectTransform.pivot = new Vector2(0.5f, 1);
            scroll.viewport = viewport;
            scroll.content = description.rectTransform;

            var barRect = MakeRect("Scrollbar", scrollRoot, new Vector2(1, 0), Vector2.one,
                new Vector2(-12, 0), Vector2.zero);
            barRect.gameObject.AddComponent<Image>().color = new Color(0.3f, 0.17f, 0.06f, 0.25f);
            var handle = MakeRect("Handle", barRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = new Color(0.48f, 0.26f, 0.07f);
            var bar = barRect.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle;
            bar.targetGraphic = handleImage;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            var footer = MakeText("Hint", panel, Vector2.zero, new Vector2(1, 0),
                new Vector2(24, 16), new Vector2(-24, 42), 18);
            footer.text = "아래 → 위 순서 · 마우스 휠로 스크롤";
            footer.alignment = TextAnchor.MiddleLeft;
            gameObject.SetActive(false);
        }

        /// <summary>슬롯 클릭 담당이 버거 기록과 화면용 슬롯 번호(1부터)를 전달한다. null이면 열지 않으며 기록은 읽기만 한다.</summary>
        public void Show(BurgerRecipe burger, int slotNumber)
        {
            if (burger == null) return;
            title.text = "햄버거 재료 · 슬롯 " + slotNumber;
            var text = new StringBuilder("재료별 개수\n");
            var shown = new HashSet<BurgerIngredient>();
            foreach (var ingredient in burger.Layers)
                if (shown.Add(ingredient)) text.Append(BurgerRecipe.GetIngredientName(ingredient)).Append(" × ").Append(burger.CountOf(ingredient)).Append('\n');
            text.Append("\n쌓은 순서 (아래 → 위)\n");
            for (int i = 0; i < burger.Layers.Count; i++)
                text.Append(i + 1).Append(". ").Append(BurgerRecipe.GetIngredientName(burger.Layers[i])).Append(" × 1\n");
            description.text = text.ToString();
            if (!gameObject.activeSelf) CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.OrderPaper);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            FitPanel();
            scroll.verticalNormalizedPosition = 1;
        }

        /// <summary>닫기 버튼 담당이 호출. 상세 창만 숨기며 버거와 재료 정보는 인벤토리에 그대로 보관한다.</summary>
        public void Close() {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Cancel);
        }

        private void LateUpdate()
        {
            if (((RectTransform)transform).rect.size != lastAvailableSize) FitPanel();
        }

        private void FitPanel()
        {
            lastAvailableSize = ((RectTransform)transform).rect.size;
            panel.sizeDelta = Vector2.Min(new Vector2(640, 690), lastAvailableSize * 0.88f);
            Canvas.ForceUpdateCanvases();
            var content = description.rectTransform;
            content.sizeDelta = new Vector2(content.sizeDelta.x, description.preferredHeight + 12);
            Canvas.ForceUpdateCanvases();
        }

        private static RectTransform MakeRect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        private Text MakeText(string name, Transform parent, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax, int size)
        {
            var text = MakeRect(name, parent, min, max, offsetMin, offsetMax).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = new Color(0.21f, 0.1f, 0.03f);
            text.alignment = TextAnchor.UpperLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }

        // 공용 Resources 글꼴은 다른 화면과 공유하므로 여기서 파괴하지 않는다.
    }
}
