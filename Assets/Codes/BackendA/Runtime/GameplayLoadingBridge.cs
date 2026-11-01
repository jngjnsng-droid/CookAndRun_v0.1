namespace CookAndRun.Progression
{
    /// <summary>기존 Assembly-CSharp의 동명 GameFlowController와 A 관리자 사이의 최소 로딩 연결.
    /// 주방의 기존 SceneFadeIn은 계속 사용하고 영업 타이머만 같은 로딩 토큰으로 제어한다.</summary>
    public static class GameplayLoadingBridge
    {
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
        /// <summary>포장 창을 ESC로 닫을 때 호출. 같은 입력으로 일시정지까지 열리는 것을 막는다.</summary>
        public static void ConsumePauseShortcut() {GameFlowController.Instance?.ConsumePauseShortcut();}
        /// <summary>조리 입력 담당이 읽는 전체 씬 로딩/포장 잠금 상태.</summary>
        public static bool IsLoading => GameFlowController.Instance!=null &&
            (GameFlowController.Instance.IsSwitchingScene || GameFlowController.Instance.Session.LoadingDepth>0);
    }
}
