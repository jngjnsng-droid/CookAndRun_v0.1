using System;

namespace CookAndRun.Cooking
{
    /// <summary>같은 버거의 완성 확정을 한 번만 받는다. 화면·씬·트레이 저장 방식에는 의존하지 않는다.</summary>
    public sealed class BurgerCompletionState
    {
        private bool completing;
        /// <summary>프론트 표시 담당이 읽는 완성 확정 여부. 성공 후 같은 버거에서는 초기화하지 않는다.</summary>
        public bool IsCompleted { get; private set; }
        /// <summary>입력 담당이 읽는 조립·재확정 차단 상태. 차감 알림 중 재호출도 차단한다.</summary>
        public bool IsLocked => completing || IsCompleted;
        /// <summary>표시 담당이 읽는 완성 조건. layerCount와 pattyCount는 개수이며 하나라도 0 이하면 false다.</summary>
        public bool CanComplete(int layerCount, int pattyCount) => !IsLocked && layerCount > 0 && pattyCount > 0;

        /// <summary>
        /// 조립 담당이 완성 클릭 시 호출. consumePatty는 기존 저장소에서 패티 1개만 차감하고 성공 여부를 반환하는 함수다.
        /// 이미 완성/처리 중 재호출/조립 없음/패티 없음은 false이며 차감 함수를 호출하지 않는다. 차감 실패 시 재시도할 수 있다.
        /// </summary>
        public bool TryComplete(int layerCount, int pattyCount, Func<bool> consumePatty)
        {
            if (!CanComplete(layerCount, pattyCount) || consumePatty == null) return false;
            completing = true;
            try
            {
                if (!consumePatty()) return false;
                IsCompleted = true;
                return true;
            }
            finally { completing = false; }
        }
    }
}
