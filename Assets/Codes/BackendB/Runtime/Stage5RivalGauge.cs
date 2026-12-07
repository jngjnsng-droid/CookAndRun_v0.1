using CookAndRun.Delivery;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Flow = CookAndRun.Progression.GameFlowController;

namespace CookAndRun.Stage5
{
    /// <summary>결승의 우측 세로 게이지. A의 Changed를 구독해 현재 진행률을 읽고, 비활성화 시 해제한다.</summary>
    public sealed class Stage5RivalGauge : MonoBehaviour
    {
        Image fill;
        Text label;
        Canvas canvas;
        Flow flow;
        RectTransform marker;
        float trackHeight, markerHeight;
        int displayedPercent = -1;
        readonly System.Collections.Generic.List<Sprite> ownedSprites = new System.Collections.Generic.List<Sprite>();
        /// <summary>HUD 배치 담당 읽기: 현재 씬의 결승 우측 게이지 영역. 주문창이 게이지를 가리지 않도록 오른쪽 한계로만 사용한다.
        /// 결승이 아니거나 게이지가 아직 만들어지지 않았으면 null이며, 진행률·판정은 읽거나 바꾸지 않는다.</summary>
        internal static RectTransform VisiblePanel { get; private set; }
        RectTransform panelRect;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; }
        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            var flow = Flow.Instance;
            bool practice = scene.name == "Stage5_Delivery_Practice";
            if (!practice && (flow == null || !flow.HasRun || flow.Session.StudioRace == null ||
                (!GameplayLoadingBridge.IsKitchenScene(scene.name) && scene.name != "Making_Burger" &&
                 scene.name != Stage1Run.Instance?.DeliveryScene))) return;
            var go = new GameObject("Stage5 Rival Progress"); SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<Stage5RivalGauge>();
        }
        void OnEnable()
        {
            flow = gameObject.scene.name == "Stage5_Delivery_Practice" ? Flow.EnsureExists() : Flow.Instance;
            if (flow != null) { flow.Changed += Refresh; Refresh(); }
        }
        void Start()
        {
            var root = new GameObject("Rival Progress Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = GameplayLoadingBridge.IsStage5DeliveryScene(gameObject.scene.name) ? 65 : 15; canvas.pixelPerfect = true;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var panel = Rect("사장 진행도", root.transform, new Vector2(1, .5f), new Vector2(-64, 0), new Vector2(168, 504));
            panelRect = panel; VisiblePanel = panel;
            var frame = panel.gameObject.AddComponent<Image>(); frame.raycastTarget = false;
            frame.sprite = LoadSprite("RivalGaugeFrameV2", new UnityEngine.Rect(0, 0, 1, 1));
            // 사용자 원본 724×2172 안의 어두운 트랙/명패 좌표. 원화 여백과 비율은 그대로 유지한다.
            var track = SourceRect("게이지 배경", panel, new UnityEngine.Rect(280, 240, 164, 1500));
            trackHeight = track.sizeDelta.y;
            fill = Rect("게이지 채움", track, Vector2.one * .5f, Vector2.zero, track.sizeDelta).gameObject.AddComponent<Image>();
            // 원화에서 측정한 불투명 영역. 임포트 해상도에 맞춰 잘라 씬을 오갈 때마다 모든 픽셀을 읽는 비용을 없앤다.
            fill.raycastTarget = false; fill.sprite = LoadSprite("RivalGaugeFillV2",
                new UnityEngine.Rect(282f / 724, 123f / 2172, 160f / 724, 1880f / 2172));
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Vertical; fill.fillOrigin = (int)Image.OriginVertical.Bottom;
            var face = LoadSprite("RivalGaugeFaceV2",
                new UnityEngine.Rect(320f / 1254, 221f / 1254, 602f / 1254, 841f / 1254));
            float width = panel.sizeDelta.x * 220 / 724;
            markerHeight = face != null ? width * face.rect.height / face.rect.width : 0;
            marker = Rect("사장 얼굴", track, new Vector2(.5f, 0), Vector2.zero, new Vector2(width, markerHeight));
            marker.pivot = new Vector2(.5f, 0);
            var icon = marker.gameObject.AddComponent<Image>(); icon.sprite = face; icon.raycastTarget = false;
            icon.enabled = face != null;
            // 명패의 밝은 안쪽에 여백을 확보하고 100%도 테두리 안에 들어가도록 맞춘다.
            label = SourceRect("진행도 글자", panel, new UnityEngine.Rect(228, 1794, 268, 80)).gameObject.AddComponent<Text>();
            label.font = DeliveryReadableStyle.GameFont; label.fontSize = 18; label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10; label.resizeTextMaxSize = 18; label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter; label.alignByGeometry = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate; label.raycastTarget = false;
            label.color = new Color(.23f, .10f, .025f);
            Refresh();
        }
        static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor; rect.anchoredPosition = pos; rect.sizeDelta = size; return rect;
        }
        static RectTransform SourceRect(string name, RectTransform parent, UnityEngine.Rect pixels)
        {
            var scale = new Vector2(parent.sizeDelta.x / 724, parent.sizeDelta.y / 2172);
            return Rect(name, parent, Vector2.one * .5f, Vector2.Scale(pixels.center, scale) - parent.sizeDelta * .5f,
                Vector2.Scale(pixels.size, scale));
        }
        Sprite LoadSprite(string name, UnityEngine.Rect uv)
        {
            var texture = Resources.Load<Texture2D>("Stage5/" + name);
            if (texture == null) { Debug.LogError("Stage5 게이지 원본 누락: " + name, this); return null; }
            var bounds = UnityEngine.Rect.MinMaxRect(Mathf.Round(uv.xMin * texture.width),
                Mathf.Round(uv.yMin * texture.height), Mathf.Round(uv.xMax * texture.width),
                Mathf.Round(uv.yMax * texture.height));
            var sprite = Sprite.Create(texture, bounds, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            sprite.name = name; ownedSprites.Add(sprite); return sprite;
        }
        void Refresh()
        {
            if (canvas == null || flow == null) return;
            canvas.enabled = flow.HasRun && flow.Session.StudioRace != null && flow.Session.State == SessionState.Playing &&
                !flow.IsSwitchingScene && flow.Session.LoadingDepth == 0;
            RenderProgress((float)flow.Session.RivalProgress01);
        }
        void RenderProgress(float progress)
        {
            float p = Mathf.Clamp01(progress);
            fill.fillAmount = p;
            marker.anchoredPosition = new Vector2(0, Mathf.Clamp(trackHeight * p - 1, 0, trackHeight - markerHeight));
            int percent = Mathf.FloorToInt(p * 100);
            if (displayedPercent != percent)
            {
                displayedPercent = percent;
                label.text = percent + "%";
            }
        }
        void OnDisable() { if (flow != null) flow.Changed -= Refresh; }
        void OnDestroy()
        {
            if (VisiblePanel == panelRect) VisiblePanel = null;
            foreach (var sprite in ownedSprites) if (sprite != null) Destroy(sprite);
        }
    }
}
