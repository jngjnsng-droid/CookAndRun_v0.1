using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>공용 주문 패널을 주방과 배달 HUD 및 포장 화면에 연결한다.</summary>
    public sealed class Stage1OrderBoard : MonoBehaviour
    {
        private SchoolOrderBoard board;
        private StudioOrderBoard studioBoard;
        private Stage1Run source;
        private Text legacy;
        private Button closeButton;
        private bool showingStudio;
        private readonly System.Collections.Generic.Dictionary<GameObject, bool> kitchenVisuals = new System.Collections.Generic.Dictionary<GameObject, bool>();
        private readonly System.Collections.Generic.Dictionary<GameObject, bool> deliveryVisuals = new System.Collections.Generic.Dictionary<GameObject, bool>();

        /// <summary>HUD/포장이 패널 생성 시 현재 회차·기존 본문·닫기 버튼을 연결한다. 반환값 없음.</summary>
        public void Initialize(Stage1Run run, Text legacyLabel, Button close)
        {
            source = run; legacy = legacyLabel; closeButton = close;
            var existing = new System.Collections.Generic.HashSet<Transform>();
            foreach (Transform child in transform) existing.Add(child);
            board = gameObject.AddComponent<SchoolOrderBoard>();
            board.Initialize(run, legacyLabel, close);
            foreach (Transform child in transform)
                if (!existing.Contains(child) && child.name != "CasualFrame") kitchenVisuals.Add(child.gameObject, child.gameObject.activeSelf);
        }

        // HUD는 Run과 함께 씬을 넘어 유지된다. 5번 배달 진입/주방 복귀 때 표시만 전환하고 주문·시간은 변경하지 않는다.
        private bool UseStudio
        {
            get
            {
                bool delivery = source != null && source.IsStudio && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == source.DeliveryScene;
                if (showingStudio == delivery) return delivery;
                var outgoing = showingStudio ? deliveryVisuals : kitchenVisuals;
                foreach (var item in new System.Collections.Generic.List<GameObject>(outgoing.Keys))
                {
                    outgoing[item] = item.activeSelf;
                    item.SetActive(false);
                }
                if (delivery && studioBoard == null)
                {
                    var existing = new System.Collections.Generic.HashSet<Transform>();
                    foreach (Transform child in transform) existing.Add(child);
                    studioBoard = gameObject.AddComponent<StudioOrderBoard>();
                    studioBoard.Initialize(source, legacy, closeButton);
                    foreach (Transform child in transform)
                        if (!existing.Contains(child)) deliveryVisuals.Add(child.gameObject, child.gameObject.activeSelf);
                }
                else
                {
                    foreach (var item in delivery ? deliveryVisuals : kitchenVisuals) item.Key.SetActive(item.Value);
                }
                showingStudio = delivery;
                if (delivery) studioBoard.SetReadingWidth(0);
                else board.SetReadingWidth(0);
                return delivery;
            }
        }

        /// <summary>배치 담당이 현재 주문과 화면 상태에 맞는 패널 너비와 높이(UI 단위)를 읽는다.</summary>
        public Vector2 PanelSize => UseStudio ? studioBoard.PanelSize : board.PanelSize;
        internal void SetTutorialKitchenSize(Vector2 size) { if (!UseStudio) board.SetTutorialKitchenSize(size); }
        internal void SetCookingLayoutHeight(int height) { if (!UseStudio) board.SetCookingLayoutHeight(height); }
        internal void SetCooking(bool cooking) { if (!UseStudio) board.SetCooking(cooking); }
        /// <summary>포장 담당이 연결 후 사용할 주문서 너비(UI 단위)를 지정한다.</summary>
        public void SetReadingWidth(float width) { if (UseStudio) studioBoard.SetReadingWidth(width); else board.SetReadingWidth(width); }
        /// <summary>포장 창의 접힌 요청사항 버튼이 사용하는 기존 HUD 원화.</summary>
        public static Sprite CollapsedButtonArtwork => OrderHudAtlas.RequestTab(false);
        internal void SetAssemblyMode(bool assembly) { if (UseStudio) studioBoard.SetAssemblyMode(assembly); else board.SetAssemblyMode(assembly); }
        internal bool SetDestinationMode(bool automatic, string id) => UseStudio ? studioBoard.SetDestinationMode(automatic, id) : board.SetDestinationMode(automatic, id);
        internal const float TabKeySpace = 38;
        static Sprite roundKey;
        internal static void AddTabKeycaps(RectTransform tabs, float right, float height)
        {
            AddKeycap(tabs, "Q", 16, height * .5f);
            AddKeycap(tabs, "E", right + 16, height * .5f);
        }

        /// <summary>HUD·포장 담당이 접힌 주문 버튼을 만들 때 한 번 호출한다. 원화의 펼침 표식 자리에 R 키 안내를 표시하며 클릭 처리는 보존한다.</summary>
        public static void AddRequestKeycap(RectTransform button)
        {
            var rect = new GameObject("RequestKeyBacking", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(button, false);
            // 접힌 주문 버튼 PNG에서 우측 삼각형 칸이 차지하는 영역만 덮는다.
            rect.anchorMin = new Vector2(.760f, .167f);
            rect.anchorMax = new Vector2(.935f, .800f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var backing = rect.GetComponent<Image>();
            backing.color = new Color32(253, 239, 206, 255);
            backing.raycastTarget = false;
            var cap = AddKeycap(rect, "R", 0, 0);
            cap.anchorMin = new Vector2(.5f, .05f);
            cap.anchorMax = new Vector2(.5f, .95f);
            cap.offsetMin = cap.offsetMax = Vector2.zero;
            var ratio = cap.gameObject.AddComponent<AspectRatioFitter>();
            ratio.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            ratio.aspectRatio = 1;
            var legend = cap.GetComponentInChildren<Text>();
            legend.resizeTextForBestFit = true;
            legend.resizeTextMinSize = 9;
            legend.resizeTextMaxSize = 24;
            legend.rectTransform.anchorMin = Vector2.zero;
            legend.rectTransform.anchorMax = Vector2.one;
            legend.rectTransform.offsetMin = legend.rectTransform.offsetMax = Vector2.zero;
        }

        private static RectTransform AddKeycap(RectTransform tabs, string key, float x, float y)
        {
            var cap = new GameObject("OrderKey" + key, typeof(RectTransform)).GetComponent<RectTransform>();
            cap.SetParent(tabs, false);
            cap.anchorMin = cap.anchorMax = new Vector2(0, 1);
            cap.anchoredPosition = new Vector2(x, -y);
            cap.sizeDelta = Vector2.one * 32;
            var image = cap.gameObject.AddComponent<Image>();
            image.sprite = RoundKey();
            image.color = new Color32(74, 43, 22, 255);
            image.raycastTarget = false;
            var legend = DeliverySharedArtwork.Label(cap, "Legend", key, Vector2.zero, cap.sizeDelta, 20);
            legend.alignment = TextAnchor.MiddleCenter;
            legend.color = Color.white;
            return cap;
        }

        static Sprite RoundKey()
        {
            if (roundKey != null) return roundKey;
            const int size = 32;
            const HideFlags transient = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = transient };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float distance = new Vector2(x + .5f - size / 2f, y + .5f - size / 2f).magnitude;
                    pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(size / 2f - distance));
                }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            roundKey = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f);
            roundKey.hideFlags = transient;
            return roundKey;
        }

        /// <summary>HUD·포장이 활성 입력 프레임마다 호출한다. Q는 이전 주문, E는 다음 주문을 순환 조회한다.
        /// sectionNumbers가 참이면 1·2으로 음식·재료와 배달 조건을 고른다. 입력칸에 포커스가 있거나 탭이 없으면 무시한다.
        /// 주문·배달 판정은 변경하지 않는다. 반환값 없음.</summary>
        public void ReadTabShortcut(bool sectionNumbers = false)
        {
            int count = source?.Batch?.OrderIds.Length ?? 0;
            if (!isActiveAndEnabled || count == 0) return;
            var focused = EventSystem.current?.currentSelectedGameObject;
            if (focused != null && focused.GetComponentInParent<InputField>() != null) return;
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            bool food = sectionNumbers && (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame);
            bool delivery = sectionNumbers && (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame);
            if (food || delivery)
            {
                if (UseStudio) studioBoard.ShowSection(!food);
                else board.ShowSection(!food);
                return;
            }
            if (count < 2) return;

            int direction = keyboard.qKey.wasPressedThisFrame ? -1 : keyboard.eKey.wasPressedThisFrame ? 1 : 0;
            if (direction == 0) return;
            int index = (source.ViewedOrderIndex + direction + count) % count;
            if (UseStudio) studioBoard.SelectViewedOrder(index);
            else board.SelectViewedOrder(index);
        }

        internal static void LayoutSectionKey(Button button, Sprite key, float width, float height, bool active)
        {
            var label = button.GetComponentInChildren<Text>();
            label.alignment = TextAnchor.MiddleCenter;
            float shift = height * .24f;
            label.rectTransform.offsetMin = new Vector2(9 + shift, 3);
            label.rectTransform.offsetMax = new Vector2(-9 + shift, -3);
            float keySize = Mathf.Min(22, height * .54f);
            float labelStart = shift - label.preferredWidth * .5f;
            float keyCenter = -width * .5f + 9 + keySize * .5f;
            DeliverySharedArtwork.Picture(button.transform, "SectionKey", key, new Vector2(keyCenter, 0), Vector2.one * keySize);

            var dot = button.transform.Find("SectionActiveDot")?.GetComponent<Text>();
            if (dot == null)
                dot = DeliverySharedArtwork.Label(button.transform, "SectionActiveDot", "●", Vector2.zero, Vector2.zero, 14);
            dot.alignment = TextAnchor.MiddleCenter;
            dot.fontSize = Mathf.RoundToInt(height * .35f);
            float keyEnd = keyCenter + keySize * .5f;
            DeliverySharedArtwork.Place(dot.rectTransform, new Vector2((keyEnd + labelStart) * .5f, 0), new Vector2(12, height));
            dot.gameObject.SetActive(active);
        }
        /// <summary>포장/배달 HUD가 새 화면이나 주문 갱신 때 호출한다. 현재 주문을 다시 읽는다.</summary>
        public void Refresh() { if (UseStudio) studioBoard.Refresh(); else board.Refresh(); }
        /// <summary>기본 레시피 버튼이나 검사 담당이 현재 주문과 기본 레시피 표시를 전환한다.</summary>
        public void ToggleRecipeHelp() { if (UseStudio) studioBoard.ToggleRecipeHelp(); else board.ToggleRecipeHelp(); }
    }
}
