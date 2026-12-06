using System.Collections;
using CookAndRun.Audio;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>결승 주방과 복도에 처음 들어갔을 때만 여는 그림 안내. 시계와 조작은 공용 로딩 토큰을 사용한다.</summary>
    public sealed class StudioBriefing : MonoBehaviour
    {
        internal static readonly Color32 Charcoal = new Color32(34,28,32,255);
        static readonly Color32 Card = new Color32(56,45,44,255);
        internal static readonly Color32 Gold = new Color32(249,204,125,255);
        internal static readonly Color32 Ivory = new Color32(255,243,218,255);
        static Stage1Run lastRun;
        static int lastAttempt;
        static bool kitchenSeen, deliverySeen;
        static string previousScene;
        Stage1Run run;
        RectTransform panel;
        Canvas overlay;
        bool cooking, holding;
        bool arrivedFromOpening;
        int token;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            lastRun = null;
            previousScene = null;
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }

        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            bool fromOpening = previousScene == "Stage5_Start";
            previousScene = scene.name;
            var flow = GameFlowController.Instance;
            // 연습 씬은 sceneLoaded 이후 Run.Start에서 독립 회차를 준비하므로 안내 설치를 먼저 예약한다.
            bool practice = scene.name == "Stage5_Delivery_Practice";
            if (!practice && (flow == null || !flow.HasRun || flow.Session.ChapterNumber != 5)) return;
            bool kitchen = GameplayLoadingBridge.IsKitchenScene(scene.name);
            if (!practice && !kitchen && scene.name != Stage1Run.Instance?.DeliveryScene) return;
            var host = new GameObject("StudioBriefing");
            SceneManager.MoveGameObjectToScene(host, scene);
            var briefing = host.AddComponent<StudioBriefing>();
            briefing.cooking = kitchen;
            briefing.arrivedFromOpening = kitchen && fromOpening;
        }

        IEnumerator Start()
        {
            yield return null;
            if (gameObject.scene.name == "Stage5_Delivery_Practice")
                while (Stage1Run.Instance == null || Stage1Run.Instance.Batch == null || !Stage1Run.Instance.IsStudio)
                    yield return null;
            run = Stage1Run.Instance;
            if (run == null || !run.IsStudio) yield break;
            if (run != lastRun || run.AttemptToken != lastAttempt)
            {
                lastRun = run;
                lastAttempt = run.AttemptToken;
                kitchenSeen = deliverySeen = false;
            }
            // 대결 오프닝을 마친 본편은 제목 뒤 바로 경기로 이어진다. 직접 주방 실행/복도 안내는 유지한다.
            if (arrivedFromOpening) { kitchenSeen = true; yield break; }
            if (cooking ? kitchenSeen : deliverySeen) yield break;
            while (run != null && !run.Ended && (run.Batch == null ||
                   !GameFlowController.Instance.CanAcceptActions || GameplayLoadingBridge.IsTransitionActive))
                yield return null;
            if (run == null || run.Ended || !run.IsStudio) yield break;
            token = GameplayLoadingBridge.Begin();
            holding = true;
            Build();
            GameAudio.Play(SoundCue.MenuOpen);
        }

        void Build()
        {
            var root = new GameObject("StudioBriefingCanvas", typeof(RectTransform), typeof(Canvas),
                                      typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            overlay = root.GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 270;
            var scale = root.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280,720);
            scale.matchWidthOrHeight = .5f;

            var shade = Rect(root.transform, "Shade", 0, 0, 0, 0);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            shade.gameObject.AddComponent<Image>().color = new Color(0.025f, .016f, .02f, .80f);
            panel = Rect(root.transform, "FinalGuide", 0, 0, 960, 552);
            panel.gameObject.AddComponent<DeliveryPixelButton>().color = Charcoal;
            Label(panel, "Title", cooking ? "결승 주문 준비하기" : "결승 대기실로 배달하기", 0, 226, 880, 48, 34, Ivory);
            var art = Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");
            var cast = StudioCast.Load();
            for (int i = 0; i < 3; i++)
            {
                var card = Rect(panel, "Card" + (i + 1), (i - 1) * 300, 31, 282, 304);
                card.gameObject.AddComponent<Image>().color = Card;
                if (cooking) KitchenCard(card, i, art, cast);
                else DeliveryCard(card, i, art, cast);
            }

            string reminder = cooking ? "사장 게이지가 100%에 닿기 전에 세 방에 정확히 배달하세요."
                : "F로 배달한 뒤 화살표를 따라 오른쪽 대기실로 이동해요.\n봉투·결제 방식·거스름돈이 틀리면 즉시 패배해요.";
            Label(panel, "Reminder", reminder, 0, -158, 904, 68, 22, Ivory);
            var begin = DeliveryReadableStyle.CreateButton(panel, "StudioRulesUnderstood",
                cooking ? "주문 확인하고 시작" : "배달 시작");
            RectTransform button = (RectTransform)begin.transform;
            button.anchorMin = button.anchorMax = button.pivot = Vector2.one * .5f;
            button.anchoredPosition = new Vector2(0,-221);
            button.sizeDelta = new Vector2(350,52);
            begin.onClick.AddListener(Confirm);
            Fit();
        }

        static void KitchenCard(RectTransform card, int index, DeliveryArtAssets art, StudioCast cast)
        {
            if (index == 0)
            {
                CardText(card, "1  주문 확인", "서툰 한국어 주문도 읽고\n재료 추가·제외를 확인해요.");
                Picture(card, "Receipt", art?.receipt, -51, 12, 93, 124);
                CastPicture(card, "Guest", cast?.Guest(1, StudioGuestPose.Idle), 60, 12, 100, 130,
                    new Rect(130, 4, 134, 246));
            }
            else if (index == 1)
            {
                CardText(card, "2  음식 포장", "음료 종류와 개수를 맞춰\n대기실별로 포장해요.");
                Picture(card, "Burger", art?.Food("burger"), -81, 10, 78, 78);
                Picture(card, "Drink", art?.Food("cola"), 2, 12, 52, 86);
                Picture(card, "Bag", art?.Food("bag"), 79, 12, 83, 98);
            }
            else
            {
                CardText(card, "3  사장 게이지", "오른쪽 게이지가 가득 차면\n사장이 먼저 도착해요.");
                CastPicture(card, "Boss", cast?.boss, -31, 12, 132, 128, new Rect(70, 4, 186, 280));
                // 실제 세로 게이지 원화의 트랙 위에 진행 중인 예시를 올린다.
                GaugePart(card, "RivalGaugeFrameV2", 56, 12, 44, 147, new Rect(.20f,.064f,.60f,.895f));
                GaugePart(card, "RivalGaugeFillV2", 56, -7, 15, 58, new Rect(.39f,.057f,.22f,.865f));
                GaugePart(card, "RivalGaugeFaceV2", 56, 22, 20, 27, new Rect(.255f,.176f,.48f,.67f));
            }
        }

        static void DeliveryCard(RectTransform card, int index, DeliveryArtAssets art, StudioCast cast)
        {
            if (index == 0)
            {
                CardText(card, "1  대기실 찾기", "화살표를 따라 오른쪽으로 가요.\n문 앞에서 F를 눌러요.");
                CastPicture(card, "Guest", cast?.Guest(1, StudioGuestPose.Idle), 0, 9, 105, 135,
                    new Rect(130, 4, 134, 246));
            }
            else if (index == 1)
            {
                CardText(card, "2  봉투 전달", "대기실에 맞는 봉투를 고르고\n주문에 적힌 대로 결제해요.");
                Picture(card, "Bag", art?.Food("bag"), 0, 10, 114, 118);
            }
            else
            {
                CardText(card, "3  복도 주의", "배달 도중 경쟁사가\n방해할 수 있어요.");
                CastPicture(card, "Secretary", cast?.secretaryTripBack, 0, 10, 102, 130,
                    new Rect(115, 4, 154, 248));
            }
        }

        static void CardText(RectTransform card, string title, string caption)
        {
            Label(card, "Heading", title, 0, 116, 266, 46, 23, Gold);
            Label(card, "Caption", caption, 0, -94, 270, 66, 19, Ivory);
        }

        static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = new Vector2(x,y);
            rect.sizeDelta = new Vector2(width,height);
            return rect;
        }

        static void Label(Transform parent, string name, string caption, float x, float y, float w, float h,
                          int size, Color color)
        {
            var label = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
            label.text = caption;
            DeliveryReadableStyle.TextStyle(label, size);
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
        }

        static void GaugePart(Transform parent, string resource, float x, float y, float w, float h, UnityEngine.Rect uv)
        {
            var image = Rect(parent, resource, x, y, w, h).gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("Stage5/" + resource);
            image.uvRect = uv;
            image.raycastTarget = false;
            image.enabled = image.texture != null;
        }

        static void Picture(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
        {
            if (sprite != null) SchoolIllustratedGuide.Picture(parent,name,sprite,new Vector2(x,y),new Vector2(w,h));
        }

        // 월드 원화는 발바닥 피벗을 맞춘 384px 셀이다. 안내 안에서는 투명 여백을 제외한 인물을 가운데 맞춘다.
        static void CastPicture(Transform parent, string name, Sprite sprite, float x, float y, float w, float h,
                                UnityEngine.Rect visible)
        {
            if (sprite == null) return;
            float scale = Mathf.Min(w / visible.width, h / visible.height);
            var offset = (Vector2.one * 192 - visible.center) * scale;
            Picture(parent, name, sprite, x + offset.x, y + offset.y, 384 * scale, 384 * scale);
        }

        void Confirm()
        {
            if (!holding || run == null || run.Ended || run.AttemptToken != token ||
                GameplayLoadingBridge.IsSystemMenuOpen) return;
            if (cooking) kitchenSeen = true;
            else deliverySeen = true;
            overlay.gameObject.SetActive(false);
            Release();
            if (cooking) run.hud?.OpenOrders();
        }

        void LateUpdate()
        {
            if (!holding) return;
            if (run == null || run.Ended || !run.IsStudio || run.AttemptToken != token)
            {
                Destroy(gameObject);
                return;
            }
            Fit();
        }

        void Fit()
        {
            var screen = ((RectTransform)overlay.transform).rect.size;
            float fit = Mathf.Min((screen.x - 32) / panel.sizeDelta.x, (screen.y - 24) / panel.sizeDelta.y);
            panel.localScale = Vector3.one * Mathf.Max(.01f, fit);
        }

        void Release()
        {
            if (!holding) return;
            holding = false;
            GameplayLoadingBridge.End(token);
        }

        void OnDisable() => Release();
    }
}
