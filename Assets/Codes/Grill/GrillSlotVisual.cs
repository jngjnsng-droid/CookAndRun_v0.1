using UnityEngine;

namespace CookAndRun.Cooking
{
    /// <summary>한 슬롯의 기존 연기 2장과 게이지 3장을 표시한다. 조리/인벤토리 상태는 변경하지 않는다.</summary>
    public sealed class GrillSlotVisual : MonoBehaviour
    {
        private KitchenCookingConfig config;
        private SpriteRenderer smoke, frame, fill;
        private float width, foodWidth, gaugeY, smokeY;
        private PattyState previous;
        private bool observed;
        private float readyFlash;
        internal static readonly Color BurntFrame = new Color(.90f, .46f, .50f);
        /// <summary>설치 담당이 이미지/정렬과 월드 너비·게이지/연기 Y 오프셋을 연결한다. displayWidth 음수는 패티 기본 너비. 상태는 변경하지 않는다.</summary>
        public void Initialize(KitchenCookingConfig settings, int sortingLayer, int order,
            float displayWidth = -1, float gaugeOffsetY = -0.28f, float smokeOffsetY = 0.35f)
        {
            config = settings;
            foodWidth = displayWidth > 0 ? displayWidth : config.pattyWidth;
            width = foodWidth * 1.1f;
            gaugeY = gaugeOffsetY;
            smokeY = smokeOffsetY;
            smoke = Make("Smoke", sortingLayer, order + 1);
            frame = Make("GaugeFrame", sortingLayer, order + 6);
            fill = Make("GaugeFill", sortingLayer, order + 5);
            smoke.enabled = frame.enabled = fill.enabled = false;
        }
        private SpriteRenderer Make(string label, int layer, int order)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(transform, false);
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sortingLayerID = layer;
            renderer.sortingOrder = order;
            return renderer;
        }
        /// <summary>조리 담당이 표시 갱신 시 호출. elapsed/cook/burn은 게임 시간 초, 상태를 읽어 효과만 갱신한다.</summary>
        public void Refresh(PattyState state, double elapsed, float cook, float burn)
        {
            if (config == null) return;
            if (observed && state != previous) {
                if (state == PattyState.Cooked) { readyFlash = Time.unscaledTime + .55f; CookAndRun.Feedback.GameFeedback.BurstWorld(transform.position, CookAndRun.Feedback.GameFeedback.Gold, false, this); }
                if (state == PattyState.Burnt) CookAndRun.Feedback.GameFeedback.BurstWorld(transform.position + Vector3.up * smokeY, new Color(.2f,.18f,.15f), true, this);
            }
            previous = state; observed = true;
            bool occupied = state != PattyState.Empty;
            frame.enabled = fill.enabled = occupied;
            frame.sprite = config.gaugeFrame;
            Fit(frame, width, new Vector3(0, gaugeY, 0));
            float progress = state == PattyState.Cooking ? Mathf.Clamp01((float)elapsed / Mathf.Max(0.01f, cook))
                : state == PattyState.Cooked ? Mathf.Clamp01((float)(elapsed - cook) / Mathf.Max(0.01f, burn)) : 1;
            fill.sprite = state == PattyState.Cooking ? config.gaugeYellow : config.gaugeRed;
            fill.enabled = occupied && progress > 0;
            // 원본 프레임(478×178)의 실제 안쪽 구멍. 채움 Sprite의 투명 여백은 제외한다.
            Vector3 innerCenter = new Vector3(0, gaugeY, 0);
            if (frame.sprite != null)
            {
                Vector2 offset = (new Vector2(239, 88) - frame.sprite.pivot) / frame.sprite.pixelsPerUnit;
                innerCenter = frame.transform.localPosition + Vector3.Scale(
                    new Vector3(offset.x, offset.y, 0), frame.transform.localScale);
            }
            float innerWidth = width * 382f / 478f;
            float innerHeight = width * 52f / 478f;
            Rect visible = state == PattyState.Cooking
                ? new Rect(56, 44, 399, 81) : new Rect(23, 43, 437, 81);
            FitVisibleFill(visible, innerWidth * progress, innerHeight,
                innerCenter + new Vector3(-innerWidth * (1 - progress) / 2, 0, 0));
            // 마지막 25%의 기존 태움 유예 구간만 표시한다. 조리 판정/시간은 바꾸지 않는다.
            bool warning = state == PattyState.Cooked && progress >= .75f;
            frame.color = state == PattyState.Burnt ? BurntFrame : warning ? Color.Lerp(Color.white, new Color(1,.35f,.12f), .5f+.5f*Mathf.Sin(Time.time*10)) :
                Time.unscaledTime < readyFlash ? new Color(1,1,.35f) : Color.white;
            smoke.enabled = state == PattyState.Cooking || state == PattyState.Burnt;
            smoke.sprite = ((int)(Time.time * 4) % 2 == 0) ? config.smokeA : config.smokeB;
            float wave = Mathf.Sin(Time.time * 3f);
            Fit(smoke, foodWidth * 0.25f, new Vector3(wave * 0.035f, smokeY + wave * 0.04f, 0));
            smoke.color = state == PattyState.Burnt ? new Color(.2f,.18f,.15f,.5f+wave*.15f) : new Color(1, 1, 1, 0.55f + wave * 0.15f);
        }
        private void FitVisibleFill(Rect pixels, float targetWidth, float targetHeight, Vector3 center)
        {
            if (fill.sprite == null) { fill.enabled = false; return; }
            float ppu = fill.sprite.pixelsPerUnit;
            var scale = new Vector3(targetWidth * ppu / pixels.width, targetHeight * ppu / pixels.height, 1);
            Vector2 offset = (pixels.center - fill.sprite.pivot) / ppu;
            fill.transform.localScale = scale;
            fill.transform.localPosition = center - Vector3.Scale(new Vector3(offset.x, offset.y, 0), scale);
        }
        private static void Fit(SpriteRenderer renderer, float targetWidth, Vector3 center, float yScale = -1)
        {
            if (renderer.sprite == null) { renderer.enabled = false; return; }
            float scale = targetWidth / Mathf.Max(0.01f, renderer.sprite.bounds.size.x);
            renderer.transform.localScale = new Vector3(scale, yScale < 0 ? scale : yScale, 1);
            renderer.transform.localPosition = center - Vector3.Scale(renderer.sprite.bounds.center, renderer.transform.localScale);
        }
    }
}
