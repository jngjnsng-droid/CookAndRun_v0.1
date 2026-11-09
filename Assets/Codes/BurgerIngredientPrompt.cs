using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Cooking
{
    /// <summary>선택 중에 재료 추가 안내를 표시한다. 공용 조립 HUD에서는 정렬된 도구 모음 아래에 두며 선택·조립 상태와 입력은 변경하지 않는다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Image))]
    public sealed class BurgerIngredientPrompt : MonoBehaviour
    {
        [SerializeField] private BurgerAssemblyController assembly;
        private Image prompt;
        private RectTransform promptRect, parentRect;
        private Canvas canvas;
        private LineRenderer highlight;
        private BurgerAssemblyHud assemblyHud;
        private const float PreferredWidth = 320, Gap = 14, Margin = 12;

        private void Awake()
        {
            prompt = GetComponent<Image>();
            prompt.raycastTarget = false;
            prompt.preserveAspect = true;
            promptRect = (RectTransform)transform;
            parentRect = transform.parent as RectTransform;
            canvas = GetComponentInParent<Canvas>();
            assemblyHud = GetComponentInParent<BurgerAssemblyHud>();
        }

        private void OnEnable() { Canvas.preWillRenderCanvases += RefreshPosition; }
        private void OnDisable()
        {
            Canvas.preWillRenderCanvases -= RefreshPosition;
            if (prompt != null) prompt.enabled = false;
        }

        private void RefreshPosition()
        {
            if (prompt == null) return;
            if (assembly == null || assembly.HasTutorialPlan || !assembly.isActiveAndEnabled || prompt.sprite == null || parentRect == null || canvas == null)
            { prompt.enabled = false; return; }
            if (highlight == null) highlight = assembly.GetComponentInChildren<LineRenderer>(true);
            Camera sceneCamera = Camera.main;
            if (highlight == null || !highlight.enabled || !highlight.gameObject.activeInHierarchy || sceneCamera == null)
            { prompt.enabled = false; return; }

            // 조립 HUD가 있는 화면은 버튼과 안내를 함께 배치한다. 렌더 직전에 별도로 덮어쓰지 않는다.
            if (assemblyHud != null) { prompt.enabled = true; return; }

            // 이미 갱신된 실제 하이라이트 외곽을 읽어 키보드·마우스 선택을 같은 방식으로 따라간다.
            Bounds bounds = highlight.bounds;
            Vector3 screen = sceneCamera.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
            if (screen.z <= 0) { prompt.enabled = false; return; }
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screen, uiCamera, out Vector2 point))
            { prompt.enabled = false; return; }

            Rect area = parentRect.rect;
            float bottom = Mathf.Max(point.y + Gap, area.yMin + Margin);
            float availableHeight = area.yMax - Margin - bottom;
            float availableWidth = area.width - Margin * 2;
            if (availableHeight <= 0 || availableWidth <= 0) { prompt.enabled = false; return; }
            float aspect = prompt.sprite.rect.width / prompt.sprite.rect.height;
            float width = Mathf.Min(PreferredWidth, Mathf.Min(availableWidth, availableHeight * aspect));
            float height = width / aspect;
            float x = Mathf.Clamp(point.x, area.xMin + Margin + width / 2, area.xMax - Margin - width / 2);
            promptRect.sizeDelta = new Vector2(width, height);
            // 아래 중앙 피벗으로 간격을 유지하고, 좁은 화면에서도 안내 전체가 화면 안에 들어가게 한다.
            promptRect.localPosition = new Vector3(x, bottom, 0);
            prompt.enabled = true;
        }
    }
}
