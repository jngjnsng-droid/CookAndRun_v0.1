using CookAndRun.Delivery;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CookAndRun.Presentation
{
    /// <summary>프론트 전용 실패 화면. 매 프레임 현재 Session을 읽으므로 늦게 열어도 결과를 표시한다.
    /// 시간·재화는 수정하지 않으며 재도전은 Run을 거쳐 Flow, 선택 복귀는 Flow에 요청한다.</summary>
    public sealed class StageFailureScreen : MonoBehaviour
    {
        GameObject view;
        RectTransform content;
        Image character;
        Button retry, selection;
        Text failureReason;
        Sprite[] frames;
        float age;
        bool visible;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            var root = new GameObject("StageFailureScreen");
            DontDestroyOnLoad(root);
            root.AddComponent<StageFailureScreen>();
        }

        void LateUpdate()
        {
            bool show = GameplayLoadingBridge.IsStageFailure && !StudioFirstPersonHandOff.ShowingHandoff;
            if (show && view == null) Build();
            if (view == null) return;
            if (show != visible)
            {
                visible = show; view.SetActive(show); age = 0;
                if (show && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(retry.gameObject);
            }
            if (!show) return;
            string reason=FailureSummary(GameplayLoadingBridge.StageResult,GameplayLoadingBridge.StageTimeExpired);
            failureReason.text=reason??"";failureReason.gameObject.SetActive(!string.IsNullOrEmpty(reason));
            bool ready = !GameplayLoadingBridge.IsLoading && !GameplayLoadingBridge.IsTransitionActive;
            retry.interactable = selection.interactable = ready;
            age += Time.unscaledDeltaTime;
            if (frames != null && frames.Length > 0)
                character.sprite = frames[Mathf.FloorToInt(age * 6f) % frames.Length];
            var root = (RectTransform)view.transform;
            content.localScale = Vector3.one * Mathf.Min(1, (root.rect.width - 40) / 600f, (root.rect.height - 40) / (string.IsNullOrEmpty(reason)?560f:740f));
        }

        static string FailureSummary(ChapterResult result,bool expired)
        {
            if(result==null || result.Passed)return "";
            if(result.CompletedOrderTarget>0) {
                string cause=result.FailureReason??(result.CompletedOrders>=result.CompletedOrderTarget
                    ?"정확히 배달하지 못한 주문이 있어요.":expired?"시간이 끝났어요!":"모든 주문을 정확히 완료해야 해요.");
                return cause+$"\n성공 {result.AccurateOrders} / {result.CompletedOrderTarget}건 · 처리 {result.CompletedOrders}건"+
                    $"\n주문 {result.CompletedOrderTarget}건 모두 정확해야 클리어해요.\n정산 수익 {result.NetRevenue:N0}원";
            }
            string reason=result.FailureReason??(expired?"시간이 끝났어요!":"목표를 달성하지 못했어요.");
            string text=reason+$"\n수익 {result.NetRevenue:N0} / 목표 {result.RevenueTarget:N0}원";
            if(result.NetRevenue<result.RevenueTarget)text+=$"\n목표까지 {result.RevenueTarget-result.NetRevenue:N0}원 부족해요.";
            if(result.AccuracyPercent<result.MinimumAccuracyPercent)text+=$"\n정확도 {result.AccuracyPercent:0.#}% / 목표 {result.MinimumAccuracyPercent}%";
            return text;
        }

        void Build()
        {
            view = new GameObject("FailureCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            view.transform.SetParent(transform, false);
            var canvas = view.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000; // 공통 로딩 화면(32767)은 버튼 전환을 덮는다.
            var scaler = view.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            var black = Node("Black", view.transform, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            black.color = Color.black;
            black.rectTransform.anchorMin = Vector2.zero; black.rectTransform.anchorMax = Vector2.one;
            black.rectTransform.offsetMin = black.rectTransform.offsetMax = Vector2.zero;
            content = Node("Content", view.transform, Vector2.zero, new Vector2(600, 560));
            failureReason=Node("FailureReason",content,new Vector2(0,303),new Vector2(580,142)).gameObject.AddComponent<Text>();
            failureReason.font=DeliveryReadableStyle.GameFont;failureReason.fontSize=25;failureReason.color=Color.white;
            failureReason.alignment=TextAnchor.MiddleCenter;failureReason.raycastTarget=false;
            character = Node("Character", content, Vector2.zero, new Vector2(480, 480)).gameObject.AddComponent<Image>();
            character.raycastTarget = false; character.preserveAspect = true;
            var config = Resources.Load<LoadingAnimation>("StageFailureAnimation");
            if (config != null && config.sheet != null)
            {
                // 원본의 자동 슬라이스 대신 3열×2행의 동일 크기 셀을 사용한다.
                // 고정 셀/피벗으로 머리 위치를 유지하고 원화의 엉덩이 움직임만 재생한다.
                var sheet = config.sheet;
                frames = new Sprite[6];
                float w = sheet.width / 3f, h = sheet.height / 2f;
                for (int i = 0; i < frames.Length; i++)
                    frames[i] = Sprite.Create(sheet, new Rect(i % 3 * w, (1 - i / 3) * h, w, h), new Vector2(.5f, .5f), 100);
                character.sprite = frames[0];
            }
            retry = MakeButton("Retry", "재도전", -150);
            selection = MakeButton("StageSelection", "스테이지 선택", 150);
            retry.onClick.AddListener(() => { if (retry.interactable && Stage1Run.Instance != null) Stage1Run.Instance.Retry(); });
            selection.onClick.AddListener(() => { if (selection.interactable) GameplayLoadingBridge.ReturnToStageSelection(); });
            var nav = retry.navigation; nav.mode = Navigation.Mode.Explicit; nav.selectOnRight = selection; retry.navigation = nav;
            nav = selection.navigation; nav.mode = Navigation.Mode.Explicit; nav.selectOnLeft = retry; selection.navigation = nav;
            view.SetActive(false);
        }

        Button MakeButton(string name, string label, float x)
        {
            var rect = Node(name, content, new Vector2(x, -230), new Vector2(276, 68));
            var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(.15f, .15f, .15f);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(1f, .8f, .45f); colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.65f, .65f, .65f); button.colors = colors;
            var text = Node("Label", rect, Vector2.zero, rect.sizeDelta).gameObject.AddComponent<Text>();
            text.font = DeliveryReadableStyle.GameFont; text.text = label; text.fontSize = 28;
            text.color = Color.white; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            return button;
        }

        static RectTransform Node(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }

        void OnDestroy()
        {
            if (frames != null) foreach (var frame in frames) if (frame != null) Destroy(frame);
        }
    }
}
