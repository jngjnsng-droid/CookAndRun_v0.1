using CookAndRun.Delivery;
using UnityEngine;
using UnityEngine.UI;
using Flow = CookAndRun.Progression.GameFlowController;

namespace CookAndRun.Cooking
{
    /// <summary>공용 HUD는 그대로 표시하고 조립 완료·뒤로가기 버튼을 배치한다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Canvas)), DefaultExecutionOrder(10010)]
    public sealed class BurgerAssemblyHud : MonoBehaviour
    {
        [SerializeField] private RectTransform finishButtonRect, backButtonRect;
        [SerializeField] private Image stagePanel, ingredientPrompt;
        [SerializeField] private Text stageValue;
        /// <summary>공용 HUD 표시 담당이 읽는다. 조립 화면이 활성화된 동안에만 현재 화면을 반환한다.</summary>
        public static BurgerAssemblyHud Active { get; private set; }
        /// <summary>공용 주문창 배치 담당이 읽는 도구막대 하단 기준. 조립 완료/뒤로 버튼 아래에 주문창을 놓는다.</summary>
        public RectTransform ToolbarBottom => backButtonRect;
        /// <summary>HUD 배치 담당 읽기: 조립 완성 버튼 영역. 튜토리얼 주문창이 이 버튼 왼쪽까지만 펼쳐지도록 매 배치마다 읽는다.</summary>
        public RectTransform FinishButton => finishButtonRect;

        Transform ingredientBoard;
        Vector3 ingredientEdge;
        /// <summary>조립 시작 시 배경과 재료 통 상단의 월드 좌표를 연결한다. 표시 전용이다.</summary>
        public void BindIngredientEdge(Transform board, Vector3 trayTop)
        {
            ingredientBoard = board;
            ingredientEdge = board.InverseTransformPoint(trayTop);
        }

        /// <summary>HUD·튜토리얼 안내 배치 담당 읽기: 재료 통 윗변이 hud 상단에서 떨어진 거리(hud UI 단위).
        /// 조립 화면이 없거나 카메라를 찾지 못하면 hud 높이의 43%를 반환한다. 조립 상태는 변경하지 않는다.</summary>
        public float IngredientTopIn(RectTransform hud)
        {
            var camera = Camera.main;
            if (ingredientBoard != null && camera != null)
            {
                var screen = camera.WorldToScreenPoint(ingredientBoard.TransformPoint(ingredientEdge));
                var ui = hud.GetComponentInParent<Canvas>().rootCanvas;
                var uiCamera = ui.renderMode == RenderMode.ScreenSpaceOverlay ? null : ui.worldCamera;
                if (screen.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, screen, uiCamera, out var point))
                    return hud.rect.yMax - point.y;
            }
            return hud.rect.height * .43f;
        }

        private const float Padding = 24, ButtonGap = 12;
        private Canvas canvas;
        private RectTransform canvasRect;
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
            DeliveryReadableStyle.TextStyle(stageValue);
            if (ingredientPrompt != null) ingredientPrompt.gameObject.SetActive(false);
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
            sharedHud?.RefreshResponsiveLayout();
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
            if (session.StudioRace != null)
                stageValue.text = $"STAGE 5   대기실 배달 {session.StudioRace.CompletedRooms} / {CookAndRun.Progression.Stage5DeliveryRace.RoomCount}";
            else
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
            float width = 400 * Mathf.Max(.05f, Mathf.Min(1, (area.width - 32) / 1416));
            float aspect = stagePanel.sprite.rect.width / stagePanel.sprite.rect.height;
            var rect = stagePanel.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
            rect.sizeDelta = new Vector2(width, width / aspect);
            rect.anchoredPosition = new Vector2(0, -padding);
            FitStageText();

            float headerBottom = stagePanel.enabled ? padding + rect.rect.height : padding;
            if (sharedHud != null && sharedHud.HeaderRect != null)
                headerBottom = Mathf.Max(headerBottom, area.yMax - InCanvas(sharedHud.HeaderRect).yMin);
            if (sharedHud != null && sharedHud.orders != null && sharedHud.orders.gameObject.activeInHierarchy)
                headerBottom = Mathf.Max(headerBottom, area.yMax - InCanvas((RectTransform)sharedHud.orders.transform).yMin);

            float available = area.width - padding * 2;
            float ratios = finishSize.x / finishSize.y + backSize.x / backSize.y;
            float rowHeight = Mathf.Min(Mathf.Clamp(area.height * .059f, 32, 48), (available - ButtonGap) / ratios);
            var finish = new Vector2(rowHeight * finishSize.x / finishSize.y, rowHeight);
            var back = new Vector2(rowHeight * backSize.x / backSize.y, rowHeight);
            float toolbarTop = headerBottom + ButtonGap;
            float actionLeft = area.width - padding - finish.x - back.x - ButtonGap;
            Place(finishButtonRect, finish, actionLeft, toolbarTop);
            Place(backButtonRect, back, actionLeft + finish.x + ButtonGap, toolbarTop);
        }
        private static void Place(RectTransform rect, Vector2 size, float left, float top)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(left, -top);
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
