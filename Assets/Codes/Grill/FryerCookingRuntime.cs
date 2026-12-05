using UnityEngine;
using UnityEngine.SceneManagement;
using CookAndRun.Progression;

namespace CookAndRun.Cooking
{
    /// <summary>튀김 상태와 시간의 단일 소유자. 주방 표시물이 삭제되어도 조립/배달 왕복 동안 보존한다.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class FryerCookingRuntime : MonoBehaviour
    {
        private static FryerCookingRuntime instance;
        private FryerSlotState[] slots;
        private FryerSlotState automaticSlot;
        private KitchenCookingConfig config;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() { instance = null; }
        /// <summary>튀김기 설치 담당이 두 칸을 연결할 때 호출. 기존 조리 중 상태는 재생성하지 않는다.</summary>
        public static FryerSlotState ConnectSlot(int index, KitchenCookingConfig config)
        {
            if (instance == null) instance = new GameObject("FryerCookingRuntime").AddComponent<FryerCookingRuntime>();
            // 5번의 배치 에셋 파괴 후에도 조립/배달의 조리 설정은 유지한다.
            instance.config = GameplayLoadingBridge.IsStage5KitchenScene(SceneManager.GetActiveScene().name)
                ? Resources.Load<KitchenCookingConfig>("KitchenCookingConfig") ?? config : config;
            float seconds = config.FryerCookSeconds(GameplayLoadingBridge.ShopSession.GetAppliedLevel(ProgressionSettings.FryerSpeedMachineId));
            if (instance.slots == null) instance.slots = new[] {
                new FryerSlotState(seconds / 1.5f, config.FryerBurnAfterSeconds(GameplayLoadingBridge.ShopSession.GetAppliedLevel(ProgressionSettings.FryBurnGuardId))),
                new FryerSlotState(seconds / 1.5f, config.FryerBurnAfterSeconds(GameplayLoadingBridge.ShopSession.GetAppliedLevel(ProgressionSettings.FryBurnGuardId))) };
            instance.ConfigureEmptySlots();
            return instance.slots[index];
        }
        /// <summary>새 게임/스테이지 재도전에서만 호출. 연결된 화면의 참조를 유지하며 두 칸을 비운다.</summary>
        public static void ResetForNewAttempt()
        {
            if (instance == null) return;
            if (instance.slots != null) foreach (var slot in instance.slots) slot.Reset();
            instance.automaticSlot?.Reset();
        }
        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
                GameplayLoadingBridge.RunReset += ResetAutomaticWork;
            }
        }
        private void ResetAutomaticWork() => automaticSlot?.Reset();
        private void OnDestroy()
        {
            GameplayLoadingBridge.RunReset -= ResetAutomaticWork;
            if (instance == this) instance = null;
        }
        private void ConfigureEmptySlots()
        {
            if (slots == null || config == null) return;
            float seconds = config.FryerCookSeconds(GameplayLoadingBridge.ShopSession.GetAppliedLevel(ProgressionSettings.FryerSpeedMachineId));
            float grace = config.FryerBurnAfterSeconds(GameplayLoadingBridge.ShopSession.GetAppliedLevel(ProgressionSettings.FryBurnGuardId));
            foreach (var slot in slots) slot.ConfigureTimes(seconds / 1.5f, grace);
            if (GameplayLoadingBridge.ShopSession.GetPurchaseLevel(ProgressionSettings.AutoFryMachineId) > 0)
            {
                if (automaticSlot == null) automaticSlot = new FryerSlotState(seconds / 1.5f, grace);
                automaticSlot.ConfigureTimes(seconds / 1.5f, grace);
            }
        }
        private void Update()
        {
            if (slots == null) return;
            ConfigureEmptySlots();
            // 포장 UI만 가진 잠금은 조리 정지가 아니다. 중첩 로딩/일시정지/정산은 반드시 정지한다.
            bool packing = PackingController.AllowsBackgroundCooking;
            if (!GameplayLoadingBridge.CanAdvanceBackgroundCooking(packing)) return;
            if (!GameplayLoadingBridge.HasBusinessRun)
            {
                string scene = SceneManager.GetActiveScene().name;
                if (!GameplayLoadingBridge.IsKitchenScene(scene) && scene != "Making_Burger") return;
            }
            float delta = packing ? Time.unscaledDeltaTime : Time.deltaTime;
            TutorialGuideStep? step = GameplayLoadingBridge.IsTutorialMode ? GameplayLoadingBridge.GuideStep : null;
            foreach (var slot in slots) {
                var before = slot.State;
                if (step == TutorialGuideStep.ReturnToFryer) slot.Overcook();
                else if (step == TutorialGuideStep.FryFries || step == TutorialGuideStep.TakeDrink) slot.TickUntilCooked(delta);
                else if (before == PattyState.Cooking && GameplayLoadingBridge.ConsumeTutorialCookingSkip(true))
                    slot.TickUntilCooked(slot.CookSeconds - slot.ElapsedSeconds);
                else slot.Tick(delta);
                string scene = SceneManager.GetActiveScene().name;
                if (before == PattyState.Cooking && slot.State == PattyState.Cooked && (GameplayLoadingBridge.IsKitchenScene(scene) || scene == "Making_Burger"))
                    CookAndRun.Audio.GameAudio.PlayThrottled(CookAndRun.Audio.SoundCue.CookingReady, .2f);
            }
            if (automaticSlot != null && !GameplayLoadingBridge.IsSystemMenuOpen && GameplayLoadingBridge.ShopSession.GetPurchaseLevel(ProgressionSettings.AutoFryMachineId) > 0)
                automaticSlot.TickAutomatic(delta, PackingController.TryReceiveAutomaticFries);
        }
    }
}
