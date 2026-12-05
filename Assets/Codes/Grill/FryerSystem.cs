using UnityEngine;
using CookAndRun.Audio;
using CookAndRun.Progression;

namespace CookAndRun.Cooking
{
    /// <summary>기존 튀김기 두 자리에 빈 바구니를 유지하고 각 칸을 독립적으로 조리한다.</summary>
    public sealed class FryerSystem : MonoBehaviour, ICookingInteraction
    {
        private sealed class Slot
        {
            public Transform point;
            public SpriteRenderer basket;
            public GrillSlotVisual visual;
            public FryerSlotState state;
        }
        private Transform player;
        private KitchenPattyInventory inventory;
        private KitchenCookingConfig config;
        private GameRuleUI[] ruleWindows;
        private Slot[] slots;
        private Sprite[][] frames;
        private Sprite cookPrompt, collectPrompt;
        private SpriteRenderer prompt;
        private bool inputBlocked;
        private int selectedSlotIndex = -1;
        private static readonly PattyState[] TutorialSlotOrder = { PattyState.Cooked, PattyState.Burnt, PattyState.Cooking };
        private Slot TutorialSlot
        {
            get
            {
                if(slots==null||slots.Length==0)return null;
                foreach(var state in TutorialSlotOrder)
                    foreach(var slot in slots)if(slot?.state!=null&&slot.state.State==state)return slot;
                return slots[selectedSlotIndex < 0 ? 0 : selectedSlotIndex];
            }
        }
        /// <summary>튜토리얼 프론트의 중복 안내 숨김용 기존 F 표시. 표시만 숨기며 입력 판정은 바꾸지 않는다.</summary>
        public SpriteRenderer TutorialPrompt => prompt;
        /// <summary>튜토리얼 표시 담당의 실제 튀김 바구니 위치(월드 좌표). 아직 없으면 루트 위치다.</summary>
        public Vector3 TutorialTargetPosition => TutorialSlot?.basket!=null?TutorialSlot.basket.transform.position:transform.position;
        /// <summary>프론트가 읽는 안내 바구니의 조리 상태. 음식/시간을 변경하지 않는다.</summary>
        public PattyState TutorialCookingState => TutorialSlot?.state?.State??PattyState.Empty;
        /// <summary>프론트 표시 담당이 읽는 실제 바구니 앞 근접 여부. 설치 전에는 false다.</summary>
        public bool IsTutorialInRange => player!=null&&config!=null&&TutorialSlot?.point!=null&&
            ((Vector2)(player.position-TutorialSlot.point.position)).sqrMagnitude<=config.interactionDistance*config.interactionDistance;

        /// <summary>표시 담당이 읽는 선택된 튀김 칸(왼쪽 0, 오른쪽 1). 접근/입력 불가면 -1.</summary>
        public int SelectedSlotIndex => selectedSlotIndex;
        /// <summary>튜토리얼 표시 담당이 읽는 안내 바구니의 완성까지 게임 시간(초). 설치 전에는 0이다.</summary>
        public double CookSeconds => TutorialSlot?.state?.CookSeconds ?? 0;
        /// <summary>튜토리얼 표시 담당이 읽는 안내 바구니의 완성 후 타기까지 게임 시간(초). 설치 전에는 0이다.</summary>
        public double BurnAfterSeconds => TutorialSlot?.state?.BurnAfterSeconds ?? 0;
        /// <summary>표시/검증 담당이 0~1 칸의 현재 조리 상태를 읽는다. 범위 밖은 Empty.</summary>
        public PattyState GetSlotState(int index) => slots != null && index >= 0 && index < slots.Length ? slots[index].state.State : PattyState.Empty;
        /// <summary>공유 F 라우터가 접근 가능한 가장 가까운 튀김 칸까지의 거리 제곱을 읽는다. 불가하면 양의 무한대.</summary>
        public float InteractionDistanceSquared
        {
            get
            {
                if (!CanInteract()) return float.PositiveInfinity;
                int index = FindNearestSlot();
                return index < 0 ? float.PositiveInfinity : ((Vector2)(player.position - slots[index].point.position)).sqrMagnitude;
            }
        }
        /// <summary>주방 설치 담당이 시작 전에 연결한다. 기존 배경의 두 튀김기 범위에 바구니를 자동 배치하며 아이템을 지급하지 않는다.</summary>
        public void Initialize(Transform character, KitchenPattyInventory target, SpriteRenderer background, KitchenCookingConfig settings)
        {
            player = character; inventory = target; config = settings;
            ruleWindows = FindObjectsByType<GameRuleUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            frames = new Sprite[2][];
            for (int side = 0; side < 2; side++)
            {
                frames[side] = new Sprite[9];
                for (int frame = 0; frame < 9; frame++) frames[side][frame] = KitchenFoodSprites.FryerBasket(config, side, frame);
            }
            cookPrompt = KitchenFoodSprites.Crop(config.fryPromptTexture, config.fryCookPromptRect, config.fryPromptSourceSize, "FryCookPrompt");
            collectPrompt = KitchenFoodSprites.Crop(config.fryPromptTexture, config.fryCollectPromptRect, config.fryPromptSourceSize, "FryCollectPrompt");
            slots = new Slot[2];
            Bounds bounds = background.sprite.bounds;
            for (int i = 0; i < slots.Length; i++)
            {
                var root = new GameObject("FryerSlot" + (i + 1)); root.transform.SetParent(transform, false);
                // 배경에 들어 있는 원래 바구니의 픽셀 영역과 같은 위치·크기로 겹친다.
                Rect mapped = config.fryerMapRects[i];
                Vector2 center = mapped.center;
                Vector3 position = background.transform.TransformPoint(new Vector3(
                    bounds.min.x + bounds.size.x * center.x / config.fryerMapSourceSize.x,
                    bounds.min.y + bounds.size.y * center.y / config.fryerMapSourceSize.y, 0));
                var point = new GameObject("InteractionPoint"); point.transform.SetParent(root.transform, false);
                point.transform.position = new Vector3(position.x, player.position.y, 0);
                var basket = new GameObject("Basket").AddComponent<SpriteRenderer>(); basket.transform.SetParent(root.transform, false);
                basket.transform.position = new Vector3(position.x, position.y, 0);
                basket.sprite = frames[i][0]; basket.sortingLayerID = background.sortingLayerID; basket.sortingOrder = 6;
                float scaleX = background.transform.TransformVector(Vector3.right * bounds.size.x).magnitude
                    * mapped.width / config.fryerMapSourceSize.x / frames[i][0].bounds.size.x;
                float scaleY = background.transform.TransformVector(Vector3.up * bounds.size.y).magnitude
                    * mapped.height / config.fryerMapSourceSize.y / frames[i][0].bounds.size.y;
                basket.transform.localScale = new Vector3(scaleX, scaleY, 1);
                var visual = new GameObject("FryingVisual").AddComponent<GrillSlotVisual>();
                visual.transform.SetParent(root.transform, false); visual.transform.position = basket.transform.position;
                visual.Initialize(config, background.sortingLayerID, 6, config.pattyWidth, -0.6f, 0.9f);
                slots[i] = new Slot { point = point.transform, basket = basket, visual = visual,
                    state = FryerCookingRuntime.ConnectSlot(i, config) };
            }
            prompt = new GameObject("FryerPrompt").AddComponent<SpriteRenderer>(); prompt.transform.SetParent(transform, false);
            prompt.sortingLayerID = background.sortingLayerID; prompt.sortingOrder = 20;
            RefreshAll();
        }
        /// <summary>프론트가 제조/포장 화면을 열고 닫을 때 호출. 조리는 계속되며 F와 안내만 차단한다.</summary>
        public void SetInputBlocked(bool blocked) { inputBlocked = blocked; selectedSlotIndex = -1; RefreshAll(); }
        private void OnEnable() { GrillInteractionInput.Register(this); }
        private void OnDisable() { GrillInteractionInput.Unregister(this); if (prompt != null) prompt.enabled = false; }
        private bool CanInteract()
        {
            if (GameplayLoadingBridge.IsTutorialMode)
            {
                var step = GameplayLoadingBridge.GuideStep;
                if (CookAndRun.Delivery.Stage1HUD.ReadingChefDialogue ||
                    (step != TutorialGuideStep.RetryFries && (step != TutorialGuideStep.FryFries || TutorialCookingState != PattyState.Empty))) return false;
            }
            if (player != null && !CookAndRun.Stage5.Stage5KitchenPresentation.CanUseKitchenAt(player.position)) return false;
            if (!isActiveAndEnabled || slots == null || player == null || !player.gameObject.activeInHierarchy ||
                inventory == null || inputBlocked || BurgerAssemblyOverlay.BlocksKitchenInput || Time.timeScale <= 0 || Input.GetKeyDown(KeyCode.Escape)) return false;
            var flow = GameFlowController.Instance;
            if (flow != null && flow.IsLoading) return false;
            foreach (var window in ruleWindows) if (window != null && window.IsOpen) return false;
            return true;
        }
        private int FindNearestSlot()
        {
            float best = config.interactionDistance * config.interactionDistance;
            int result = -1;
            var occupied = GameplayLoadingBridge.IsTutorialMode ? TutorialSlot : null;
            if (occupied?.state.State == PattyState.Empty) occupied = null;
            for (int i = 0; i < slots.Length; i++)
            {
                if (occupied != null && slots[i] != occupied) continue;
                float distance = ((Vector2)(player.position - slots[i].point.position)).sqrMagnitude;
                if (distance <= best && (result < 0 || distance < best)) { best = distance; result = i; }
            }
            return result;
        }
        /// <summary>조리 입력 담당의 F 요청. 가장 가까운 조리 기구/칸만 시작·회수·폐기한다. 범위 밖/차단/조리 중/보관함 만원이면 false.</summary>
        public bool TryInteract()
        {
            if (!CanInteract() || !GrillInteractionInput.IsNearest(this)) return false;
            int index = FindNearestSlot();
            if (index < 0) return false;
            var previousState = slots[index].state.State;
            bool wasEmpty = previousState == PattyState.Empty;
            bool changed = slots[index].state.TryInteract(() => inventory.TryAddItem(FoodItem.FrenchFries));
            if (changed && wasEmpty && slots[index].state.State == PattyState.Cooking) GameAudio.Play(SoundCue.FryerStart);
            if (changed && previousState == PattyState.Cooked) GameAudio.Play(SoundCue.FoodPickup);
            if (changed && previousState == PattyState.Burnt) GameAudio.Play(SoundCue.Discard);
            if (!changed && previousState == PattyState.Cooked) { GameAudio.PlayThrottled(SoundCue.Rejected, .25f); KitchenInventoryView.HighlightFull(); }
            RefreshAll();
            return changed;
        }
        private void Update()
        {
            if (slots == null) return;
            // 경과 시간은 씬을 넘겨 유지되는 FryerCookingRuntime에서 한 번만 갱신한다.
            selectedSlotIndex = CanInteract() && GrillInteractionInput.IsNearest(this) ? FindNearestSlot() : -1;
            if (selectedSlotIndex >= 0 && GrillInteractionInput.TryConsumePress(this)) TryInteract();
            RefreshAll();
        }
        private void RefreshAll()
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                slot.basket.sprite = frames[i][slot.state.FrameIndex];
                slot.visual.Refresh(slot.state.State, slot.state.ElapsedSeconds, (float)slot.state.CookSeconds, (float)slot.state.BurnAfterSeconds);
            }
            if (prompt == null) return;
            prompt.enabled = false;
            if (selectedSlotIndex < 0) return;
            var selected = slots[selectedSlotIndex];
            prompt.sprite = selected.state.State == PattyState.Empty ? cookPrompt : selected.state.State == PattyState.Cooked ? collectPrompt : null;
            if (prompt.sprite == null) return;
            float scale = KitchenFoodSprites.InteractionPromptScale(prompt.sprite);
            prompt.transform.localScale = new Vector3(scale, scale, 1);
            prompt.transform.position = selected.basket.transform.position + config.fryerPromptOffset;
            prompt.enabled = true;
        }
        private void OnDestroy()
        {
            if (frames != null) foreach (var side in frames) foreach (var sprite in side) Release(sprite);
            Release(cookPrompt); Release(collectPrompt);
        }
        private static void Release(Sprite sprite)
        {
            if (sprite == null) return;
            if (Application.isPlaying) Destroy(sprite); else DestroyImmediate(sprite);
        }
    }
}
