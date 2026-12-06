using System;
namespace CookAndRun.Cooking
{
    /// <summary>자동 기계의 전용 한 칸. 수동 철판을 점유하지 않고 같은 시작/완성/회수 판정을 사용한다.</summary>
    public sealed class AutomaticPattyState
    {
        readonly GrillSlotState slot = new GrillSlotState();
        public PattyState State => slot.State;
        public double ElapsedSeconds => slot.ElapsedSeconds;
        double activeCookSeconds, activeBurnAfterSeconds;
        /// <summary>조리 표시/검증 담당이 현재 패티의 확정 완성 시간(초)을 읽는다. 시작 전과 회차 초기화 후에는 0이다.</summary>
        public double CookSeconds => activeCookSeconds;
        /// <summary>조리 런타임이 허용된 게임 시간 delta(초)를 한 번 전달한다. 완성 시 tryStore가 한 개만 입고해야 한다.
        /// 회수 실패는 완성 상태를 보존하며 성공 때만 비운다. 큰 delta도 한 번에 패티 한 개만 완성한다.</summary>
        public void Tick(double delta, double cookSeconds, double burnAfterSeconds, Func<bool> tryStore)
        {
            if (delta <= 0 || double.IsNaN(delta) || double.IsInfinity(delta)) return;
            if (slot.State == PattyState.Empty)
            {
                // 시작할 때 확정하여 진행 중인 패티의 완료·탐 판정을 바꾸지 않는다.
                activeCookSeconds = Math.Max(.01, cookSeconds);
                activeBurnAfterSeconds = Math.Max(.001, burnAfterSeconds);
                slot.TryInteract(null);
            }
            if (slot.State == PattyState.Cooking)
            {
                // 기계는 완성 순간에 회수하므로 긴 프레임이 완성→탐 구간을 건너뛰지 않는다.
                double remaining = activeCookSeconds - slot.ElapsedSeconds;
                slot.Tick(Math.Min(delta, Math.Max(0, remaining)), activeCookSeconds, activeBurnAfterSeconds);
            }
            if (slot.State == PattyState.Cooked) slot.TryInteract(tryStore);
        }
        /// <summary>새 회차/스테이지 선택 담당 호출. 지급 없이 진행 중인 패티와 시간을 폐기한다.</summary>
        public void Reset() { slot.Reset(); activeCookSeconds = activeBurnAfterSeconds = 0; }
    }
}
