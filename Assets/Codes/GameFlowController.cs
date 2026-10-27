
using UnityEngine;

namespace CookAndRun.Progression
{
    public class GameFlowController : MonoBehaviour
    {
        public static GameFlowController Instance { get; private set; }

        public bool HasRun { get; private set; } = false;
        public bool CanAcceptActions => HasRun && loadingCount == 0;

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
            return runId;
        }

        public void EndLoading(int id)
        {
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
