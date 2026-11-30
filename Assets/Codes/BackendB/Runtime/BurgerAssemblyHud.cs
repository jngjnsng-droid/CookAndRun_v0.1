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
        /// <summary>공용 주문창 배치 담당이 읽는 도구막대 하단 기준. 조립 완료/뒤로 버튼 아래에 주문창을 놓는다.</summary>
        public RectTransform ToolbarBottom => backButtonRect;

        Transform ingredientBoard;
        Vector3 ingredientEdge;
        /// <summary>조립 컨트롤러가 시작 시 배경과 가장 높은 재료 통의 월드 위치를 연결한다. 표시 전용이다.</summary>
        public void BindIngredientEdge(Transform board, Vector3 worldPosition)
        {
            ingredientBoard = board;
            ingredientEdge = board.InverseTransformPoint(worldPosition);
        }

        internal float IngredientTopIn(RectTransform hud)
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
        private RectTransform canvasRect, draftControls;
        private Vector2 finishSize, backSize;
        private Stage1HUD sharedHud;
        private Flow flow;
        private bool UsesNeighborhoodLayout => Stage1Run.Instance?.StageNumber is 3 or 4;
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
            // 주택가 주문판은 도구막대와 나란히 배치한다.
            if (!UsesNeighborhoodLayout) sharedHud?.RefreshResponsiveLayout();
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

            if (draftControls == null) draftControls = transform.Find("BurgerDraftControls") as RectTransform;
            float headerBottom = stagePanel.enabled ? padding + rect.rect.height : padding;
            if (sharedHud != null && sharedHud.HeaderRect != null)
                headerBottom = Mathf.Max(headerBottom, area.yMax - InCanvas(sharedHud.HeaderRect).yMin);
            if (sharedHud != null && sharedHud.orders != null && sharedHud.orders.gameObject.activeInHierarchy)
                headerBottom = Mathf.Max(headerBottom, area.yMax - InCanvas((RectTransform)sharedHud.orders.transform).yMin);

            // 헤더 아래 한 줄: 초안/되돌리기 | 완성/뒤로. 좁은 화면은 행동 버튼만 다음 줄로 보낸다.
            float available = area.width - padding * 2;
            float layoutLeft=padding;
            if(sharedHud!=null && UsesNeighborhoodLayout && sharedHud.ordersPanel.activeInHierarchy) {
                float beside=InCanvas((RectTransform)sharedHud.ordersPanel.transform).xMax-area.xMin+ButtonGap;
                if(area.width-beside-padding>=160){layoutLeft=beside;available=area.width-layoutLeft-padding;}
            }
            bool tutorialToolbar = Stage1Run.Instance?.IsTutorial == true && DeliveryUiLayout.GuideCard != null &&
                (DeliveryUiLayout.Visible(DeliveryUiLayout.GuideCard) || Stage1HUD.ReadingChefDialogue);
            if (tutorialToolbar)
            {
                // 한 버거만 연습하는 조립대에서는 완성·뒤로 버튼을 상단 설명 오른쪽에 모은다.
                layoutLeft = InCanvas(DeliveryUiLayout.GuideCard).xMax - area.xMin + ButtonGap;
                available = Mathf.Max(1, area.width - layoutLeft - padding);
            }
            float rowHeight = Mathf.Clamp(area.height * .065f, 36, 54);
            rowHeight=Mathf.Min(rowHeight,(available-ButtonGap)/(finishSize.x/finishSize.y+backSize.x/backSize.y));
            bool studioToolbar = Stage1Run.Instance != null && Stage1Run.Instance.IsStudio && area.width >= area.height;
            if (studioToolbar)
            {
                // 결승 조립대에서는 초안 네 칸과 완료·뒤로를 한 줄에 두어 주문서를 읽을 높이를 남긴다.
                float ratios = 18 + finishSize.x / finishSize.y + backSize.x / backSize.y;
                rowHeight = Mathf.Min(rowHeight, (available - 2 * ButtonGap) / ratios);
            }
            var finish = new Vector2(rowHeight * finishSize.x / finishSize.y, rowHeight);
            var back = new Vector2(rowHeight * backSize.x / backSize.y, rowHeight);
            float actionsWidth = finish.x + ButtonGap + back.x;
            bool compact = !studioToolbar && (tutorialToolbar || area.width < area.height || available - actionsWidth - ButtonGap < 520);
            float toolbarTop = headerBottom + ButtonGap;
            float draftWidth = compact ? available : Mathf.Min(available - actionsWidth - ButtonGap, rowHeight * 20);
            float toolbarLeft = compact ? layoutLeft : layoutLeft+(available-draftWidth-ButtonGap-actionsWidth)*.5f;
            if (draftControls != null) Place(draftControls, new Vector2(draftWidth, rowHeight), toolbarLeft, toolbarTop);
            float actionTop = toolbarTop + (compact && draftControls != null ? rowHeight + ButtonGap : 0);
            float actionLeft = compact ? layoutLeft + (available - actionsWidth) * .5f : toolbarLeft + draftWidth + ButtonGap;
            Place(finishButtonRect, finish, actionLeft, actionTop);
            Place(backButtonRect, back, actionLeft + finish.x + ButtonGap, actionTop);

            // F/마우스 안내도 이 배치가 소유한다. 재료를 바꿀 때 안내가 버튼 사이로 이동하지 않는다.
            if (ingredientPrompt != null && ingredientPrompt.sprite != null) {
                bool orderOpen=Stage1Run.Instance!=null && !UsesNeighborhoodLayout && sharedHud!=null && sharedHud.ordersPanel.activeSelf;
                ingredientPrompt.gameObject.SetActive(!orderOpen);
                float promptAspect = ingredientPrompt.sprite.rect.width / ingredientPrompt.sprite.rect.height;
                float promptWidth = Mathf.Min(320, available, rowHeight * promptAspect);
                Place(ingredientPrompt.rectTransform, new Vector2(promptWidth, promptWidth / promptAspect),
                    layoutLeft+(available - promptWidth) * .5f, actionTop + rowHeight + ButtonGap);
            }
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
