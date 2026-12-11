using System;
using CookAndRun.Audio;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using CookAndRun.Presentation;
using CookAndRun.Progression;

namespace CookAndRun.Cooking
{
    /// <summary>포장대 입력과 저장 요청의 연결 창구. Kitchen 원본 씬을 수정하지 않고 자동 연결한다.</summary>
    public sealed class PackingController : MonoBehaviour, ICookingInteraction
    {
        private static PackingState shared;
        private static PackingController openPacking, activeStation;
        /// <summary>튀김 시간 담당이 읽는다. 포장 창만 열린 경우 true이며 실제 로딩/일시정지는 false다.
        /// 학교 포장은 플레이어 입력만 막고 영업 시간도 흐른다. 기존 단계의 포장 시계 정책은 유지한다.</summary>
        public static bool AllowsBackgroundCooking => openPacking != null && openPacking.CanUseOpenPacking;
        private readonly HashSet<int> selected = new HashSet<int>();
        private KitchenPattyInventory inventory;
        private PlayerMovement player;
        private PackingView view;
        private SpriteRenderer prompt, openPrompt;
        private Sprite promptSprite;
        private PackingSettings settings;
        private Vector3 table;
        /// <summary>튜토리얼 표시 담당이 F 안내의 중복 표시만 숨길 때 읽는다. 음식/키 입력은 유지한다.</summary>
        public SpriteRenderer TutorialDepositPrompt => prompt;
        /// <summary>튜토리얼 표시 담당이 C 안내의 중복 표시만 숨길 때 읽는다. 음식/키 입력은 유지한다.</summary>
        public SpriteRenderer TutorialOpenPrompt => openPrompt;
        /// <summary>튜토리얼 프론트가 읽는 실제 포장대 월드 위치. 음식/창을 변경하지 않는다.</summary>
        public Vector3 TutorialTargetPosition => table;
        /// <summary>프론트가 읽는 포장대 근접 여부. 설치 전에는 false다.</summary>
        public bool IsTutorialInRange => settings!=null&&player!=null&&Mathf.Abs(player.transform.position.x-table.x)<=settings.interactionDistance;
        private GameRuleUI[] windows;
        private GameFlowController flow;
        private int loadingId;
        private bool holdsLoading;
        private bool holdsSchoolInput;
        private bool CanUseOpenPacking => IsOpen && isActiveAndEnabled && (holdsSchoolInput ?
            GameplayLoadingBridge.CanUseSchoolPacking(this,loadingId) : holdsLoading && GameplayLoadingBridge.CanUseOwnedOverlay(loadingId));
        /// <summary>프론트/B 표시 담당이 읽는 현재 대기 음식/봉투. 직접 변경 대신 이 컨트롤러의 요청 함수를 사용한다. 씬 왕복에는 보존하고 Play 재시작 시 초기화한다.</summary>
        public PackingState State => shared;
        /// <summary>표시 담당: 포장대 보관분과 배달 가방의 남은 봉투 합계(개).</summary>
        public int TotalBagCount => (shared?.Bags.Count??0)+(CookAndRun.Delivery.Stage1Run.Instance?.Batch?.Delivery.BagCount??0);
        /// <summary>프론트가 현재 포장 창 표시 여부를 읽는다. 새 창이 열렸을 때 이 값과 State를 즉시 읽어 갱신한다.</summary>
        public bool IsOpen { get; private set; }
        /// <summary>포장 프론트의 다음 봉투용 메모. 0은 없음, 101~105는 배달지 슬롯 번호다. 튜토리얼의 101은 주택이다.</summary>
        public int BagNoteRoom {get;private set;}
        /// <summary>열린 포장창에서 다음 봉투의 배달지 슬롯을 고른다. 잘못된 슬롯/닫힌 창/일시정지는 false이며 기존 메모를 보존한다.</summary>
        public bool SelectBagNote(int room) {
            var run = CookAndRun.Delivery.Stage1Run.Instance;
            if (!CanUseOpenPacking || run == null || (room != 0 &&
                (room < 101 || room > 105 || string.IsNullOrEmpty(run.BagNoteDestination(room - 101))))) return false;
            BagNoteRoom = room;
            NotifyChanged();
            return true;
        }
        /// <summary>포장 창에서 선택한 실제 봉투를 해체한다. 배달을 마쳤거나 이미 풀린 봉투는 false다.</summary>
        public bool TryUnpack(string id)
        {
            var run = CookAndRun.Delivery.Stage1Run.Instance;
            if (!CanUseOpenPacking || !shared.TryUnpack(id, bagId => run?.Batch?.Delivery.RemoveBag(bagId) == true)) return false;
            run?.SetBagNote(id, null);
            selected.Clear();
            NotifyChanged();
            view.ShowMessage("봉투를 풀었어요. 음식은 포장대로 돌아갔어요.");
            return true;
        }
        /// <summary>프론트/B 담당: OnEnable에서 구독, OnDisable에서 해제. 이동/선택/포장 후 발생한다. 새 화면에서는 State와 IsSelected를 먼저 읽는다. 이벤트에서 음식을 재차 차감하지 않는다.</summary>
        public event Action Changed;
        /// <summary>F 공유 입력 담당용 접근 거리 제곱(월드 단위²). 차단/포장 창 열림/접근 불가 시 무한대다.</summary>
        public float InteractionDistanceSquared
        {
            get
            {
                if (!CanAct() || IsOpen) return float.PositiveInfinity;
                float distance = Mathf.Abs(player.transform.position.x - table.x);
                return distance <= settings.interactionDistance ? distance * distance : float.PositiveInfinity;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() { shared = null; openPacking = null; activeStation = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= SceneLoaded; SceneManager.sceneLoaded += SceneLoaded;
        }
        private static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!CookAndRun.Progression.GameplayLoadingBridge.IsKitchenScene(scene.name)) return;
            if (CookAndRun.Progression.GameplayLoadingBridge.IsStage5KitchenScene(scene.name)) CookAndRun.Stage5.Stage5KitchenPresentation.Prepare(scene);
            foreach (var root in scene.GetRootGameObjects()) if (root.GetComponentInChildren<PackingController>(true) != null) return;
            var rootObject = new GameObject("PackingStation"); SceneManager.MoveGameObjectToScene(rootObject, scene);
            rootObject.AddComponent<PackingController>();
        }
        /// <summary>새 게임/본편 재도전에서만 호출. 일반 주방·배달 왕복에서는 호출하지 않아 미포장 음식과 봉투를 보존한다.</summary>
        public static void ResetForNewAttempt() { shared=null; }
        /// <summary>자동 튀김 시간 담당만 완성 순간 호출한다. 구매/진행/포장대 준비 상태가 유효할 때 한 개 입고하고 UI를 알린다.
        /// 실패는 false이며 원본 바구니는 유지해야 한다. 수량·시간을 UI에서 재차 변경하지 않는다.</summary>
        public static bool TryReceiveAutomaticFries()
        {
            if (shared == null || GameplayLoadingBridge.IsSystemMenuOpen || !GameplayLoadingBridge.CanAdvanceBackgroundCooking(AllowsBackgroundCooking) ||
                GameplayLoadingBridge.ShopSession.GetPurchaseLevel(ProgressionSettings.AutoFryMachineId) == 0 || !shared.TryAddAutomaticFries()) return false;
            if (activeStation != null) activeStation.NotifyChanged();
            return true;
        }
        /// <summary>아파트 출발 직전 호출. A가 허용한 현재 시도에 봉투를 인계하고 수락된 원본만 소비한다.
        /// 반환값은 이동 개수(개). 종료/로딩/중복 인계는 0이며 기존 저장 봉투는 유지한다.</summary>
        public int TransferToDelivery(CookAndRun.Delivery.Stage1Run run)
        {
            if(run==null || shared==null || IsOpen || !CanAct())return 0;
            int token=run.AttemptToken;
            int moved=shared.TransferAccepted(b=>run.TryReceiveCookedBag(CookAndRun.Delivery.PackedBagAdapter.Convert(b),token));
            if(moved>0)NotifyChanged();return moved;
        }
        private void Start()
        {
            player = FindFirstObjectByType<PlayerMovement>(); inventory = FindFirstObjectByType<KitchenPattyInventory>();
            SpriteRenderer background = null;
            foreach (var renderer in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                if (renderer.name == "Kitchen" && renderer.gameObject.scene == gameObject.scene) background = renderer;
            settings = Resources.Load<PackingSettings>("PackingSettings");
            if (settings == null || player == null || inventory == null || background == null || background.sprite == null)
            { Debug.LogError("PackingStation: 포장 설정/플레이어/인벤토리/배경 연결을 확인하세요."); enabled = false; return; }
            if (shared == null) shared = new PackingState(settings.bagCapacity);
            flow = GameFlowController.EnsureExists(); windows = FindObjectsByType<GameRuleUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (CookAndRun.Progression.GameplayLoadingBridge.IsStage5KitchenScene(gameObject.scene.name)) { settings = UnityEngine.Object.Instantiate(settings); settings.tablePoint = new Vector2(1515, 310); gameObject.AddComponent<CookAndRun.Stage5.Stage5OwnedConfig>().asset = settings; }
            Bounds bounds = background.sprite.bounds;
            table = background.transform.TransformPoint(new Vector3(bounds.min.x + bounds.size.x * settings.tablePoint.x / 2048,
                bounds.min.y + bounds.size.y * settings.tablePoint.y / 682, 0));
            view = gameObject.AddComponent<PackingView>(); view.Initialize(this);
            promptSprite = view.DepositSprite;
            prompt = new GameObject("PackingDepositPrompt").AddComponent<SpriteRenderer>(); prompt.transform.SetParent(transform, false);
            prompt.sprite = promptSprite; prompt.sortingLayerID = background.sortingLayerID; prompt.sortingOrder = 30;
            if (promptSprite != null) prompt.transform.localScale = Vector3.one * (KitchenFoodSprites.InteractionPromptScale(promptSprite));
            prompt.transform.position = table + Vector3.up * 1.05f;
            openPrompt = new GameObject("PackingOpenPrompt").AddComponent<SpriteRenderer>();
            openPrompt.transform.SetParent(transform, false); openPrompt.sprite = view.OpenSprite;
            openPrompt.sortingLayerID = background.sortingLayerID; openPrompt.sortingOrder = 30;
            if (openPrompt.sprite != null) openPrompt.transform.localScale = Vector3.one * (KitchenFoodSprites.InteractionPromptScale(openPrompt.sprite));
            openPrompt.transform.position = table + Vector3.up * 1.75f;
            prompt.enabled = openPrompt.enabled = false;
        }
        private bool IsNearTable() => player != null && settings != null &&
            Mathf.Abs(player.transform.position.x - table.x) <= settings.interactionDistance;
        private bool CanAct()
        {
            if (GameplayLoadingBridge.IsTutorialMode && GameplayLoadingBridge.GuideStep != TutorialGuideStep.DepositFoods && GameplayLoadingBridge.GuideStep != TutorialGuideStep.PackBag && GameplayLoadingBridge.GuideStep != TutorialGuideStep.Deliver) return false;
            if (player != null && !CookAndRun.Stage5.Stage5KitchenPresentation.CanUseKitchenAt(player.transform.position)) return false;
            if (BurgerAssemblyOverlay.BlocksKitchenInput || !isActiveAndEnabled || settings == null || player == null || inventory == null || Time.timeScale <= 0) return false;
            if (flow != null && flow.IsLoading) return false;
            if (windows != null) foreach (var window in windows) if (window != null && window.IsOpen) return false;
            return true;
        }
        private void OnEnable() { activeStation = this; GrillInteractionInput.Register(this); }
        private void Update()
        {
            if (view == null) return;
            if (IsOpen && holdsSchoolInput && !GameplayLoadingBridge.OwnsSchoolPacking(this,loadingId)) SetOpen(false);
            if (GameplayLoadingBridge.IsSystemMenuOpen) return;
            if (Input.GetKeyDown(KeyCode.C)) SetOpen(!IsOpen);
            else if (IsOpen && Input.GetKeyDown(KeyCode.Escape) && !GameplayLoadingBridge.PauseShortcutConsumedThisFrame) {GameplayLoadingBridge.ConsumePauseShortcut();SetOpen(false);}
            if (!IsOpen && CanAct() && GrillInteractionInput.TryConsumePress(this)) TryDeposit();
            if (prompt != null) prompt.enabled = !float.IsPositiveInfinity(InteractionDistanceSquared) && GrillInteractionInput.IsNearest(this);
            if (openPrompt != null) openPrompt.enabled = !IsOpen && CanAct() && IsNearTable() &&
                (!GameplayLoadingBridge.IsTutorialMode || GameplayLoadingBridge.GuideStep == TutorialGuideStep.PackBag);
            view.SetHudVisible(IsOpen);
            if (CanUseOpenPacking)
            {
                view.ReadOrderShortcuts();
                ReadPackingKeyboardInput();
            }
        }
        private void ReadPackingKeyboardInput()
        {
            if (TutorialControls.Pressed(TutorialControl.PackingUp)) view.MoveFoodFocus(0, -1);
            else if (TutorialControls.Pressed(TutorialControl.PackingDown)) view.MoveFoodFocus(0, 1);
            else if (TutorialControls.Pressed(TutorialControl.PackingLeft)) view.MoveFoodFocus(-1, 0);
            else if (TutorialControls.Pressed(TutorialControl.PackingRight)) view.MoveFoodFocus(1, 0);
            else if (UnityEngine.InputSystem.Keyboard.current?.fKey.wasPressedThisFrame == true ||
                TutorialControls.Pressed(TutorialControl.PackingSelect)) view.ToggleFocusedFood();
            else if (TutorialControls.Pressed(TutorialControl.PackingFinish)) TryPackSelected();
        }
        /// <summary>포장대 F/버튼 담당이 호출. 가까운 기구 우선권과 입력 허용 조건을 만족할 때 완성 음식 전부 이동한다.
        /// 반환값은 이동 개수(개), 실패/완성 음식 없음은 0. 패티는 유지하고 UI는 추가 차감하지 않는다.</summary>
        public int TryDeposit()
        {
            if (float.IsPositiveInfinity(InteractionDistanceSquared) || !GrillInteractionInput.IsNearest(this)) return 0;
            int moved = inventory.MoveFinishedFoodsTo(shared);
            if (moved == 0) GameAudio.Play(SoundCue.Rejected);
            else GameAudio.Play(SoundCue.FoodDeposit);
            selected.Clear(); NotifyChanged();
            view.ShowMessage(moved > 0 ? moved + "개를 포장대로 옮겼어요." : "옮길 완성 음식이 없어요. 패티는 조리 인벤토리에 남습니다.");
            return moved;
        }
        /// <summary>프론트/C 입력 담당이 포장 창을 열거나 닫는다. true는 열기, false는 닫기. 포장대 범위 밖/로딩/다른 안내/일시정지 중 열기는 false.
        /// 학교와 스튜디오 결승에서는 입력만 잠그고 시계/조리는 계속 진행한다. 닫기/중단 때 자기 잠금만 해제하며 음식 선택은 유지한다.</summary>
        public bool SetOpen(bool open)
        {
            if (view == null || open == IsOpen) return false;
            if (open && GameplayLoadingBridge.IsTutorialMode && GameplayLoadingBridge.GuideStep != TutorialGuideStep.PackBag) return false;
            if (open && (!CanAct() || !IsNearTable())) return false;
            var run=CookAndRun.Delivery.Stage1Run.Instance;
            if(open && run!=null && (run.IsSchool || run.IsStudio)) {
                loadingId=GameplayLoadingBridge.BeginSchoolPacking(this);
                if(loadingId<0)return false;
                holdsSchoolInput=true;
            }
            IsOpen = open;
            if (open) {
                GameAudio.Play(SoundCue.BagOpen);
                if(!holdsSchoolInput){loadingId = flow.BeginLoading(); holdsLoading = true;}
                openPacking = this;
            }
            else { ReleaseLoading(); GameAudio.Play(SoundCue.Cancel); }
            run?.hud?.SetPackingOverlayVisible(open);
            view.SetOpen(open); NotifyChanged(); return true;
        }
        /// <summary>선택 표시 담당이 0 기반 대기 슬롯의 선택 여부를 읽는다.</summary>
        public bool IsSelected(int index) => selected.Contains(index);
        /// <summary>열린 포장 창의 음식 클릭 담당이 선택/해제를 요청한다. 잘못된 번호/닫힌 창은 false, 변경 성공은 true다.</summary>
        public bool ToggleSelection(int index)
        {
            if (!CanUseOpenPacking || index < 0 || index >= shared.Count) return false;
            if (!selected.Add(index)) selected.Remove(index);
            NotifyChanged(); return true;
        }
        /// <summary>포장 버튼 담당이 호출. 빈 선택/가방 만원/닫힌 창/튜토리얼 주택 메모 미선택이면 false이며 음식은 유지된다.
        /// 성공 시 선택 음식만 종이봉투 하나로 저장하고 선택을 비운다. 실제 주문/재화/시간 판정은 변경하지 않는다.</summary>
        public bool TryPackSelected()
        {
            if (!CanUseOpenPacking) return false;
            var run = CookAndRun.Delivery.Stage1Run.Instance;
            if (run?.IsTutorial == true && GameplayLoadingBridge.GuideStep == TutorialGuideStep.PackBag && BagNoteRoom == 0)
            {
                GameAudio.Play(SoundCue.Rejected);
                view.ShowMessage("‘주택’ 메모지를 먼저 고르세요.");
                return false;
            }
            if (TotalBagCount >= shared.BagCapacity) {GameAudio.Play(SoundCue.Rejected);view.ShowMessage("배달 가방이 가득 찼어요. 먼저 배달을 완료해 주세요.");return false;}
            var snapshot=view.CapturePacking();
            if (!shared.TryPack(new SortedSet<int>(selected), out var bag))
            { GameAudio.Play(SoundCue.Rejected); view.ShowMessage(shared.Bags.Count >= shared.BagCapacity ? "배달 가방이 가득 찼어요. 음식은 그대로 유지됩니다." : "봉투에 함께 담을 음식을 먼저 선택해 주세요."); return false; }
            string destination = BagNoteRoom == 0 ? null : run?.BagNoteDestination(BagNoteRoom - 101);
            run?.SetBagNote(bag.Id, destination);
            GameAudio.Play(SoundCue.Packed); selected.Clear(); NotifyChanged();
            view.FocusNextBag();
            view.PlayPacking(snapshot,TotalBagCount-1);
            view.ShowMessage(bag.Contents.Count + "개를 종이봉투에 담았어요." + (destination == null ? "" : "  ·  " + run.ReadBagNote(bag.Id)));
            return true;
        }
        private void NotifyChanged()
        {
            if (Changed == null) return;
            foreach (Action listener in Changed.GetInvocationList()) try { listener(); } catch (Exception error) { Debug.LogException(error, this); }
        }
        private void ReleaseLoading() {
            if (openPacking == this) openPacking = null;
            if (holdsSchoolInput) GameplayLoadingBridge.EndSchoolPacking(this,loadingId);
            if (holdsLoading && flow != null) flow.EndLoading(loadingId);
            holdsSchoolInput=false;holdsLoading=false;
        }
        private void OnDisable()
        {
            if (activeStation == this) activeStation = null;
            if (IsOpen) CookAndRun.Delivery.Stage1Run.Instance?.hud?.SetPackingOverlayVisible(false);
            GrillInteractionInput.Unregister(this); ReleaseLoading(); IsOpen = false;
            if (prompt != null) prompt.enabled = false;
            if (openPrompt != null) openPrompt.enabled = false;
            if (view != null) view.SetHudVisible(false);
        }
    }
}
