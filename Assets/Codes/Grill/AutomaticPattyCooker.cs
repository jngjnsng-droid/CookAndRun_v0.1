using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace CookAndRun.Cooking
{
    /// <summary>구매한 자동 패티 기계의 단일 시간 소유자. 조립 왕복에는 유지하고 선택 화면/새 회차에서만 작업을 비운다.</summary>
    public sealed class AutomaticPattyCooker : MonoBehaviour
    {
        static AutomaticPattyCooker instance;
        readonly AutomaticPattyState slot = new AutomaticPattyState();
        KitchenCookingConfig config;
        public PattyState State => slot.State;
        public double ElapsedSeconds => slot.ElapsedSeconds;
        /// <summary>조리 표시/검증 담당이 현재 자동 패티의 확정 완성 시간(초)을 읽는다. 상태를 변경하지 않는다.</summary>
        public double CookSeconds => slot.CookSeconds;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { instance = null; }
        /// <summary>Kitchen 설치 담당이 설정을 연결한다. 미구매는 생성하지 않고, 재진입 시 기존 작업을 유지한다.</summary>
        public static void Connect(KitchenCookingConfig settings)
        {
            if (!GameplayLoadingBridge.HasAutomaticPattyMachine)
            {
                if (instance != null) { instance.ResetWork(); instance.config = null; }
                return;
            }
            if (instance == null) instance = new GameObject("AutomaticPattyCooker").AddComponent<AutomaticPattyCooker>();
            // 5번의 표시용 복제 설정은 씬 종료 때 해제되므로 영속 장비는 공통 조리 원본을 사용한다.
            instance.config = GameplayLoadingBridge.IsStage5KitchenScene(SceneManager.GetActiveScene().name)
                ? Resources.Load<KitchenCookingConfig>("KitchenCookingConfig") ?? settings : settings;
        }
        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this; DontDestroyOnLoad(gameObject);
            GameplayLoadingBridge.RunReset += ResetWork;
            SceneManager.sceneLoaded += Loaded;
        }
        void Loaded(Scene scene, LoadSceneMode mode) { if (scene.name == "Stage_Select") ResetWork(); }
        void ResetWork() => slot.Reset();
        void Update()
        {
            // 이전 회차의 기계가 남아 있어도 미구매 세션에는 작업을 넘기지 않는다.
            if (!GameplayLoadingBridge.HasAutomaticPattyMachine)
            {
                ResetWork();
                return;
            }
            string scene = SceneManager.GetActiveScene().name;
            if (config == null || GameplayLoadingBridge.IsSystemMenuOpen || (!GameplayLoadingBridge.IsKitchenScene(scene) && scene != "Making_Burger")) return;
            bool packing = PackingController.AllowsBackgroundCooking;
            if (!GameplayLoadingBridge.CanAdvanceBackgroundCooking(packing)) return;
            slot.Tick(packing ? Time.unscaledDeltaTime : Time.deltaTime,
                config.PattyCookSeconds(GameplayLoadingBridge.ShopSession.GetAppliedLevel(ProgressionSettings.SpatulaId)), config.PattyBurnAfterSeconds(GameplayLoadingBridge.ShopSession.GetAppliedLevel(ProgressionSettings.PattyBurnGuardId)),
                PattyTrayStock.Instance.TryAddCookedPatty);
        }
        void OnDestroy()
        {
            GameplayLoadingBridge.RunReset -= ResetWork;
            SceneManager.sceneLoaded -= Loaded;
            if (instance == this) instance = null;
        }
    }
}
