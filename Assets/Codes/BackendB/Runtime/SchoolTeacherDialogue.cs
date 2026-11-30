using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>학교 경고 대사 표시 전용. 주문서와 상호작용 UI가 배치된 다음 실제 영역을 읽는다.</summary>
    [DefaultExecutionOrder(22000)]
    public sealed class SchoolTeacherDialogue : MonoBehaviour
    {
        const float HoldSeconds = 1.65f;
        const float FadeSeconds = .28f;
        SchoolDeliveryController school;
        RectTransform panel, root;
        CanvasGroup group;
        Text line;
        float shownAt;

        internal void Initialize(SchoolDeliveryController owner)
        {
            school = owner;
            panel = (RectTransform)transform;
            root = (RectTransform)transform.parent;
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * .5f;
            DeliverySharedArtwork.Panel(gameObject);
            GetComponent<Image>().raycastTarget = false;
            group = GetComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            line = DeliverySharedArtwork.Label(transform, "Line", "", Vector2.zero, Vector2.zero, 24);
            line.alignment = TextAnchor.MiddleCenter;
            line.resizeTextForBestFit = true;
            line.resizeTextMinSize = 16;
            line.resizeTextMaxSize = 24;
            line.rectTransform.anchorMin = Vector2.zero;
            line.rectTransform.anchorMax = Vector2.one;
            line.rectTransform.offsetMin = new Vector2(16, 8);
            line.rectTransform.offsetMax = new Vector2(-16, -8);
            Hide();
        }

        internal void Show(string words)
        {
            line.text = words;
            shownAt = Time.time;
            group.alpha = 1f;
            gameObject.SetActive(true);
            // 경고가 다른 컴포넌트의 LateUpdate에서 오므로 첫 프레임 위치를 즉시 정한다.
            RefreshLayout();
        }

        internal void Hide() => gameObject.SetActive(false);

        void LateUpdate()
        {
            float age = Time.time - shownAt;
            if (age >= HoldSeconds + FadeSeconds)
            {
                Hide();
                return;
            }
            group.alpha = 1f - Mathf.SmoothStep(0f, 1f, (age - HoldSeconds) / FadeSeconds);
            RefreshLayout();
        }

        void RefreshLayout()
        {
            Rect area = root.rect;
            if (area.width <= 32f || area.height <= 32f) return;
            var size = new Vector2(Mathf.Min(326f, area.width - 32f), 54f);
            panel.sizeDelta = size;
            var obstacles = DeliveryUiLayout.HudObstacles(root);
            DeliveryUiLayout.Reserve(obstacles, school.warning.rectTransform, root, 8f);
            var light = school.ApproachLight.Panel;
            DeliveryUiLayout.Reserve(obstacles, light, root);
            DeliveryUiLayout.Reserve(obstacles, school.choicePanel.transform as RectTransform, root);
            DeliveryUiLayout.Reserve(obstacles, school.delivery.view.SchoolMethodsPanel, root);
            DeliveryUiLayout.Reserve(obstacles, school.delivery.SchoolPaymentPanel, root);
            var bounds = DeliveryUiLayout.Bounds(light, root);
            var preferred = new Vector2(bounds.xMax - size.x * .5f, bounds.yMin - 14f - size.y * .5f);
            panel.anchoredPosition = DeliveryUiLayout.Place(area, size, preferred, obstacles) - area.center;
        }
    }
}
