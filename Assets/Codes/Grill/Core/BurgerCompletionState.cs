using System;

namespace CookAndRun.Cooking
{
    /// <summary>같은 버거의 사용 예정 패티 수를 세고 완성 확정을 한 번만 받는다. 실제 재고는 기존 저장소가 관리한다.</summary>
    public sealed class BurgerCompletionState
    {
        private bool completing;
        /// <summary>조립/표시 담당이 읽는 도마 위 패티 수(개). 완성 전에는 사용 예정 수량이며 실제 재고를 변경하지 않는다.</summary>
        public int PattyCount { get; private set; }
        /// <summary>프론트 표시 담당이 읽는 완성 확정 여부. 성공 후 같은 버거에서는 초기화하지 않는다.</summary>
        public bool IsCompleted { get; private set; }
        /// <summary>뒤로가기 담당이 읽는 취소 확정 여부. 취소한 조립은 다시 추가하거나 완성할 수 없다.</summary>
        public bool IsCancelled { get; private set; }
        /// <summary>입력 담당이 읽는 조립·재확정 차단 상태. 취소 후와 차감 알림 중 재호출도 차단한다.</summary>
        public bool IsLocked => completing || IsCompleted || IsCancelled;

        /// <summary>뒤로가기 담당이 씬 이동 전 한 번 호출. 미완성 조립의 패티 예약만 비우고 true를 반환한다.
        /// 실제 재고·인벤토리는 변경하지 않는다. 이미 취소/완성/확정 처리 중이면 false다.</summary>
        public bool TryCancel()
        {
            if (IsLocked) return false;
            IsCancelled = true;
            PattyCount = 0;
            return true;
        }
        /// <summary>조립 담당이 읽는 패티 추가 가능 여부. pattyCount는 현재 트레이 재고(개)이며 사용 예정 수량이 재고에 도달하면 false다.</summary>
        public bool CanAddPatty(int pattyCount) => !IsLocked && PattyCount < pattyCount;
        /// <summary>마지막 패티 레이어 취소 시 예약 수만 되돌린다. 실제 재고는 완성 전 미차감이므로 증가시키지 않는다.</summary>
        public bool TryRemovePatty() { if(IsLocked || PattyCount==0)return false;PattyCount--;return true; }
        /// <summary>조립 담당이 유효한 패티를 도마에 추가할 때 한 번 호출. 현재 재고(개)를 넘지 않을 때 사용 예정 수량만 1개 증가하고 true, 불가는 false다. 트레이에서 차감하지 않는다.</summary>
        public bool TryAddPatty(int pattyCount)
        {
            if (!CanAddPatty(pattyCount)) return false;
            PattyCount++;
            return true;
        }
        /// <summary>표시 담당이 읽는 완성 조건. layerCount는 전체 조립 레이어 수, pattyCount는 현재 트레이 재고(개)다. 빈 조립과 사용 예정 패티의 재고 부족을 검사하며, 패티를 사용하지 않았으면 재고 0개도 허용한다.</summary>
        public bool CanComplete(int layerCount, int pattyCount) => !IsLocked && layerCount > 0 && PattyCount <= pattyCount;

        /// <summary>
        /// 조립 담당이 완성 클릭 시 호출. consumePatties는 전달받은 사용 예정 수량(개)을 기존 저장소에서 한 번에 차감하고 성공 여부를 반환한다.
        /// 이미 완성/처리 중 재호출/조립 없음/패티 부족은 false이며 차감 함수를 호출하지 않는다. 패티를 올리지 않았으면 차감 없이 확정하고, 차감 실패 시 사용 예정 수량을 보존해 재시도할 수 있다.
        /// </summary>
        public bool TryComplete(int layerCount, int pattyCount, Func<int, bool> consumePatties)
        {
            if (consumePatties == null) return false;
            return TryCompleteWithCommit(layerCount, pattyCount, amount => amount == 0 || consumePatties(amount));
        }

        /// <summary>
        /// 완성 담당이 저장·차감을 함께 확정하는 함수로 호출한다. commitBurger에는 실제 패티 수(개)를 전달하며 0개여도 한 번 호출한다.
        /// 함수가 false면 미확정 상태를 유지하고, 성공 후 또는 처리 중 재호출이면 추가 저장/차감 없이 false다.
        /// </summary>
        public bool TryCompleteWithCommit(int layerCount, int pattyCount, Func<int, bool> commitBurger)
        {
            if (!CanComplete(layerCount, pattyCount) || commitBurger == null) return false;
            completing = true;
            try
            {
                if (!commitBurger(PattyCount)) return false;
                IsCompleted = true;
                return true;
            }
            finally { completing = false; }
        }
    }
}
