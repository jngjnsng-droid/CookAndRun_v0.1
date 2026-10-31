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
        /// <summary>주방 입력 담당의 읽기 전용 로딩 상태. UI 정지와 실제 로딩을 혼동하지 않는다.</summary>
        public static bool IsLoading => GameFlowController.Instance!=null &&
            (GameFlowController.Instance.IsSwitchingScene || GameFlowController.Instance.Session.LoadingDepth>0);
    }
}
