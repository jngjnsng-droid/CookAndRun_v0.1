using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CookAndRun.Presentation
{
    /// <summary>컷신 표시 담당이 기존 Canvas에 붙이는 튜토리얼 스킵 안내와 진행 링.</summary>
    public sealed class CutsceneSkipRing : MonoBehaviour
    {
        const double HoldSeconds = 1.5;
        double startedAt = -1;
        bool armed;
        Image fill;
        Texture2D texture;
        Sprite sprite;

        /// <summary>컷신 화면 구성 시 부모 RectTransform과 표시 글꼴을 전달한다.
        /// 배율은 1920 기준 1이며, 부모가 파괴되면 반환된 링과 임시 이미지도 정리된다.</summary>
        public static CutsceneSkipRing Create(RectTransform parent, Font font, float scale = 1)
        {
            var group = new GameObject("HoldToSkip", typeof(RectTransform)).GetComponent<RectTransform>();
            group.SetParent(parent, false);
            group.anchorMin = group.anchorMax = group.pivot = Vector2.right;
            group.anchoredPosition = new Vector2(-28, 24) * scale;
            group.localScale = Vector3.one * scale;
            var label = new GameObject("TutorialHint", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(group, false);
            label.font = font;
            label.fontSize = 30;
            label.text = "space:skip";
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleRight;
            label.raycastTarget = false;
            group.sizeDelta = new Vector2(Mathf.Ceil(label.preferredWidth) + 46, 44);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = new Vector2(-44, 0);

            var track = new GameObject("SkipProgress", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            track.transform.SetParent(group, false);
            track.rectTransform.anchorMin = track.rectTransform.anchorMax = new Vector2(1, .5f);
            track.rectTransform.anchoredPosition = new Vector2(-16, 0);
            track.rectTransform.sizeDelta = Vector2.one * 32;
            track.color = new Color(1, 1, 1, .48f);
            track.raycastTarget = false;
            var ring = track.gameObject.AddComponent<CutsceneSkipRing>();
            // 투명한 가운데를 유지한 링 Sprite를 바탕과 진행 이미지가 공유한다.
            const int size = 64;
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float r = new Vector2(i % size - 31.5f, i / size - 31.5f).magnitude;
                float alpha = Mathf.Clamp01(Mathf.Min(31.5f - r, r - 23));
                pixels[i] = new Color(1, 1, 1, alpha);
            }
            ring.texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            ring.texture.SetPixels32(pixels);
            ring.texture.Apply(false, true);
            ring.sprite = Sprite.Create(ring.texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            track.sprite = ring.sprite;
            ring.fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            ring.fill.transform.SetParent(track.transform, false);
            ring.fill.rectTransform.anchorMin = Vector2.zero;
            ring.fill.rectTransform.anchorMax = Vector2.one;
            ring.fill.rectTransform.offsetMin = ring.fill.rectTransform.offsetMax = Vector2.zero;
            ring.fill.sprite = ring.sprite;
            ring.fill.type = Image.Type.Filled;
            ring.fill.fillMethod = Image.FillMethod.Radial360;
            ring.fill.fillOrigin = (int)Image.Origin360.Top;
            ring.fill.fillClockwise = true;
            ring.fill.fillAmount = 0;
            ring.fill.raycastTarget = false;
            ring.SetVisible(false);
            return ring;
        }

        /// <summary>컷신이 매 프레임 재생 중이면 true를 전달한다. 시스템 메뉴에서는 안내와 진행을 초기화한다.
        /// Space를 실제 시간 1.5초 연속으로 누른 순간에만 true를 반환한다.</summary>
        public bool PollWhile(bool playing)
        {
            bool visible = playing && !GameplayLoadingBridge.IsSystemMenuOpen;
            SetVisible(visible);
            return visible && Poll();
        }

        bool Poll()
        {
            var space = Keyboard.current?.spaceKey;
            if (space == null || !space.isPressed)
            {
                armed = space != null;
                ResetProgress();
                return false;
            }
            if (!armed) return false;
            double now = Time.unscaledTimeAsDouble;
            if (startedAt < 0 || space.wasReleasedThisFrame) startedAt = now;
            fill.fillAmount = Mathf.Clamp01((float)((now - startedAt) / HoldSeconds));
            if (fill.fillAmount < 1) return false;
            armed = false;
            return true;
        }

        /// <summary>연출 종료나 전환 시 false로 숨긴다. 누르고 있던 시간도 초기화된다. 반환값 없음.</summary>
        public void SetVisible(bool visible) => transform.parent.gameObject.SetActive(visible);

        void ResetProgress()
        {
            startedAt = -1;
            if (fill != null) fill.fillAmount = 0;
        }

        void OnDisable()
        {
            armed = false;
            ResetProgress();
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            armed = false;
            ResetProgress();
        }

        void OnDestroy()
        {
            if (sprite != null) Destroy(sprite);
            if (texture != null) Destroy(texture);
        }
    }
}
