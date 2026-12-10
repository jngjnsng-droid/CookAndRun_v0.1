using System;
using System.Collections;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>튜토리얼과 1~5번 오프닝에서 기존 빈 팻말과 공용 글꼴로 시작 제목을 표시한다.</summary>
    public sealed class StageOpeningBanner : MonoBehaviour
    {
        static readonly string[] Titles =
        {
            "새로운 출발",
            "밀린 월세 해결하기",
            "특별한 주문",
            "다가오는 그림자",
            "그림자의 정체",
            "정면 승부"
        };

        static readonly Vector2 BannerSize = new Vector2(570, 142.5f);
        static readonly Vector2 BannerPosition = new Vector2(0, -56);
        const float HoldSeconds = 2.4f;
        const float FadeSeconds = .6f;
        static readonly Color NumberColor = new Color32(170, 22, 12, 255);

        /// <summary>오프닝 프론트가 1920×1080 기준 Canvas의 부모와 0~5 스테이지 번호를 전달한다.
        /// 페이드용 CanvasGroup을 반환하며 클릭을 받거나 진행 상태를 변경하지 않는다.</summary>
        public static CanvasGroup Create(RectTransform parent, int stage)
        {
            var banner = new GameObject($"Stage{stage}Banner", typeof(RectTransform), typeof(CanvasGroup), typeof(RawImage), typeof(StageOpeningBanner));
            var rect = (RectTransform)banner.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = BannerPosition;
            rect.sizeDelta = BannerSize;

            var frame = banner.GetComponent<RawImage>();
            frame.raycastTarget = false;
            var art = Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork")?.stageInfoPanel;
            if (art != null)
            {
                // StageInfo_UI의 빈 팻말에서 위아래 투명 여백만 잘라 기존 테두리 전체를 사용한다.
                var source = art.rect;
                var scale = new Vector2(source.width / 2108f, source.height / 683f);
                var start = source.position + Vector2.Scale(new Vector2(3, 156), scale);
                var size = Vector2.Scale(new Vector2(2076, 383), scale);
                var texture = art.texture;
                frame.texture = texture;
                frame.uvRect = new Rect(start.x / texture.width, start.y / texture.height, size.x / texture.width, size.y / texture.height);
            }
            else frame.enabled = false;

            AddLabel(rect, "StageBannerNumber", $"STAGE {stage}", 24, 28.5f, NumberColor);
            AddLabel(rect, "StageBannerTitle", Titles[stage], 41, -18, DeliveryReadableStyle.Ink);
            var group = banner.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            banner.GetComponent<StageOpeningBanner>().Fit();
            return group;
        }

        /// <summary>오프닝 프론트가 진행 잠금 중 호출한다. 2.4초 유지 후 0.6초에 걸쳐 흐려지고 닫힌다.
        /// keepShowing은 재도전 등으로 팻말을 끝낼 때 false를 반환한다. refresh는 표시 중 매 프레임 호출된다.
        /// 시스템 메뉴 중 경과 시간은 멈추며 진행 잠금은 호출자가 해제한다.</summary>
        public static IEnumerator Present(CanvasGroup banner, Func<bool> keepShowing = null, Action refresh = null)
        {
            banner.alpha = 1;
            banner.gameObject.SetActive(true);
            float elapsed = 0;
            while (banner != null && elapsed < HoldSeconds + FadeSeconds && (keepShowing == null || keepShowing()))
            {
                refresh?.Invoke();
                yield return null;
                if (banner == null) yield break;
                if (!GameplayLoadingBridge.IsSystemMenuOpen) elapsed += Time.unscaledDeltaTime;
                banner.alpha = 1 - Mathf.SmoothStep(0, 1, (elapsed - HoldSeconds) / FadeSeconds);
            }
            if (banner != null) banner.gameObject.SetActive(false);
        }

        static void AddLabel(RectTransform parent, string name, string value, int size, float y, Color color)
        {
            var label = DeliverySharedArtwork.Label(parent, name, value, new Vector2(0, y), new Vector2(495, size + 14), size);
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
        }

        void LateUpdate() => Fit();

        void Fit()
        {
            var parent = (RectTransform)transform.parent;
            if (parent == null || parent.rect.width <= 32) return;
            float scale = Mathf.Min(1f, (parent.rect.width - 32) / BannerSize.x);
            transform.localScale = Vector3.one * scale;
        }
    }
}
