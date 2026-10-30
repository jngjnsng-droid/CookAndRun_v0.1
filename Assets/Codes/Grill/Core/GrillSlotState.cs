using System;

namespace CookAndRun.Cooking
{
    /// <summary>프론트 표시용 상태. 상태 변경은 GrillSystem의 상호작용으로만 요청한다.</summary>
    public enum PattyState { Empty, Cooking, Cooked, Burnt }

    /// <summary>Unity 화면과 독립적인 한 칸의 조리 판정. 초 단위 누적 시간으로 큰 프레임도 처리한다.</summary>
    public sealed class GrillSlotState
    {
        /// <summary>프론트가 현재 패티 표시를 읽을 때 사용한다. 직접 변경할 수 없다.</summary>
        public PattyState State { get; private set; }
        /// <summary>조리 시작 이후 누적 게임 시간(초). 빈 슬롯은 0이다.</summary>
        public double ElapsedSeconds { get; private set; }

        /// <summary>조리 담당이 매 프레임 호출. delta/cook/burn은 초, 0 이하 delta는 무시한다.</summary>
        public void Tick(double delta, double cookSeconds, double burnAfterSeconds)
        {
            if (State == PattyState.Empty || State == PattyState.Burnt || delta <= 0) return;
            ElapsedSeconds += delta;
            double readyAt = Math.Max(0.01, cookSeconds);
            State = ElapsedSeconds >= readyAt + Math.Max(0, burnAfterSeconds) ? PattyState.Burnt
                : ElapsedSeconds >= readyAt ? PattyState.Cooked : PattyState.Cooking;
        }

        /// <summary>
        /// 조리 담당의 선택된 슬롯 F 요청. 빈 칸은 조리 시작, 완성은 tryStore 성공 시만 비움,
        /// 탄 패티는 지급 없이 폐기한다. 굽는 중/보관 실패는 false이며 상태를 유지한다.
        /// tryStore는 완성 패티 한 개를 중복 없이 보관하고 성공 여부를 반환해야 한다.
        /// </summary>
        public bool TryInteract(Func<bool> tryStore)
        {
            switch (State)
            {
                case PattyState.Empty:
                    State = PattyState.Cooking;
                    ElapsedSeconds = 0;
                    return true;
                case PattyState.Cooked:
                    if (tryStore == null || !tryStore()) return false;
                    break;
                case PattyState.Burnt:
                    break;
                default:
                    return false;
            }
            Reset();
            return true;
        }

        /// <summary>조리 담당이 회차 초기화 시 호출. 보관/지급 없이 비운다.</summary>
        public void Reset() { State = PattyState.Empty; ElapsedSeconds = 0; }
    }
}
