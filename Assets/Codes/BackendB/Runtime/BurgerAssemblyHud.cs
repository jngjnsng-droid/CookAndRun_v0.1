using CookAndRun.Delivery;
using UnityEngine;
using UnityEngine.UI;
using Flow = CookAndRun.Progression.GameFlowController;

namespace CookAndRun.Cooking
{
    /// <summary>공용 HUD는 그대로 표시하고, 완료·뒤로가기와 기존 초안 버튼의 배치만 맞춘다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Canvas)), DefaultExecutionOrder(10010)]
    public sealed class BurgerAssemblyHud : MonoBehaviour
    {
        [SerializeField] private RectTransform finishButtonRect, backButtonRect;
        [SerializeField] private Image stagePanel, ingredientPrompt;
        [SerializeField] private Text stageValue;
        /// <summary>공용 HUD 표시 담당이 읽는다. 조립 화면이 활성화된 동안에만 현재 화면을 반환한다.</summary>
        public static BurgerAssemblyHud Active { get; private set; }

        private const float Padding = 24, ButtonGap = 24;
        private Canvas canvas;
        private RectTransform canvasRect, draftControls;
        private Vector2 finishSize, backSize;
        private Stage1HUD sharedHud;
        private Flow flow;
        private readonly Vector3[] corners = new Vector3[4];

        private void Awake()
        {
            canvas = GetComponent<Canvas>();
            canvasRect = (RectTransform)transform;
            finishSize = finishButtonRect.sizeDelta;
            backSize = backButtonRect.sizeDelta;
            stagePanel.preserveAspect = true;
            stagePanel.raycastTarget = stageValue.raycastTarget = false;
            if (ingredientPrompt != null) ingredientPrompt.raycastTarget = false;
            DeliveryReadableStyle.TextStyle(stageValue);
        }
        private void OnEnable()
        {
            Active = this;
            BindFlow();
        }
        private void LateUpdate()
        {
            if (flow != Flow.Instance) BindFlow();
            if (sharedHud == null) sharedHud = FindFirstObjectByType<Stage1HUD>();
            RefreshStage();
            RefreshLayout();
        }
        private void BindFlow()
        {
            if (flow != null) flow.Changed -= RefreshStage;
            flow = Flow.Instance;
            if (flow != null) flow.Changed += RefreshStage;
            RefreshStage();
        }
        private void RefreshStage()
        {
            // 주방에서 이어진 화면에서는 중앙의 공용 스테이지 패널 하나만 사용한다.
            bool visible = (sharedHud == null || !sharedHud.HasStagePanel) && flow != null && flow.Session != null;
            stagePanel.enabled = stageValue.enabled = visible;
            if (!visible) return;
            var session = flow.Session;
            stageValue.text = session.CurrentRules.HasTimeLimit
                ? $"STAGE {session.ChapterNumber}   수익 {session.ChapterRevenue:N0} / {session.CurrentRules.RevenueTarget:N0}원"
                : $"STAGE {session.ChapterNumber} · 튜토리얼";
            FitStageText();
        }
        private void RefreshLayout()
        {
            Rect area = canvasRect.rect;
            if (area.width <= 0 || area.height <= 0) return;
            float padding = Mathf.Min(Padding, area.width * .05f, area.height * .05f);
            float scale = Mathf.Max(.05f, Mathf.Min(1, area.width * .25f / finishSize.x,
                (area.height - padding * 2 - 56) / (finishSize.y + ButtonGap + backSize.y)));
            float buttonTop = padding;
            if (sharedHud != null) {
                if (sharedHud.HeaderRect != null)
                    buttonTop = Mathf.Max(buttonTop, area.yMax - InCanvas(sharedHud.HeaderRect).yMin + 12);
                if (sharedHud.orders != null && sharedHud.orders.gameObject.activeInHierarchy) {
                    Rect order = InCanvas((RectTransform)sharedHud.orders.transform);
                    float left = area.xMax - padding - finishSize.x * scale;
                    if (order.xMax > left) buttonTop = Mathf.Max(buttonTop, area.yMax - order.yMin + 12);
                }
            }
            PlaceButton(finishButtonRect, finishSize * scale, padding, buttonTop);
            PlaceButton(backButtonRect, backSize * scale, padding, buttonTop + (finishSize.y + ButtonGap) * scale);

            float width = 400 * Mathf.Max(.05f, Mathf.Min(1, (area.width - 32) / 1416));
            float aspect = stagePanel.sprite.rect.width / stagePanel.sprite.rect.height;
            var rect = stagePanel.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
            rect.sizeDelta = new Vector2(width, width / aspect);
            rect.anchoredPosition = new Vector2(0, -padding);
            FitStageText();

            if (draftControls == null) draftControls = transform.Find("BurgerDraftControls") as RectTransform;
            if (draftControls == null) return;
            float headerBottom = padding + rect.rect.height;
            if (sharedHud != null && sharedHud.HeaderRect != null)
                headerBottom = area.yMax - InCanvas(sharedHud.HeaderRect).yMin;
            float top = Mathf.Max(headerBottom, buttonTop + (finishSize.y + ButtonGap + backSize.y) * scale) + 12;
            draftControls.anchorMin = new Vector2(0, 1);
            draftControls.anchorMax = Vector2.one;
            draftControls.pivot = new Vector2(.5f, 1);
            draftControls.anchoredPosition = new Vector2(0, -top);
            draftControls.sizeDelta = new Vector2(-padding * 2, Mathf.Min(44, area.height * .12f));
        }
        private static void PlaceButton(RectTransform rect, Vector2 size, float padding, float top)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(-padding, -top);
        }
        private Rect InCanvas(RectTransform target)
        {
            target.GetWorldCorners(corners);
            var source = target.GetComponentInParent<Canvas>();
            Camera from = source != null && source.renderMode != RenderMode.ScreenSpaceOverlay ? source.worldCamera : null;
            Camera to = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, RectTransformUtility.WorldToScreenPoint(from, corners[0]), to, out var min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, RectTransformUtility.WorldToScreenPoint(from, corners[2]), to, out var max);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        private void FitStageText()
        {
            if (stageValue.font == null || stageValue.rectTransform.rect.width <= 4) return;
            stageValue.resizeTextForBestFit = false;
            stageValue.horizontalOverflow = HorizontalWrapMode.Overflow;
            stageValue.verticalOverflow = VerticalWrapMode.Truncate;
            int maximum = Mathf.Max(1, Mathf.Min(26, Mathf.FloorToInt(stageValue.rectTransform.rect.height * .85f)));
            var settings = stageValue.GetGenerationSettings(Vector2.zero);
            settings.fontSize = maximum; settings.resizeTextForBestFit = false;
            float preferred = stageValue.cachedTextGeneratorForLayout.GetPreferredWidth(stageValue.text, settings) / stageValue.pixelsPerUnit;
            float height = stageValue.cachedTextGeneratorForLayout.GetPreferredHeight(stageValue.text, settings) / stageValue.pixelsPerUnit;
            float fit = Mathf.Min(1, (stageValue.rectTransform.rect.width - 4) / Mathf.Max(1, preferred),
                (stageValue.rectTransform.rect.height - 2) / Mathf.Max(1, height));
            stageValue.fontSize = Mathf.Max(1, Mathf.FloorToInt(maximum * fit));
        }
        private void OnDisable()
        {
            if (Active == this) Active = null;
            if (flow != null) flow.Changed -= RefreshStage;
            flow = null;
        }
    }
}
