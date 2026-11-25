using System;
using UnityEngine;

namespace CookAndRun.Cooking
{
    /// <summary>트레이 완성 패티의 저장 창구. 같은 실행의 씬 이동에는 보존하고 Play/앱을 새로 시작하면 초기화한다.</summary>
    public sealed class PattyTrayStock : MonoBehaviour
    {
        private static PattyTrayStock instance;
        private static PattyTrayState state = new PattyTrayState();
        /// <summary>조립 담당이 화면 진입 때 접근하는 공용 저장소. 없으면 생성하고 현재 실행의 수량을 연결한다.</summary>
        public static PattyTrayStock Instance
        {
            get
            {
                if (instance == null) instance = new GameObject("PattyTrayStock").AddComponent<PattyTrayStock>();
                return instance;
            }
        }
        /// <summary>조립/표시 담당이 읽는 저장된 완성 패티 수(개). 인벤토리 패티와 별도다.</summary>
        public int Count => State.Count;
        private PattyTrayState State => state;
        /// <summary>프론트 OnEnable에서 구독 후 Count를 즉시 읽고 OnDisable에서 해제. 상태 반영 후 현재 개수(개)를 전달하며 화면은 재차 차감하지 않는다.</summary>
        public event Action<int> Changed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            instance = null;
            state = new PattyTrayState();
            // 이전 버전의 영구 저장을 정리한다. Domain Reload가 꺼져 있어도 새 Play는 0개다.
            PlayerPrefs.DeleteKey("CookAndRun.PattyTray.Count.v1");
            PlayerPrefs.Save();
        }
        /// <summary>새 게임/본편 재도전 연결에서만 호출. 패티 트레이를 0개로 초기화하고 현재 화면에 알린다.</summary>
        public static void ResetForNewAttempt() { state=new PattyTrayState();if(instance!=null)instance.NotifyChanged(); }
        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
        }
        internal int Deposit(KitchenInventoryState inventory) => State.DepositAll(inventory);
        internal void NotifyChanged()
        {
            if (Changed == null) return;
            foreach (Action<int> listener in Changed.GetInvocationList())
                try { listener(Count); } catch (Exception error) { Debug.LogException(error, this); }
        }
        /// <summary>조립 담당이 재료 투입 확정 때 한 번 호출. amount는 개수, 기본 1개. 부족/0 이하는 false이며 수량 유지, 성공은 상태 반영 후 Changed 발생.</summary>
        public bool TryConsume(int amount = 1)
        {
            if (!State.TryConsume(amount)) return false;
            NotifyChanged();
            return true;
        }
        /// <summary>자동 기계가 기존 조리 판정에서 회수를 확정할 때만 호출. 1개 입고 후 Changed 한 번, 상한은 false다.
        /// 미구매/관리자 없음은 false로 입고하지 않는다. 수동 패티 이동은 MoveAllCookedPattiesTo를 사용한다.
        /// 화면이나 조리 호출자가 성공 후 개수를 다시 더하지 않는다.</summary>
        public bool TryAddCookedPatty()
        {
            if (!CookAndRun.Progression.GameplayLoadingBridge.HasAutomaticPattyMachine) return false;
            if (!State.TryAddCookedPatty()) return false;
            NotifyChanged(); return true;
        }
        /// <summary>Stage 4 방해 담당이 엎기 순간 한 번 호출. 현재 트레이 패티만 모두 제거하고 제거 수(개)를 반환한다.
        /// 빈 트레이는 0으로 무변경. 인벤토리·조립 예약·이후 새로 입고될 패티는 변경하지 않는다.</summary>
        public int SpillAll()
        {
            int removed = Count;
            if (removed > 0) TryConsume(removed);
            return removed;
        }
        private void OnDestroy() { if (instance == this) instance = null; }
    }
}
