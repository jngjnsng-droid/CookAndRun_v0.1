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
        private bool keyboardClose;
        private readonly System.Collections.Generic.Dictionary<GameObject, bool> kitchenVisuals = new System.Collections.Generic.Dictionary<GameObject, bool>();
        private readonly System.Collections.Generic.Dictionary<GameObject, bool> deliveryVisuals = new System.Collections.Generic.Dictionary<GameObject, bool>();

        /// <summary>HUD/포장이 패널 생성 시 현재 회차·기존 본문·닫기 버튼을 연결한다.
        /// keyboardClose가 true면 닫기 버튼을 E 키 안내로 표시한다. 소유 화면이 실제 키 입력을 처리한다. 반환값 없음.</summary>
        public void Initialize(Stage1Run run, Text legacyLabel, Button close, bool keyboardClose = false)
        {
            source = run; legacy = legacyLabel; closeButton = close;
            this.keyboardClose = keyboardClose;
            var existing = new System.Collections.Generic.HashSet<Transform>();
            foreach (Transform child in transform) existing.Add(child);
            board = gameObject.AddComponent<SchoolOrderBoard>();
            board.Initialize(run, legacyLabel, close);
            if (keyboardClose) ShowKeyboardClose();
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
                    if (keyboardClose) ShowKeyboardClose();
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

        private void ShowKeyboardClose()
        {
            closeButton.enabled = false;
            closeButton.image.enabled = false;
            closeButton.image.raycastTarget = false;
            if (closeButton.transform.Find("CloseKey") != null) return;
            var cap = new GameObject("CloseKey", typeof(RectTransform)).GetComponent<RectTransform>();
            cap.SetParent(closeButton.transform, false);
            DeliverySharedArtwork.Place(cap, Vector2.zero, new Vector2(26, 22));
            DeliverySharedArtwork.Panel(cap.gameObject);
            cap.GetComponent<Image>().raycastTarget = false;
            var key = DeliverySharedArtwork.Label(cap, "Key", "E", Vector2.zero, cap.sizeDelta, 16);
            key.alignment = TextAnchor.MiddleCenter;
        }

        /// <summary>배치 담당이 현재 주문과 화면 상태에 맞는 패널 너비와 높이(UI 단위)를 읽는다.</summary>
        public Vector2 PanelSize => UseStudio ? studioBoard.PanelSize : board.PanelSize;
        internal void SetTutorialKitchenSize(Vector2 size) { if (!UseStudio) board.SetTutorialKitchenSize(size); }
        internal void SetCookingLayoutHeight(int height) { if (!UseStudio) board.SetCookingLayoutHeight(height); }
        internal void SetCooking(bool cooking) { if (!UseStudio) board.SetCooking(cooking); }
        internal void SetNumberLessonVisible(bool visible) => board.SetNumberLessonVisible(visible);
        /// <summary>포장 담당이 연결 후 사용할 주문서 너비(UI 단위)를 지정한다.</summary>
        public void SetReadingWidth(float width) { if (UseStudio) studioBoard.SetReadingWidth(width); else board.SetReadingWidth(width); }
        /// <summary>포장 창의 접힌 요청사항 버튼이 사용하는 기존 HUD 원화.</summary>
        public static Sprite CollapsedButtonArtwork => OrderHudAtlas.RequestTab(false);
        internal void SetAssemblyMode(bool assembly) { if (UseStudio) studioBoard.SetAssemblyMode(assembly); else board.SetAssemblyMode(assembly); }
        internal bool SetDestinationMode(bool automatic, string id) => UseStudio ? studioBoard.SetDestinationMode(automatic, id) : board.SetDestinationMode(automatic, id);
        /// <summary>주문창을 소유한 HUD·포장이 활성 입력 프레임마다 호출한다.
        /// 숫자 1~3은 주문 목록 순서이며 비활성 창/없는 주문/문자 입력 중에는 변경하지 않는다. 반환값 없음.</summary>
        public void ReadNumberShortcut()
        {
            if (!isActiveAndEnabled) return;
            var focused = EventSystem.current?.currentSelectedGameObject;
            if (focused != null && focused.GetComponentInParent<InputField>() != null) return;
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            int index;
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) index = 0;
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) index = 1;
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) index = 2;
            else return;

            if (UseStudio) studioBoard.SelectViewedOrder(index);
            else board.SelectViewedOrder(index);
        }
        /// <summary>포장/배달 HUD가 새 화면이나 주문 갱신 때 호출한다. 현재 주문을 다시 읽는다.</summary>
        public void Refresh() { if (UseStudio) studioBoard.Refresh(); else board.Refresh(); }
        /// <summary>기본 레시피 버튼이나 검사 담당이 현재 주문과 기본 레시피 표시를 전환한다.</summary>
        public void ToggleRecipeHelp() { if (UseStudio) studioBoard.ToggleRecipeHelp(); else board.ToggleRecipeHelp(); }
    }
}
