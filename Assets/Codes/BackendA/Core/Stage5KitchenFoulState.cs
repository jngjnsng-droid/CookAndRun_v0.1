using System;

namespace CookAndRun.Progression
{
    /// <summary>5번 표시 담당 읽기: 대기, 직원 입장, 조리 도움, 심판 접근, 5초 제재, 퇴장, 조리 종료 단계다.</summary>
    public enum Stage5KitchenFoulPhase { Waiting, Entering, Helping, RefereeApproaching, Penalized, Leaving, CookingFinished }

    /// <summary>A 소유의 부정행위 상태. 프론트는 읽기만 하고 신고는 GameFlowController로 요청한다.</summary>
    public sealed class Stage5KitchenFoulState
    {
        /// <summary>심판 카드가 표시된 뒤 적용하는 사장 정지 시간(영업 초). 플레이어의 시계는 멈추지 않는다.</summary>
        public const double PenaltySeconds = 5;
        /// <summary>프론트 읽기: 직원 입장·퇴장과 심판의 호환용 기본 접근 시간(영업 초).
        /// 실제 신고의 심판 접근 시간은 RefereeApproachSeconds를 읽으며 타이머를 화면에서 따로 진행하지 않는다.</summary>
        public const double EntranceSeconds = 1.2, RefereeSeconds = 2.0, ExitSeconds = .8;
        /// <summary>표시 담당 읽기: 수락된 신고의 심판 접근 시간(영업 초). 새 화면은 PhaseElapsed와 함께 읽어 위치를 복원한다.</summary>
        public double RefereeApproachSeconds { get; private set; } = RefereeSeconds;
        readonly double interval, multiplier;
        /// <summary>화면 활성화 직후 현재 단계를 읽는다. Changed는 Flow에서 OnEnable 구독/OnDisable 해제한다.</summary>
        public Stage5KitchenFoulPhase Phase { get; private set; }
        /// <summary>신고 담당이 입력 때 전달하는 출현 번호. 새 출현/새 회차의 오래된 신고는 수락하지 않는다.</summary>
        public int IncidentId { get; private set; }
        /// <summary>현재 단계의 남은 영업 초. 도움 중에는 시간 제한이 없어 PositiveInfinity다.
        /// 숫자 타이머는 제재 단계에서만 표시한다. 일시정지/로딩에서는 변하지 않는다.</summary>
        public double SecondsRemaining { get; private set; }
        /// <summary>NPC 표시 담당 읽기: 현재 단계에서 지난 영업 초. 애니메이션 복원에만 사용한다.</summary>
        public double PhaseElapsed { get; private set; }
        /// <summary>사장 표시 담당 읽기: 도움/제재를 반영한 실제 조리·배달 진행 초. 실제 경기 경과 시간과 별개다.</summary>
        public double RivalWorkSeconds { get; private set; }
        /// <summary>F 안내 담당 읽기: 실제 조리 도움 중에만 true. 모니터 관찰만으로 신고하면 안 된다.</summary>
        public bool IsHelping => Phase == Stage5KitchenFoulPhase.Helping;
        /// <summary>사장 연출 담당 읽기: 카드 제재 동안만 true. 이때 사장 동작·게이지를 같이 멈춘다.</summary>
        public bool IsPenalized => Phase == Stage5KitchenFoulPhase.Penalized;
        /// <summary>직원 표시 담당 읽기: 도움 중에는 현재 작업 초, 신고/퇴장에는 마지막 작업 초를 반환해 위치를 복원한다.</summary>
        public double HelperPoseSeconds => IsHelping ? PhaseElapsed : lastHelpSeconds;
        /// <summary>심판 표시 담당 읽기: 이번 출현이 신고된 경우만 true다. 자연 퇴장에는 심판을 표시하지 않는다.</summary>
        public bool ReportAccepted { get; private set; }
        /// <summary>직원 도주 표시 담당 읽기: 신고 수락 뒤 지난 실제 영업 초. 심판 접근/제재 사이에도 이어지며 정지·로딩에는 멈춘다.
        /// 새 직원 출현 때 0으로 초기화한다. 표시부는 이 값으로 오른쪽 도주 위치만 복원하고 진행률은 변경하지 않는다.</summary>
        public double ReportElapsedSeconds { get; private set; }
        double lastHelpSeconds;
        /// <summary>A가 회차 시작 시 생성. 첫 출현/재출현 대기는 영업 초, 도움 배율은 1 초과다.
        /// helpDuration은 기존 연결 호환용이며 사용하지 않는다. 도움은 신고 수락 또는 사장 조리 종료까지 지속한다.
        /// 미확정 밸런스 설정이며 잘못된 값이면 예외로 구성을 중단한다.</summary>
        public Stage5KitchenFoulState(double firstDelay, double helpDuration, double interval, double multiplier)
        {
            if (!Valid(firstDelay) || !Valid(interval) || !Valid(multiplier) || multiplier <= 1)
                throw new ArgumentOutOfRangeException(nameof(firstDelay));
            this.interval = interval; this.multiplier = multiplier;
            SecondsRemaining = firstDelay;
        }
        static bool Valid(double value) => value > 0 && !double.IsInfinity(value) && !double.IsNaN(value);
        void Enter(Stage5KitchenFoulPhase phase, double seconds)
        { Phase = phase; SecondsRemaining = seconds; PhaseElapsed = 0; }
        void Next()
        {
            if (IsHelping) lastHelpSeconds = PhaseElapsed;
            switch (Phase)
            {
                case Stage5KitchenFoulPhase.Waiting:
                    IncidentId++; lastHelpSeconds = 0; ReportAccepted = false; ReportElapsedSeconds = 0;
                    Enter(Stage5KitchenFoulPhase.Entering, EntranceSeconds); break;
                case Stage5KitchenFoulPhase.Entering: Enter(Stage5KitchenFoulPhase.Helping, double.PositiveInfinity); break;
                case Stage5KitchenFoulPhase.RefereeApproaching: Enter(Stage5KitchenFoulPhase.Penalized, PenaltySeconds); break;
                case Stage5KitchenFoulPhase.Penalized: Enter(Stage5KitchenFoulPhase.Leaving, ExitSeconds); break;
                case Stage5KitchenFoulPhase.Leaving: Enter(Stage5KitchenFoulPhase.Waiting, interval); break;
            }
        }
        internal bool TryReport(int incidentId, double approachSeconds = RefereeSeconds)
        {
            if (!IsHelping || IncidentId != incidentId || !Valid(approachSeconds)) return false;
            RefereeApproachSeconds = approachSeconds;
            lastHelpSeconds = PhaseElapsed; ReportAccepted = true; ReportElapsedSeconds = 0;
            Enter(Stage5KitchenFoulPhase.RefereeApproaching, RefereeApproachSeconds); return true;
        }
        // 한 프레임의 출현/퇴장/제재 경계를 나누어 낮은 FPS나 큰 delta에서도 가속·5초 제재를 정확히 반영한다.
        internal double Advance(double seconds, double cookingSeconds, double finishSeconds)
        {
            double consumed = 0;
            while (seconds > 1e-9 && RivalWorkSeconds < finishSeconds)
            {
                if (RivalWorkSeconds >= cookingSeconds - 1e-9 && Phase != Stage5KitchenFoulPhase.CookingFinished &&
                    Phase != Stage5KitchenFoulPhase.RefereeApproaching && !IsPenalized)
                    Enter(Stage5KitchenFoulPhase.CookingFinished, 0);
                bool doneCooking = Phase == Stage5KitchenFoulPhase.CookingFinished;
                if (!doneCooking && SecondsRemaining <= 1e-9) { Next(); continue; }
                double rate = IsPenalized ? 0 : IsHelping ? multiplier : 1;
                if (Phase == Stage5KitchenFoulPhase.RefereeApproaching && RivalWorkSeconds >= cookingSeconds - 1e-9) rate = 0;
                double step = doneCooking ? seconds : Math.Min(seconds, SecondsRemaining);
                if (rate > 0) step = Math.Min(step, ((doneCooking ? finishSeconds : cookingSeconds) - RivalWorkSeconds) / rate);
                RivalWorkSeconds = Math.Min(finishSeconds, RivalWorkSeconds + step * rate);
                PhaseElapsed += step;
                if (ReportAccepted) ReportElapsedSeconds += step;
                if (!doneCooking) SecondsRemaining = Math.Max(0, SecondsRemaining - step);
                seconds -= step; consumed += step;
                if (!doneCooking && SecondsRemaining <= 1e-9) Next();
            }
            if (RivalWorkSeconds >= cookingSeconds - 1e-9 && Phase != Stage5KitchenFoulPhase.CookingFinished &&
                Phase != Stage5KitchenFoulPhase.RefereeApproaching && !IsPenalized)
                Enter(Stage5KitchenFoulPhase.CookingFinished, 0);
            return consumed;
        }
    }
}
