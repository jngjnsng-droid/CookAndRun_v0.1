using System.Collections.Generic;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.Rendering;

namespace CookAndRun.Cooking
{
    /// <summary>기존 빈 트레이 위에 완성 패티를 두 개씩 쌓고, 가장 가까운 F 요청으로 인벤토리에서 이동한다.</summary>
    public sealed class PattyTrayStation : MonoBehaviour, ICookingInteraction
    {
        private Transform player, stackRoot, trayPresentation;
        private SortingGroup stackSorting;
        private KitchenPattyInventory inventory;
        private PattyTrayStock stock;
        private KitchenCookingConfig config;
        private SpriteRenderer background, prompt;
        private Sprite promptSprite;
        private GameRuleUI[] ruleWindows;
        private Vector2 interactionPoint;
        private readonly List<SpriteRenderer> patties = new List<SpriteRenderer>();
        private bool inputBlocked;
        /// <summary>튜토리얼 프론트의 중복 안내 숨김용 기존 F 표시. 표시만 숨기며 입력 판정은 바꾸지 않는다.</summary>
        public SpriteRenderer TutorialPrompt => prompt;
        /// <summary>튜토리얼 프론트가 읽는 패티 트레이 중심(월드 좌표). 설치 전에는 루트 위치다.</summary>
        public Vector3 TutorialTargetPosition => config!=null&&background!=null?MapPoint(config.pattyTrayCenter):transform.position;
        /// <summary>프론트가 읽는 트레이의 실제 상호작용 거리 충족 여부. 입력/음식을 변경하지 않는다.</summary>
        public bool IsTutorialInRange => player!=null&&config!=null&&((Vector2)player.position-interactionPoint).sqrMagnitude<=config.interactionDistance*config.interactionDistance;
        /// <summary>공유 F 담당이 읽는 접근 거리 제곱(월드 단위²). 입력 차단/패티 없음/범위 밖은 양의 무한대.</summary>
        public float InteractionDistanceSquared
        {
            get
            {
                if (!CanInteract()) return float.PositiveInfinity;
                float distance = ((Vector2)player.position - interactionPoint).sqrMagnitude;
                return distance <= config.interactionDistance * config.interactionDistance ? distance : float.PositiveInfinity;
            }
        }
        /// <summary>설치 담당이 Kitchen 로드 직후 한 번 호출. 기존 패티/안내 이미지를 연결하며 저장된 트레이 개수로 표시를 복원한다.</summary>
        public void Initialize(Transform character, KitchenPattyInventory source, SpriteRenderer map, KitchenCookingConfig settings)
        {
            player = character; inventory = source; background = map; config = settings;
            // 패티끼리의 쌓임 순서는 유지하고, 트레이 전체는 플레이어 뒤에 표시한다.
            stackRoot = new GameObject("PattyTrayStack", typeof(SortingGroup)).transform;
            stackRoot.SetParent(transform, false);
            stackSorting = stackRoot.GetComponent<SortingGroup>();
            var playerRenderer = player.GetComponent<SpriteRenderer>();
            stackSorting.sortingLayerID = playerRenderer != null ? playerRenderer.sortingLayerID : background.sortingLayerID;
            stackSorting.sortingOrder = playerRenderer != null ? playerRenderer.sortingOrder - 1 : 9;
            stock = PattyTrayStock.Instance;
            ruleWindows = FindObjectsByType<GameRuleUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Vector3 center = MapPoint(config.pattyTrayCenter);
            interactionPoint = new Vector2(center.x, player.position.y);
            prompt = new GameObject("PattyTrayPrompt").AddComponent<SpriteRenderer>();
            prompt.transform.SetParent(transform, false);
            prompt.sortingLayerID = background.sortingLayerID; prompt.sortingOrder = 30;
            var texture = config.pattyTrayPromptTexture;
            promptSprite = KitchenFoodSprites.Crop(texture, config.pattyTrayPromptRect, new Vector2(2135, 737), "PattyTrayPrompt");
            prompt.sprite = promptSprite;
            if (promptSprite != null) prompt.transform.localScale = Vector3.one * (KitchenFoodSprites.InteractionPromptScale(promptSprite));
            prompt.transform.position = center + config.promptOffset;
            Subscribe(); RefreshStack(); RefreshPrompt();
        }
        private Vector3 MapPoint(Vector2 pixels)
        {
            Bounds b = background.sprite.bounds;
            return background.transform.TransformPoint(new Vector3(b.min.x + b.size.x * pixels.x / 2048,
                b.min.y + b.size.y * pixels.y / 682, 0));
        }
        private void Subscribe() { if (stock != null) { stock.Changed -= OnStockChanged; stock.Changed += OnStockChanged; } }
        private void OnEnable() { GrillInteractionInput.Register(this); Subscribe(); if (stock != null) RefreshStack(); }
        private void OnDisable() { GrillInteractionInput.Unregister(this); if (stock != null) stock.Changed -= OnStockChanged; if (prompt != null) prompt.enabled = false; }
        private void OnStockChanged(int count) { RefreshStack(); }
        private bool CanInteract()
        {
            if (GameplayLoadingBridge.IsTutorialMode && GameplayLoadingBridge.GuideStep != TutorialGuideStep.StorePatty) return false;
            if (player != null && !CookAndRun.Stage5.Stage5KitchenPresentation.CanUseKitchenAt(player.position)) return false;
            if (!isActiveAndEnabled || config == null || inventory == null || inventory.CookedPattyCount == 0 ||
                player == null || !player.gameObject.activeInHierarchy || inputBlocked || BurgerAssemblyOverlay.BlocksKitchenInput || Time.timeScale <= 0 || Input.GetKeyDown(KeyCode.Escape)) return false;
            var flow = GameFlowController.Instance;
            if (flow != null && (flow.IsLoading || (flow.HasRun && !flow.CanAcceptActions))) return false;
            foreach (var window in ruleWindows) if (window != null && window.IsOpen) return false;
            return true;
        }
        /// <summary>프론트가 제조/포장 창을 열 때 true, 닫을 때 false. F 이동과 안내만 차단하며 저장된 패티는 유지한다.</summary>
        public void SetInputBlocked(bool blocked) { inputBlocked = blocked; RefreshPrompt(); }
        /// <summary>입력 담당이 F 요청 때 호출. 근접/가장 가까운 기구/입력 가능 조건일 때 완성 패티 전부 이동. 실패·빈 보관함은 0, 성공은 이동 개수(개).</summary>
        public int TryDeposit()
        {
            if (!CanInteract() || !GrillInteractionInput.IsNearest(this)) return 0;
            int moved = inventory.MoveAllCookedPattiesTo(stock);
            if (moved > 0) CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.TrayPlace);
            RefreshPrompt();
            return moved;
        }
        private void Update()
        {
            if (CanInteract() && GrillInteractionInput.TryConsumePress(this)) TryDeposit();
            RefreshPrompt();
        }
        private void RefreshPrompt() { if (prompt != null) prompt.enabled = promptSprite != null && CanInteract() && GrillInteractionInput.IsNearest(this); }
        private void RefreshStack()
        {
            for (int i = patties.Count - 1; i >= stock.Count; i--) { Release(patties[i].gameObject); patties.RemoveAt(i); }
            while (patties.Count < stock.Count)
            {
                var renderer = new GameObject("StoredPatty" + patties.Count).AddComponent<SpriteRenderer>();
                renderer.transform.SetParent(stackRoot, false); renderer.sprite = config.cookedPatty;
                renderer.sortingLayerID = background.sortingLayerID;
                patties.Add(renderer);
            }
            float width = background.transform.TransformVector(Vector3.right * background.sprite.bounds.size.x).magnitude * config.pattyTrayPattyWidth / 2048;
            for (int i = 0; i < patties.Count; i++)
            {
                int row = i / 2;
                Vector2 pixels = config.pattyTrayCenter + new Vector2((i % 2 == 0 ? -0.5f : 0.5f) * config.pattyTrayColumnSpacing, row * config.pattyTrayLayerHeight);
                if (trayPresentation != null)
                    patties[i].transform.localPosition = MapPoint(pixels) - MapPoint(config.pattyTrayCenter);
                else patties[i].transform.position = MapPoint(pixels);
                patties[i].transform.localScale = Vector3.one * (width / config.cookedPatty.bounds.size.x);
                patties[i].sortingOrder = 10 + Mathf.Min(row, 32000);
            }
        }
        // Stage 4에서만 연결한다. 기존 스테이지는 원래 월드 배치를 그대로 사용한다.
        internal void BindTrayPresentation(Transform pose)
        {
            trayPresentation = pose;
            SyncTrayPresentation(); RefreshStack();
        }
        internal IReadOnlyList<SpriteRenderer> DisplayedPatties => patties;
        internal void SyncTrayPresentation()
        {
            if (trayPresentation != null && stackRoot != null)
                stackRoot.SetPositionAndRotation(trayPresentation.position, trayPresentation.rotation);
        }
        internal void SetTrayDrawOrder(int order) { if (stackSorting != null) stackSorting.sortingOrder = order; }
        private void LateUpdate() { SyncTrayPresentation(); }
        private static void Release(Object value) { if (Application.isPlaying) Destroy(value); else DestroyImmediate(value); }
        private void OnDestroy() { if (stock != null) stock.Changed -= OnStockChanged; if (promptSprite != null) Release(promptSprite); }
    }
}
