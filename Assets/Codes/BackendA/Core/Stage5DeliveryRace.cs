using System;

namespace CookAndRun.Progression
{
    /// <summary>B 표시 담당: 현재 방의 조우 전, 방해 중, 회복 중, 전달 가능 상태와 결승의 최종 결과.</summary>
    public enum Stage5RacePhase
    {
        AwaitingEncounter, Encounter, Recovering, AwaitingDelivery, Won, BagLost, RivalFinished, WrongDelivery
    }

    /// <summary>백엔드 A가 회차마다 소유하는 결승 판정. 화면은 상태만 읽고 입력은 GameFlowController로 요청한다.</summary>
    public sealed class Stage5DeliveryRace
    {
        /// <summary>B 맵 담당: 방문 순서대로 대기실 번호는 1~3이다.</summary>
        public const int RoomCount = 3;

        /// <summary>B 연출 담당: 넘어지고 가방을 회수하는 데 걸리는 영업 시간(초). UI에서 시계를 멈추거나 3초를 별도로 더하지 않는다.</summary>
        public const double RecoverySeconds = 3;

        private readonly double rivalFinishSeconds;
        private double elapsedSeconds;
        private double rivalElapsedSeconds;
        private double recoveryEndsAt;

        /// <summary>B 표시 담당: 초기 상태는 첫 방 조우 전. 회차가 끝나면 확정한 단계가 유지된다.</summary>
        public Stage5RacePhase Phase { get; private set; } = Stage5RacePhase.AwaitingEncounter;

        /// <summary>B HUD 담당: 필요한 음식·요청을 정확히 맞춰 인정된 서로 다른 방의 수(0~3).</summary>
        public int CompletedRooms { get; private set; }

        /// <summary>B 지도 담당: 현재 대기실 번호(1~3). 세 방을 모두 마치면 마지막 방 번호 3을 유지한다.</summary>
        public int RoomNumber => Math.Min(RoomCount, CompletedRooms + 1);

        /// <summary>B 결과 담당: 세 방 배달 성공, 가방 탈취, 오배달, 사장 선착 중 한 결과가 확정되면 true.</summary>
        public bool IsFinished => Phase == Stage5RacePhase.Won || Phase == Stage5RacePhase.BagLost ||
                                  Phase == Stage5RacePhase.RivalFinished || Phase == Stage5RacePhase.WrongDelivery;

        /// <summary>B 연출 담당: 현재 회복 연출의 남은 영업 초. 다른 단계에서는 0이다.</summary>
        public double RecoverySecondsRemaining => Phase == Stage5RacePhase.Recovering ? recoveryEndsAt - elapsedSeconds : 0;

        /// <summary>A가 새 회차 시작에 생성한다. rivalFinishSeconds는 사장 게이지 100%의 진행 목표 초(기본 조리+배달 합계)이며 유한한 양수여야 한다.</summary>
        public Stage5DeliveryRace(double rivalFinishSeconds)
        {
            if (!(rivalFinishSeconds > 0) || double.IsInfinity(rivalFinishSeconds))
                throw new ArgumentOutOfRangeException(nameof(rivalFinishSeconds));
            this.rivalFinishSeconds = rivalFinishSeconds;
        }

        /// <summary>A 시계 담당: 매 영업 시계 갱신 및 입력 직전에 세션의 절대 경과 초로 동기화한다.
        /// 같은 시각을 여러 번 전달해도 회복 시간은 한 번만 흐른다. 완료·잘못된 시간·과거 시간은 false이며 무변경이다.</summary>
        public bool AdvanceTo(double elapsedBusinessSeconds)
            // 같은 프레임의 두 번째 판정에서는 정확히 0초를 더해 사장 시계가 반올림으로 역행하지 않게 한다.
            => AdvanceTo(elapsedBusinessSeconds, rivalElapsedSeconds + (elapsedBusinessSeconds - elapsedSeconds));

        internal bool AdvanceTo(double elapsedBusinessSeconds, double rivalWorkSeconds)
        {
            if (IsFinished || double.IsNaN(elapsedBusinessSeconds) || double.IsInfinity(elapsedBusinessSeconds) ||
                elapsedBusinessSeconds < elapsedSeconds || double.IsNaN(rivalWorkSeconds) ||
                double.IsInfinity(rivalWorkSeconds) || rivalWorkSeconds < rivalElapsedSeconds)
                return false;

            elapsedSeconds = elapsedBusinessSeconds;
            rivalElapsedSeconds = rivalWorkSeconds;
            if (rivalElapsedSeconds >= rivalFinishSeconds)
                Phase = Stage5RacePhase.RivalFinished;
            else if (Phase == Stage5RacePhase.Recovering && elapsedSeconds >= recoveryEndsAt)
                Phase = Stage5RacePhase.AwaitingDelivery;
            return true;
        }

        /// <summary>A가 문 앞 지정 구역에 진입할 때 호출한다. roomNumber는 1부터, 시간은 절대 영업 초다.
        /// 현재 순서의 최초 진입만 true이며 중복 트리거나 앞선 방에서 온 요청은 false다.</summary>
        public bool TryBeginEncounter(int roomNumber, double elapsedBusinessSeconds)
        {
            if (!CanAct(roomNumber, Stage5RacePhase.AwaitingEncounter, elapsedBusinessSeconds)) return false;
            Phase = Stage5RacePhase.Encounter;
            return true;
        }

        /// <summary>A가 방해 판정 직후 호출한다. roomNumber는 1 다리 걸기·2 가방 쟁탈·3 뒤차기, succeeded는 회피/방어 성공, 시간은 절대 영업 초다.
        /// 현재 방해의 첫 결과만 true다. 가방을 잃으면 즉시 패배, 다른 실패는 3초 회복 뒤 전달 가능하다.</summary>
        public bool TryResolveEncounter(int roomNumber, bool succeeded, double elapsedBusinessSeconds)
        {
            if (!CanAct(roomNumber, Stage5RacePhase.Encounter, elapsedBusinessSeconds)) return false;
            if (succeeded) Phase = Stage5RacePhase.AwaitingDelivery;
            else if (roomNumber == 2) Phase = Stage5RacePhase.BagLost;
            else
            {
                Phase = Stage5RacePhase.Recovering;
                recoveryEndsAt = elapsedSeconds + RecoverySeconds;
            }
            return true;
        }

        /// <summary>A가 실제 주문 판정 시 호출한다. roomNumber는 현재 방(1~3), accurate는 주문 전체의 정확 여부, 시간은 절대 영업 초다.
        /// 전달을 수락하면 true다. 오배달 즉시 패배, 세 번째 정답 즉시 승리하며 사장 100% 시각에는 전달을 받지 않는다.</summary>
        public bool TryDeliver(int roomNumber, bool accurate, double elapsedBusinessSeconds)
        {
            if (!CanAct(roomNumber, Stage5RacePhase.AwaitingDelivery, elapsedBusinessSeconds)) return false;
            if (!accurate)
            {
                Phase = Stage5RacePhase.WrongDelivery;
                return true;
            }
            CompletedRooms++;
            Phase = CompletedRooms == RoomCount ? Stage5RacePhase.Won : Stage5RacePhase.AwaitingEncounter;
            return true;
        }

        private bool CanAct(int roomNumber, Stage5RacePhase required, double elapsedBusinessSeconds) =>
            AdvanceTo(elapsedBusinessSeconds) && RoomNumber == roomNumber && Phase == required;
    }
}
