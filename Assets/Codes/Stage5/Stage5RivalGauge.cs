using CookAndRun.Delivery;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Stage5
{
    /// <summary>프론트 전용 우측 세로 게이지. 진행 계산/승패/재화 변경 없이 A의 현재 값을 표시한다.</summary>
    public sealed class Stage5RivalGauge : MonoBehaviour
    {
        Image fill;
        Text label;
        Canvas canvas;
        RectTransform marker;
        float trackHeight, markerHeight;
        readonly System.Collections.Generic.List<Sprite> ownedSprites = new System.Collections.Generic.List<Sprite>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; }
        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (GameplayLoadingBridge.BusinessFlow == null || !GameplayLoadingBridge.BusinessFlow.Stage5Mode ||
                (!GameplayLoadingBridge.IsStage5KitchenScene(scene.name) && scene.name != "Making_Burger" && scene.name != "Stage1_Delivery")) return;
            var go = new GameObject("Stage5 Rival Progress"); SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<Stage5RivalGauge>();
        }
        void OnEnable() { var flow = GameplayLoadingBridge.BusinessFlow; flow.Changed += Refresh; }
        void Start()
        {
            var root = new GameObject("Rival Progress Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 15; canvas.pixelPerfect = true;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var panel = Rect("사장 진행도", root.transform, new Vector2(1, .5f), new Vector2(-64, 0), new Vector2(168, 504));
            var frame = panel.gameObject.AddComponent<Image>(); frame.raycastTarget = false;
            frame.sprite = LoadSprite("RivalGaugeFrameV2", false);
            // 사용자 원본 724×2172 안의 어두운 트랙/명패 좌표. 원화 여백과 비율은 그대로 유지한다.
            var track = SourceRect("게이지 배경", panel, new UnityEngine.Rect(280, 240, 164, 1500));
            trackHeight = track.sizeDelta.y;
            fill = Rect("게이지 채움", track, Vector2.one * .5f, Vector2.zero, track.sizeDelta).gameObject.AddComponent<Image>();
            fill.raycastTarget = false; fill.sprite = LoadSprite("RivalGaugeFillV2", true);
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Vertical; fill.fillOrigin = (int)Image.OriginVertical.Bottom;
            var face = LoadSprite("RivalGaugeFaceV2", true);
            float width = panel.sizeDelta.x * 220 / 724;
            markerHeight = width * face.rect.height / face.rect.width;
            marker = Rect("사장 얼굴", track, new Vector2(.5f, 0), Vector2.zero, new Vector2(width, markerHeight));
            marker.pivot = new Vector2(.5f, 0);
            var icon = marker.gameObject.AddComponent<Image>(); icon.sprite = face; icon.raycastTarget = false;
            // 명패의 밝은 안쪽에 여백을 확보하고 100%도 테두리 안에 들어가도록 맞춘다.
            label = SourceRect("진행도 글자", panel, new UnityEngine.Rect(228, 1794, 268, 80)).gameObject.AddComponent<Text>();
            label.font = DeliveryReadableStyle.GameFont; label.fontSize = 18; label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10; label.resizeTextMaxSize = 18; label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter; label.alignByGeometry = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate; label.raycastTarget = false;
            label.color = new Color(.23f, .10f, .025f);
            Refresh();
            if (gameObject.scene.name == "Stage1_Delivery") StartCoroutine(AttachDeliveryCostume());
        }
        System.Collections.IEnumerator AttachDeliveryCostume()
        {
            yield return null;
            var movement = FindFirstObjectByType<PlayerMovement>();
            if (movement == null) yield break;
            var actor = movement.GetComponent<SpriteRenderer>();
            if (actor == null || actor.sprite == null) yield break;
            float ratio = actor.sprite.texture.name == "Player_Sprite_0" ? 245f / 295f : 1;
            float feet = actor.bounds.min.y + actor.bounds.size.y * (ratio < 1 ? 32f / 295f : 0);
            Stage5KitchenPresentation.AttachCostume(movement, Resources.Load<Texture2D>("Stage5/ProtagonistIdleWalkV4"), actor.bounds.size.y * ratio, feet);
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
        Sprite LoadSprite(string name, bool trim)
        {
            var texture = Resources.Load<Texture2D>("Stage5/" + name);
            if (texture == null) { Debug.LogError("Stage5 게이지 원본 누락: " + name, this); return null; }
            var bounds = trim ? Stage5CostumeMotion.OpaqueBounds(texture) : new UnityEngine.Rect(0, 0, texture.width, texture.height);
            var sprite = Sprite.Create(texture, bounds, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            sprite.name = name; ownedSprites.Add(sprite); return sprite;
        }
        void Refresh()
        {
            var flow = GameplayLoadingBridge.BusinessFlow;
            if (canvas == null) return;
            canvas.enabled = flow.Stage5Mode && flow.Session.State == SessionState.Playing && !flow.IsSwitchingScene && flow.Session.LoadingDepth == 0;
            RenderProgress((float)flow.Session.RivalProgress01);
        }
        void RenderProgress(float progress)
        {
            float p = Mathf.Clamp01(progress);
            fill.fillAmount = p;
            marker.anchoredPosition = new Vector2(0, Mathf.Clamp(trackHeight * p - 1, 0, trackHeight - markerHeight));
            label.text = Mathf.FloorToInt(p * 100) + "%";
        }
        void OnDisable() { var flow = GameplayLoadingBridge.ExistingBusinessFlow; if (flow != null) flow.Changed -= Refresh; }
        void OnDestroy() { foreach (var sprite in ownedSprites) if (sprite != null) Destroy(sprite); }
    }
}
