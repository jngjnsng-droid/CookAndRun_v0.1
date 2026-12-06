using System.Collections.Generic;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CookAndRun.Cooking
{
    /// <summary>기존 조립 화면을 Kitchen 위에 표시한다. 주방 오브젝트와 조리 시간을 유지한다.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class BurgerAssemblyOverlay : MonoBehaviour
    {
        private static BurgerAssemblyOverlay instance;
        private static int closedFrame = -1;
        private readonly Dictionary<Camera, bool> cameras = new Dictionary<Camera, bool>();
        private readonly List<HiddenCanvas> canvases = new List<HiddenCanvas>();
        private bool restored;
        private struct HiddenCanvas
        {
            public CanvasGroup group;
            public Canvas canvas;
            public int sortingOrder;
            public bool keptVisible;
            public float alpha;
            public bool blocksRaycasts, interactable, added;
        }

        /// <summary>이동/조리/포장 입력 담당이 매 프레임 읽는다. true 동안 주방 입력만 차단한다.
        /// 조리 Tick과 영업 시간은 계속 진행하며 로딩 토큰은 잡지 않는다. 닫힌 프레임도 입력을 소비한다.</summary>
        public static bool BlocksKitchenInput => instance != null || closedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() { instance = null; closedFrame = -1; }

        /// <summary>조립대 담당이 근접/F 조건 확인 후 호출. 기존 조립 프리팹을 열면 true다.
        /// 중복 열기/프리팹 누락이면 false이며 재료를 차감하지 않는다. 새 화면은 BlocksKitchenInput을 읽는다.</summary>
        public static bool TryOpen()
        {
            if (BlocksKitchenInput) return false;
            var prefab = Resources.Load<GameObject>("BurgerAssemblyOverlay");
            if (prefab == null)
            {
                Debug.LogError("BurgerAssemblyOverlay 프리팹이 없습니다.");
                return false;
            }
            var root = Instantiate(prefab);
            instance = root.GetComponent<BurgerAssemblyOverlay>();
            // 조립 화면의 월드 스프라이트는 주방과 떨어진 위치에서 전용 카메라로 표시한다.
            root.transform.position = new Vector3(10000, 10000, 0);
            instance.HideKitchen();
            root.SetActive(true);
            CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.MenuOpen);
            return true;
        }

        private void HideKitchen()
        {
            foreach (var camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                if (camera.transform.IsChildOf(transform)) continue;
                cameras.Add(camera, camera.enabled);
                camera.enabled = false;
            }
            int overlayOrder = GetComponentInChildren<Canvas>(true).sortingOrder;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.transform.IsChildOf(transform) || canvas.GetComponentInParent<CookAndRun.Presentation.GlobalPauseMenu>() != null ||
                    canvas.GetComponentInParent<CookAndRun.Presentation.GuidedKitchenTutorial>() != null ||
                    canvas.GetComponentInParent<CookAndRun.Feedback.GameFeedback>() != null) continue;
                bool sharedHud = canvas.GetComponent<CookAndRun.Delivery.Stage1HUD>() != null;
                bool inventory = canvas.GetComponent<KitchenInventoryView>() != null;
                if (sharedHud || inventory)
                {
                    // 기존 주문 창과 보관함을 그대로 사용하고 닫을 때 그리기 순서만 복원한다.
                    canvases.Add(new HiddenCanvas { canvas = canvas, sortingOrder = canvas.sortingOrder, keptVisible = true });
                    canvas.sortingOrder = overlayOrder + (sharedHud ? 20 : 10);
                    continue;
                }
                var group = canvas.GetComponent<CanvasGroup>();
                bool added = group == null;
                if (added) group = canvas.gameObject.AddComponent<CanvasGroup>();
                canvases.Add(new HiddenCanvas { group = group, added = added, alpha = group.alpha,
                    blocksRaycasts = group.blocksRaycasts, interactable = group.interactable });
                group.alpha = 0; group.blocksRaycasts = false; group.interactable = false;
            }
        }

        private void Update()
        {
            if (GameplayLoadingBridge.IsSystemMenuOpen || GameplayLoadingBridge.PauseShortcutConsumedThisFrame) return;
            if (Time.timeScale <= 0 || GameplayLoadingBridge.IsLoading) { Close(); return; }
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Cancel);
            var hud = CookAndRun.Delivery.Stage1Run.Instance == null ? null : CookAndRun.Delivery.Stage1Run.Instance.hud;
            if (hud != null && hud.ordersPanel.activeInHierarchy)
            {
                hud.CloseOrders();
                GameplayLoadingBridge.ConsumePauseShortcut();
                return;
            }
            var details = FindFirstObjectByType<BurgerDetailsPanel>();
            if (details != null)
            {
                details.Close();
                GameplayLoadingBridge.ConsumePauseShortcut();
                return;
            }
            Close();
        }

        /// <summary>ESC/완성 버튼 담당이 호출. 주방 화면을 복원하고 미완성 3슬롯은 현재 스테이지에 보존한다.
        /// 미완성 재료와 패티는 차감하지 않는다. 완성 저장은 먼저 TryCompleteBurger에서 한 번만 처리한다.</summary>
        public void Close()
        {
            if (restored) return;
            GameplayLoadingBridge.ConsumePauseShortcut();
            Restore();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void Restore()
        {
            if (restored) return;
            restored = true;
            foreach (var entry in cameras) if (entry.Key != null) entry.Key.enabled = entry.Value;
            foreach (var entry in canvases)
            {
                if (entry.keptVisible)
                {
                    if (entry.canvas != null) entry.canvas.sortingOrder = entry.sortingOrder;
                    continue;
                }
                if (entry.group == null) continue;
                entry.group.alpha = entry.alpha;
                entry.group.blocksRaycasts = entry.blocksRaycasts;
                entry.group.interactable = entry.interactable;
                if (entry.added) Destroy(entry.group);
            }
            if (instance == this) { instance = null; closedFrame = Time.frameCount; }
        }
        private void OnDisable() { Restore(); }
        private void OnDestroy() { Restore(); }
    }
}
