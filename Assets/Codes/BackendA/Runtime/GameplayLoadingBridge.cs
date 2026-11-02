namespace CookAndRun.Progression
{
    /// <summary>기존 Assembly-CSharp의 동명 GameFlowController와 A 관리자 사이의 최소 로딩 연결.
    /// 주방의 기존 SceneFadeIn은 계속 사용하고 영업 타이머만 같은 로딩 토큰으로 제어한다.</summary>
    public static class GameplayLoadingBridge
    {
        /// <summary>MainPlay 시작 버튼 담당: 진행 중 회차는 주방으로 재개하고, 없을 때만 실제 0번 새 게임을 시작한다.
        /// 인자 없음. 거부 시 false로 현재 화면 유지. 조리 측 동명 관리자 대신 A에 상태 변경을 요청한다.</summary>
        public static bool StartOrResumeMainPlay() => GameFlowController.EnsureExists().HasRun ?
            GameFlowController.Instance.ResumeMainPlay() : GameFlowController.Instance.StartTutorialGame();
        /// <summary>메뉴 표시 담당이 읽는 현재 진행 회차 유무. true이면 음식/오프닝을 새 게임으로 초기화하지 않는다.</summary>
        public static bool HasBusinessRun => GameFlowController.Instance != null && GameFlowController.Instance.HasRun;
        /// <summary>기존 페이드 담당이 시작 시 호출. 완료/취소 시 End에 그대로 전달할 회차 토큰이다.</summary>
        public static int Begin() => GameFlowController.EnsureExists().BeginLoading();
        /// <summary>이전 회차의 완료 콜백은 새 회차의 로딩을 해제하지 않는다.</summary>
        public static void End(int token) {if(GameFlowController.Instance!=null)GameFlowController.Instance.EndLoading(token);}
        /// <summary>자신의 로딩 토큰을 보유한 포장 UI만 읽는다. 월드 정지 중 창 내부 선택은 허용하지만,
        /// 실제 씬 전환·중첩 로딩·일시정지·정산 중에는 false다. 토큰 소유 확인은 호출자가 담당한다.</summary>
        public static bool CanUseOwnedOverlay(int runToken) => GameFlowController.Instance!=null &&
            GameFlowController.Instance.Session.RunId==runToken &&
            !GameFlowController.Instance.IsSwitchingScene && !GameFlowController.Instance.Session.IsPaused &&
            GameFlowController.Instance.Session.LoadingDepth==1 &&
            (!GameFlowController.Instance.HasRun || GameFlowController.Instance.Session.State==SessionState.Playing);
        /// <summary>튀김 시간 담당용 읽기 판정. ownedPackingOverlay는 포장 담당이 자기 잠금만 확인한 값이다.
        /// 포장 외 로딩·씬 전환·일시정지·정산에서는 false. 영업 타이머나 입력 잠금은 변경하지 않는다.</summary>
        public static bool CanAdvanceBackgroundCooking(bool ownedPackingOverlay)
        {
            var flow = GameFlowController.Instance;
            return flow == null || (!flow.IsSwitchingScene && !flow.Session.IsPaused &&
                (!flow.HasRun || flow.Session.State == SessionState.Playing) &&
                (flow.Session.LoadingDepth == 0 || (ownedPackingOverlay && flow.Session.LoadingDepth == 1)));
        }
        /// <summary>포장 창을 ESC로 닫을 때 호출. 같은 입력으로 일시정지까지 열리는 것을 막는다.</summary>
        public static void ConsumePauseShortcut() {GameFlowController.Instance?.ConsumePauseShortcut();}
        /// <summary>조리 입력 담당이 읽는 전체 씬 로딩/포장 잠금 상태.</summary>
        public static bool IsLoading => GameFlowController.Instance!=null &&
            (GameFlowController.Instance.IsSwitchingScene || GameFlowController.Instance.Session.LoadingDepth>0);
    }
}
