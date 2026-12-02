using System;

namespace CookAndRun.Cooking
{
    /// <summary>튀김 한 칸. 검증된 그릴 조리 판정을 공유하며 패티 조리 시간의 1.5배를 사용한다.</summary>
    public sealed class FryerSlotState
    {
        private readonly GrillSlotState cooking = new GrillSlotState();
        /// <summary>조리/표시 담당이 읽는 상태와 누적 게임 시간(초). 직접 수정하지 않는다.</summary>
        public PattyState State => cooking.State;
        public double ElapsedSeconds => cooking.ElapsedSeconds;
        public double CookSeconds { get; private set; }
        public double BurnAfterSeconds { get; private set; }
        /// <summary>설치 담당이 패티 기준 조리 시간과 완성 후 타기까지의 시간(초)을 전달한다.</summary>
        public FryerSlotState(double pattyCookSeconds, double burnAfterSeconds)
        {
            ConfigureTimes(pattyCookSeconds, burnAfterSeconds);
        }
        /// <summary>재설치 담당이 빈 바구니의 기준 시간(초)을 갱신한다. 진행 중인 음식은 시간/상태를 유지한다.</summary>
        public void ConfigureTimes(double pattyCookSeconds, double burnAfterSeconds)
        {
            if (State != PattyState.Empty) return;
            CookSeconds = Math.Max(0.01, pattyCookSeconds) * 1.5;
            BurnAfterSeconds = Math.Max(0, burnAfterSeconds);
        }
        /// <summary>표시 담당이 읽는 9장 시트 인덱스. 빈 바구니 0, 조리 1~6, 완성 7, 탄 상태 8.</summary>
        public int FrameIndex => State == PattyState.Empty ? 0 : State == PattyState.Burnt ? 8
            : State == PattyState.Cooked ? 7 : 1 + Math.Min(5, (int)(ElapsedSeconds / CookSeconds * 6));
        /// <summary>조리 담당이 프레임마다 게임 시간 delta(초)를 전달한다. 일시정지 0에서는 진행하지 않는다.</summary>
        public void Tick(double delta) => cooking.Tick(delta, CookSeconds, BurnAfterSeconds);
        /// <summary>조리 담당이 초 단위 delta를 전달한다. 첫 튜토리얼 바구니는 음료 회수 전까지, 재시도 스킵은 완성 시점까지만 진행한다.</summary>
        public void TickUntilCooked(double delta)
        {
            if (State == PattyState.Cooking)
                cooking.Tick(Math.Min(delta, Math.Max(0, CookSeconds - ElapsedSeconds)), CookSeconds, double.PositiveInfinity);
        }
        /// <summary>조리 담당이 튜토리얼에서 주문한 음료를 챙긴 직후 호출한다. 조리 중이거나 완성된 바구니를 태우며 음식은 지급하지 않는다.</summary>
        public void Overcook()
        {
            if (State == PattyState.Cooking || State == PattyState.Cooked)
                Tick(Math.Max(0, CookSeconds + BurnAfterSeconds - ElapsedSeconds) + .001);
        }
        /// <summary>자동 기계 전용 칸의 시간 담당이 게임 시간 delta(초)와 한 개 입고 콜백을 전달한다.
        /// 일시정지/잘못된 delta는 무시하고, 회수 실패는 완성 상태를 보존한다. 한 호출에서 최대 한 개만 이송한다.</summary>
        public void TickAutomatic(double delta, Func<bool> tryStore)
        {
            if (delta <= 0 || double.IsNaN(delta) || double.IsInfinity(delta)) return;
            if (State == PattyState.Empty) cooking.TryInteract(null);
            if (State == PattyState.Cooking)
                cooking.Tick(Math.Min(delta, Math.Max(0, CookSeconds - ElapsedSeconds)), CookSeconds, Math.Max(.001, BurnAfterSeconds));
            if (State == PattyState.Cooked) cooking.TryInteract(tryStore);
        }
        /// <summary>새 회차 시작 담당이 호출. 음식 지급 없이 상태와 경과 시간을 비운다.</summary>
        public void Reset() => cooking.Reset();
        /// <summary>선택한 칸 F 요청. 시작/완성 회수/탄 음식 폐기. 회수 콜백이 false면 음식과 상태를 유지한다.</summary>
        public bool TryInteract(Func<bool> tryStore) => cooking.TryInteract(tryStore);
    }
}
