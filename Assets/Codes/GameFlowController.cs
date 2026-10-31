
using UnityEngine;

namespace CookAndRun.Progression
{
    public class GameFlowController : MonoBehaviour
    {
        public static GameFlowController Instance { get; private set; }

        public bool HasRun { get; private set; } = false;
        public bool CanAcceptActions => HasRun && loadingCount == 0;

        // 조리/프론트 담당: 매 프레임 입력 허용 판단 시 읽는다. true면 페이드/로딩 중이다.
        // Kitchen 직접 Play에서는 HasRun이 false일 수 있으므로 로딩 여부를 별도로 확인한다.
        // 읽기 전용이며 로딩 수치는 BeginLoading/EndLoading으로만 변경한다.
        public bool IsLoading => loadingCount > 0 || GameplayLoadingBridge.IsLoading;

        private int loadingCount = 0;
        private int runId = 0;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public static GameFlowController EnsureExists()
        {
            if (Instance != null)
                return Instance;

            GameFlowController existing =
                FindFirstObjectByType<GameFlowController>();

            if (existing != null)
                return existing;

            GameObject obj = new GameObject("GameFlowController");
            return obj.AddComponent<GameFlowController>();
        }

        public void StartNewGame()
        {
            runId++;
            loadingCount = 0;
            HasRun = true;
        }

        public int BeginLoading()
        {
            loadingCount++;
            // A의 실제 타이머도 같은 페이드 동안 정지한다. 동명 관리자 사이에는 전용 연결 클래스를 사용한다.
            runId = GameplayLoadingBridge.Begin();
            return runId;
        }

        public void EndLoading(int id)
        {
            GameplayLoadingBridge.End(id);
            if (id != runId) return;

            loadingCount = Mathf.Max(0, loadingCount - 1);
        }

        public void ReturnToMenu()
        {
            HasRun = false;
            loadingCount = 0;
            runId++;
        }
    }
}
