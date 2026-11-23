using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookAndRun.Cooking
{
    /// <summary>버거 조립에서 주방으로 돌아가는 단일 로드에만 진입 연출 생략을 적용한다.</summary>
    internal static class BurgerKitchenReturn
    {
        private static bool pending;
        private static int kitchenHandle = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { pending = false; kitchenHandle = -1; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        // 완료/취소 확정 뒤에만 호출한다. 새 로딩·일시정지 토큰이나 연출 대기는 만들지 않는다.
        internal static void LoadKitchen()
        {
            if (pending) return;
            pending = SceneManager.GetActiveScene().name == "Making_Burger";
            try
            {
                var flow = CookAndRun.Progression.GameplayLoadingBridge.ExistingBusinessFlow;
                string kitchen = flow != null ? flow.KitchenSceneName : "Kitchen";
                if (SceneManager.LoadSceneAsync(kitchen, LoadSceneMode.Single) == null) pending = false;
            }
            catch { pending = false; throw; }
        }

        // Awake와 sceneLoaded의 구독 순서에 관계없이 해당 주방 인스턴스만 식별한다.
        internal static bool IsFastReturn(Scene scene) => CookAndRun.Progression.GameplayLoadingBridge.IsKitchenScene(scene.name) && (pending || kitchenHandle == scene.handle);

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            kitchenHandle = pending && CookAndRun.Progression.GameplayLoadingBridge.IsKitchenScene(scene.name) ? scene.handle : -1;
            pending = false;
        }

        private static void OnSceneUnloaded(Scene scene)
        {
            if (scene.handle == kitchenHandle) kitchenHandle = -1;
        }
    }
}
