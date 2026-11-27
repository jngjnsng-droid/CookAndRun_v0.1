using System;
using CookAndRun.Audio;
using UnityEngine;
using CookAndRun.Progression;

namespace CookAndRun.Cooking
{
    /// <summary>주방 철판의 독립 조리 4칸. Inspector에서 기존 플레이어와 표시물을 연결한다.</summary>
    [DisallowMultipleComponent]
    public sealed class GrillSystem : MonoBehaviour, ICookingInteraction
    {
        [Serializable]
        private sealed class Slot
        {
            [Tooltip("캐릭터가 서는 바닥 기준점. 철판 위 위치와 별개입니다.")]
            public Transform interactionPoint;
            [Tooltip("철판 위 패티 전용 SpriteRenderer. Transform이 표시 위치입니다.")]
            public SpriteRenderer pattyRenderer;
            public GrillSlotVisual visual;
            [SerializeField] private PattyState state;
            [SerializeField] private float elapsedSeconds;
            [NonSerialized] public GrillSlotState model = new GrillSlotState();
            [NonSerialized] public float activeCookSeconds;

            public void RefreshDebug()
            {
                state = model.State;
                elapsedSeconds = (float)model.ElapsedSeconds;
            }
        }

        [Header("참조 (씬에 GrillSystem 하나만 배치)")]
        [SerializeField] private Transform player;
        [SerializeField] private Slot[] slots = { new Slot(), new Slot(), new Slot(), new Slot() };
        [SerializeField] private SpriteRenderer promptRenderer;
        [Tooltip("실제 인벤토리가 없으면 비워 둡니다. 임시 개수만 증가합니다.")]
        [SerializeField] private CookedPattyReceiver pattyReceiver;
        [Tooltip("열려 있는 동안 F와 안내를 차단할 UI 패널. 조리 시간 자체는 계속 흐릅니다.")]
        [SerializeField] private GameObject[] inputBlockingPanels = new GameObject[0];

        [Header("거리와 게임 시간 (초)")]
        [Min(0.01f)] [SerializeField] private float interactionDistance = 1.2f;
        [Min(0.01f)] [SerializeField] private float cookSeconds = 8f;
        [Min(0f)] [SerializeField] private float burnAfterSeconds = 5f;

        [Header("패티 Sprite")]
        [SerializeField] private Sprite rawPatty;
        [SerializeField] private Sprite halfCookedPatty;
        [SerializeField] private Sprite cookedPatty;
        [SerializeField] private Sprite burntPatty;
        [SerializeField] private Vector2 pattyScale = new Vector2(0.15f, 0.15f);

        [Header("공유 F 안내 Sprite (탄 패티 안내는 선택)")]
        [SerializeField] private Sprite cookPrompt;
        [SerializeField] private Sprite collectPrompt;
        [SerializeField] private Sprite discardPrompt;
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.8f, 0f);
        [SerializeField] private Vector2 promptScale = new Vector2(0.12f, 0.12f);

        [Header("정렬 (현재 배경 Default/5, 플레이어 Default/10)")]
        [SerializeField] private string sortingLayerName = "Default";
        [SerializeField] private int pattySortingOrder = 6;
        [SerializeField] private int promptSortingOrder = 20;

        [Header("실제 인벤토리 아님: 실행 중 임시 보관 개수")]
        [SerializeField] private int temporaryCookedPattyCount;
        private GameFlowController flow;
        private KitchenCookingConfig cookingConfig;
        private float NextCookSeconds => cookingConfig != null ? cookingConfig.PattyCookSeconds(GameplayLoadingBridge.ShopSession.GetAppliedLevel(ProgressionSettings.SpatulaId)) : cookSeconds;
        private GameRuleUI[] ruleWindows;
        private int selectedSlotIndex = -1;
        private bool inputBlocked;
        private bool usesReceiver;

        private Slot TutorialSlot
        {
            get
            {
                if(slots==null||slots.Length==0)return null;
                foreach(var state in new[]{PattyState.Cooked,PattyState.Burnt,PattyState.Cooking})
                    foreach(var slot in slots)if(slot?.model!=null&&slot.model.State==state)return slot;
                return slots[0];
            }
        }
        /// <summary>튜토리얼 프론트의 중복 안내 숨김용 기존 F 표시. 읽은 Renderer의 표시만 일시 숨기며 입력 판정은 바꾸지 않는다.</summary>
        public SpriteRenderer TutorialPrompt => promptRenderer;
        /// <summary>튜토리얼 프론트의 화살표용 실제 철판 위치(월드 좌표). 생성 전에는 루트 좌표를 반환한다.</summary>
        public Vector3 TutorialTargetPosition => TutorialSlot?.pattyRenderer!=null?TutorialSlot.pattyRenderer.transform.position:transform.position;
        /// <summary>튜토리얼 표시 담당이 읽는 안내 중인 패티 상태. 입력/조리 시간을 변경하지 않는다.</summary>
        public PattyState TutorialPattyState => TutorialSlot?.model?.State??PattyState.Empty;
        /// <summary>표시 담당이 읽는 안내 슬롯의 실제 상호작용 거리 충족 여부. 입력 차단과 무관한 위치 판정이다.</summary>
        public bool IsTutorialInRange => player!=null&&TutorialSlot?.interactionPoint!=null&&
            ((Vector2)(player.position-TutorialSlot.interactionPoint.position)).sqrMagnitude<=interactionDistance*interactionDistance;

        /// <summary>튜토리얼 표시 담당이 실제 패티 조리/완성 후 탐 시간(초)을 읽는다. 설정·슬롯 상태를 변경하지 않는다.</summary>
        public double CookSeconds
        {
            get
            {
                var slot = TutorialSlot;
                return slot != null && slot.model.State != PattyState.Empty && slot.activeCookSeconds > 0
                    ? slot.activeCookSeconds : NextCookSeconds;
            }
        }
        /// <summary>튜토리얼 표시 담당이 읽는 패티 완성 후 타기까지의 시간(초). 설정·슬롯 상태를 변경하지 않는다.</summary>
        public double BurnAfterSeconds => burnAfterSeconds;
        /// <summary>프론트 표시용 임시 보관 개수(개). 실제 인벤토리가 연결되면 증가하지 않는다.</summary>
        public int TemporaryCookedPattyCount => temporaryCookedPattyCount;
        /// <summary>프론트 표시용 현재 슬롯 인덱스(왼쪽부터 0~3). 범위 밖/차단 시 -1.</summary>
        public int SelectedSlotIndex => selectedSlotIndex;

        /// <summary>프론트 UI가 창을 열고 닫을 때 true/false로 입력 차단 요청. 시간/재화는 변경하지 않는다.</summary>
        public void SetInputBlocked(bool blocked) { inputBlocked = blocked; }

        /// <summary>
        /// 주방 설치 담당이 Start 전에 호출. player/4개 바닥점/4개 패티/공유 안내/실제 보관함/이미지를 연결한다.
        /// 기존 씬을 수정하지 않고 자동 생성한 그릴에만 사용한다. 배열은 왼쪽부터 4개여야 한다.
        /// </summary>
        public void Configure(Transform character, Transform[] points, SpriteRenderer[] patties,
            SpriteRenderer prompt, KitchenPattyInventory inventory, KitchenCookingConfig config)
        {
            player = character;
            slots = new Slot[4];
            for (int i = 0; i < 4; i++)
                slots[i] = new Slot { interactionPoint = points[i], pattyRenderer = patties[i] };
            promptRenderer = prompt;
            rawPatty = config.rawPatty; halfCookedPatty = config.halfPatty;
            cookedPatty = config.cookedPatty; burntPatty = config.burntPatty;
            cookPrompt = config.cookPrompt; collectPrompt = config.collectPrompt;
            interactionDistance = config.interactionDistance;
            cookSeconds = config.cookSeconds; burnAfterSeconds = config.burnAfterSeconds;
            float scale = config.pattyWidth / Mathf.Max(0.01f, rawPatty.bounds.size.x);
            pattyScale = new Vector2(scale, scale);
            scale = config.promptWidth / Mathf.Max(0.01f, cookPrompt.bounds.size.x);
            promptScale = new Vector2(scale, scale);
            promptOffset = config.promptOffset;
            ConnectPresentation(inventory, config);
        }

        /// <summary>설치 담당이 기존 그릴의 기준점은 보존하면서 실제 보관함과 슬롯 효과를 연결한다. 지급하지 않는다.</summary>
        public void ConnectPresentation(KitchenPattyInventory inventory, KitchenCookingConfig config)
        {
            pattyReceiver = inventory;
            usesReceiver = inventory != null;
            cookingConfig = config;
            cookSeconds = config.cookSeconds;
            burnAfterSeconds = config.PattyBurnAfterSeconds(GameplayLoadingBridge.ShopSession.GetAppliedLevel(ProgressionSettings.PattyBurnGuardId));
            if (slots == null) return;
            foreach (Slot slot in slots)
            {
                if (slot == null || slot.pattyRenderer == null || slot.visual != null) continue;
                var obj = new GameObject("CookingVisual");
                obj.transform.SetParent(slot.pattyRenderer.transform.parent, false);
                obj.transform.position = slot.pattyRenderer.transform.position;
                slot.visual = obj.AddComponent<GrillSlotVisual>();
                slot.visual.Initialize(config, SortingLayer.NameToID(sortingLayerName), pattySortingOrder);
            }
        }

        /// <summary>공유 F 라우터가 현재 플레이어에서 접근 가능한 가장 가까운 그릴 칸까지의 거리 제곱을 읽는다.</summary>
        public float InteractionDistanceSquared
        {
            get
            {
                if (!isActiveAndEnabled || !CanInteract()) return float.PositiveInfinity;
                int index = FindNearestSlot();
                return index < 0 ? float.PositiveInfinity : ((Vector2)(player.position - slots[index].interactionPoint.position)).sqrMagnitude;
            }
        }
        private void OnEnable() { GrillInteractionInput.Register(this); }
        private void Start()
        {
            HidePrompt();
            if (!ValidateReferences()) { enabled = false; return; }
            flow = GameFlowController.EnsureExists();
            // 시작 시 한 번만 검색. 비활성 창도 캐시하여 나중에 열릴 때 차단한다.
            ruleWindows = FindObjectsByType<GameRuleUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            usesReceiver = pattyReceiver != null;
            temporaryCookedPattyCount = 0;
            foreach (Slot slot in slots)
            {
                slot.model = new GrillSlotState();
                slot.pattyRenderer.sortingLayerName = sortingLayerName;
                slot.pattyRenderer.sortingOrder = pattySortingOrder;
            }
            if (promptRenderer != null)
            {
                promptRenderer.sortingLayerName = sortingLayerName;
                promptRenderer.sortingOrder = promptSortingOrder;
            }
            RefreshAll();
        }

        private bool ValidateReferences()
        {
            string error = null;
            if (player == null) error = "Player에 Kitchen의 Player를 연결하세요.";
            else if (slots == null || slots.Length != 4) error = "Slots는 정확히 4개여야 합니다.";
            else if (rawPatty == null || halfCookedPatty == null || cookedPatty == null || burntPatty == null)
                error = "패티 Sprite 4종을 모두 연결하세요.";
            else
            {
                for (int i = 0; i < slots.Length && error == null; i++)
                {
                    if (slots[i] == null || slots[i].interactionPoint == null || slots[i].pattyRenderer == null)
                    { error = $"Slots Element {i}의 Interaction Point / Patty Renderer를 연결하세요."; break; }
                    if (slots[i].pattyRenderer == promptRenderer)
                    { error = "패티와 안내에는 서로 다른 SpriteRenderer가 필요합니다."; break; }
                    for (int j = 0; j < i; j++)
                        if (slots[i].interactionPoint == slots[j].interactionPoint ||
                            slots[i].pattyRenderer == slots[j].pattyRenderer)
                            error = "슬롯마다 서로 다른 기준점과 패티 Renderer를 연결하세요.";
                }
            }
            if (error != null)
            {
                Debug.LogError("GrillSystem: " + error + " 수정 후 Play를 재시작하세요.", this);
                return false;
            }
            if (promptRenderer == null || cookPrompt == null || collectPrompt == null)
                Debug.LogWarning("GrillSystem: 안내 참조가 없어 일부 안내는 숨겨집니다. 조리는 동작합니다.", this);
            return true;
        }

        private void Update()
        {
            // scaled deltaTime: 자리를 떠나도 진행, 일시정지 시 정지.
            foreach (Slot slot in slots)
            {
                var before = slot.model.State;
                if (before == PattyState.Empty) slot.activeCookSeconds = 0;
                else if (slot.activeCookSeconds <= 0) slot.activeCookSeconds = NextCookSeconds;
                float duration = slot.activeCookSeconds > 0 ? slot.activeCookSeconds : NextCookSeconds;
                if (GameplayLoadingBridge.IsTutorialMode && !GameplayLoadingBridge.TutorialBurnExplained && GameplayLoadingBridge.GuideStep == TutorialGuideStep.CookPatty)
                {
                    // 첫 시도에는 완성/회수 구간 없이 정확히 1초에 탄다.
                    if (GameplayLoadingBridge.CanGuideTutorial) slot.model.Tick(Time.deltaTime, 1, 0);
                }
                else if(Time.timeScale>0 && slot.model.State==PattyState.Cooking && GameplayLoadingBridge.ConsumeTutorialCookingSkip(false))
                    slot.model.Tick(System.Math.Max(0,duration-slot.model.ElapsedSeconds),duration,burnAfterSeconds);
                else slot.model.Tick(Time.deltaTime,duration,burnAfterSeconds);
                if (before == PattyState.Cooking && slot.model.State == PattyState.Cooked)
                    GameAudio.PlayThrottled(SoundCue.CookingReady, .2f);
            }
            selectedSlotIndex = CanInteract() && GrillInteractionInput.IsNearest(this) ? FindNearestSlot() : -1;
            if (selectedSlotIndex >= 0 && GrillInteractionInput.TryConsumePress(this))
                TryInteract();
            RefreshAll();
        }

        /// <summary>조리 입력 담당의 F/기존 버튼 요청. 가장 가까운 철판 칸만 시작·회수·폐기한다.
        /// 범위 밖/입력 차단/조리 중/보관 실패는 false이며 음식 상태를 유지한다. 빈 칸의 조리 시작 성공에만 시작음을 한 번 재생한다.</summary>
        public bool TryInteract()
        {
            if (!CanInteract() || !GrillInteractionInput.IsNearest(this)) return false;
            int index = FindNearestSlot();
            if (index < 0) return false;
            var model = slots[index].model;
            var previousState = model.State;
            bool wasEmpty = previousState == PattyState.Empty;
            if (wasEmpty) slots[index].activeCookSeconds = NextCookSeconds;
            bool changed = model.TryInteract(TryStoreCookedPatty);
            if (changed && wasEmpty && model.State == PattyState.Cooking) GameAudio.Play(SoundCue.GrillStart);
            if (changed && previousState == PattyState.Cooked) GameAudio.Play(SoundCue.FoodPickup);
            if (changed && previousState == PattyState.Burnt) GameAudio.Play(SoundCue.Discard);
            if (!changed && previousState == PattyState.Cooked) { GameAudio.PlayThrottled(SoundCue.Rejected, .25f); KitchenInventoryView.HighlightFull(); }
            RefreshAll();
            return changed;
        }

        private bool CanInteract()
        {
            if (GameplayLoadingBridge.IsTutorialMode &&
                (GameplayLoadingBridge.GuideStep != TutorialGuideStep.CookPatty ||
                (TutorialPattyState == PattyState.Burnt && !GameplayLoadingBridge.TutorialBurnExplained))) return false;
            if (player != null && !CookAndRun.Stage5.Stage5KitchenPresentation.CanUseKitchenAt(player.position)) return false;
            if (!isActiveAndEnabled || player == null || inputBlocked || BurgerAssemblyOverlay.BlocksKitchenInput || Time.timeScale <= 0f ||
                flow == null || flow.IsLoading || (flow.HasRun && !flow.CanAcceptActions) ||
                Input.GetKeyDown(KeyCode.Escape)) return false;
            foreach (GameRuleUI window in ruleWindows)
                if (window != null && window.IsOpen) return false;
            foreach (GameObject panel in inputBlockingPanels)
                if (panel != null && panel.activeInHierarchy) return false;
            return true;
        }

        private int FindNearestSlot()
        {
            float nearest = interactionDistance * interactionDistance;
            int result = -1;
            for (int i = 0; i < slots.Length; i++)
            {
                if (GameplayLoadingBridge.IsTutorialMode && i != 0) continue;
                if (slots[i].interactionPoint == null) continue;
                float distance = ((Vector2)(player.position - slots[i].interactionPoint.position)).sqrMagnitude;
                // 동거리면 왼쪽(작은 인덱스) 유지. Z 거리는 비교하지 않는다.
                if (distance <= nearest && (result < 0 || distance < nearest))
                { nearest = distance; result = i; }
            }
            return result;
        }

        private bool TryStoreCookedPatty()
        {
            // 연결했던 실제 수신기가 파괴/비활성이면 임시 지급으로 대체하지 않는다.
            if (usesReceiver)
                return pattyReceiver != null && pattyReceiver.isActiveAndEnabled && pattyReceiver.TryAddCookedPatty();
            temporaryCookedPattyCount++;
            Debug.Log($"GrillSystem: 구운 패티 임시 보관 {temporaryCookedPattyCount}개 (실제 인벤토리 아님)", this);
            return true;
        }

        private void RefreshAll()
        {
            foreach (Slot slot in slots)
            {
                slot.RefreshDebug();
                if (slot.visual != null) slot.visual.Refresh(slot.model.State, slot.model.ElapsedSeconds, slot.activeCookSeconds > 0 ? slot.activeCookSeconds : NextCookSeconds, burnAfterSeconds);
                if (slot.pattyRenderer == null) continue;
                Sprite sprite = null;
                switch (slot.model.State)
                {
                    case PattyState.Cooking:
                        sprite = slot.model.ElapsedSeconds >= (slot.activeCookSeconds > 0 ? slot.activeCookSeconds : NextCookSeconds) * 0.5 ? halfCookedPatty : rawPatty;
                        break;
                    case PattyState.Cooked: sprite = cookedPatty; break;
                    case PattyState.Burnt: sprite = burntPatty; break;
                }
                slot.pattyRenderer.sprite = sprite;
                slot.pattyRenderer.enabled = sprite != null;
                slot.pattyRenderer.transform.localScale = new Vector3(pattyScale.x, pattyScale.y, 1f);
            }
            HidePrompt();
            if (selectedSlotIndex < 0 || promptRenderer == null) return;
            Slot selected = slots[selectedSlotIndex];
            if (selected.pattyRenderer == null) return;
            Sprite prompt = selected.model.State == PattyState.Empty ? cookPrompt
                : selected.model.State == PattyState.Cooked ? collectPrompt
                : selected.model.State == PattyState.Burnt ? discardPrompt : null;
            if (prompt == null) return;
            promptRenderer.sprite = prompt;
            Transform t = promptRenderer.transform;
            float buttonScale=KitchenFoodSprites.InteractionPromptScale(prompt);
            t.localScale = new Vector3(buttonScale, buttonScale, 1f);
            // 안내 원본 Pivot이 좌하단이어도 시각적 중앙을 선택 슬롯 위에 맞춘다.
            t.position = selected.pattyRenderer.transform.position + promptOffset - t.TransformVector(prompt.bounds.center);
            promptRenderer.enabled = true;
        }

        private void HidePrompt() { if (promptRenderer != null) promptRenderer.enabled = false; }
        private void OnDisable() { GrillInteractionInput.Unregister(this); selectedSlotIndex = -1; HidePrompt(); }
        private void OnValidate()
        {
            interactionDistance = Mathf.Max(0.01f, interactionDistance);
            cookSeconds = Mathf.Max(0.01f, cookSeconds);
            burnAfterSeconds = Mathf.Max(0f, burnAfterSeconds);
        }

        private void OnDrawGizmosSelected()
        {
            if (slots == null) return;
            foreach (Slot slot in slots)
            {
                if (slot == null || slot.interactionPoint == null) continue;
                Vector3 p = slot.interactionPoint.position;
                Gizmos.color = Color.cyan;
                // XY 평면의 2D 원 (Z는 상호작용 판정에 포함되지 않는다).
                Vector3 previous = p + Vector3.right * interactionDistance;
                for (int step = 1; step <= 48; step++)
                {
                    float angle = step * Mathf.PI * 2f / 48;
                    Vector3 next = p + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * interactionDistance;
                    Gizmos.DrawLine(previous, next); previous = next;
                }
                Gizmos.DrawSphere(p, 0.04f);
                if (slot.pattyRenderer == null) continue;
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(p, slot.pattyRenderer.transform.position);
                Gizmos.DrawWireSphere(slot.pattyRenderer.transform.position, 0.08f);
            }
        }
    }
}
