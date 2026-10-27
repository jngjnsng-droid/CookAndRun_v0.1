namespace CookAndRun.Progression
{
    /// <summary>프론트가 화면을 선택하는 진행 상태. 실제 화면은 프론트가 생성하며 Playing에서만 영업 시간이 흐른다.</summary>
    public enum SessionState
    {
        Ready,   // 준비/로딩 후 시작 대기. 로딩은 관리자 IsSwitchingScene과 Session.LoadingDepth로 별도 확인.
        Playing, // 영업 중. 일시정지 패널은 Session.IsPaused를 함께 확인.
        Result,  // 정산 화면. LastResult를 표시하고 확인 버튼은 ContinueFromResult 호출.
        Shop,    // 상점 화면. 구매는 TryBuy, 다음 챕터는 StartNextChapter 호출.
        Ending   // 엔딩 화면. LastResult.Passed로 성공/실패 구분. 재시작은 StartNewGame 호출.
    }
}
