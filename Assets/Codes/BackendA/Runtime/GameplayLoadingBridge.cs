using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookAndRun.Progression
{
    /// <summary>기존 Assembly-CSharp의 동명 GameFlowController와 A 관리자 사이의 최소 로딩 연결.
    /// 공통 전환 표현은 프론트가 등록하며 백엔드는 UI 없이도 로드한다.</summary>
    public static class GameplayLoadingBridge
    {
        /// <summary>결승 주방 설치 시 사용하는 A 관리자. 해제 시에는 ExistingBusinessFlow를 읽는다.</summary>
        public static GameFlowController BusinessFlow => GameFlowController.EnsureExists();
        /// <summary>씬 해제 담당이 읽는다. 관리자가 없으면 null이며 새로 생성하지 않는다.</summary>
        public static GameFlowController ExistingBusinessFlow => GameFlowController.Instance;
        /// <summary>조리·이동 담당의 씬 이름 판별. 일반 주방과 결승 전용 주방이면 true다.</summary>
        public static bool IsKitchenScene(string name) => name == "Kitchen" || IsStage5KitchenScene(name);
        /// <summary>메뉴/이동 담당 읽기: 씬 이름(단위 없음)이 튜토리얼·1~5번 배달 또는 기존 배달 연습이면 true다.
        /// 구독 없이 씬 진입 때 읽으며 알 수 없는 이름은 false다. 진행 상태는 변경하지 않는다.</summary>
        public static bool IsDeliveryScene(string name) => name == "Tutorial_delivery" ||
            name == "Stage1_Delivery" || name == "Stage2_Delivery" || name == "Stage3_Delivery" ||
            name == "Stage4_Delivery" || IsStage5DeliveryScene(name) ||
            name == "Stage1_Delivery_Practice" || name == "Stage3_Delivery_Practice";
        /// <summary>5번 배달 표시·이동 담당: 씬 이름(단위 없음)으로 본편/전용 연습 여부를 읽는다. 구독 없이 진입 때 조회하며 다른 이름은 false다.</summary>
        public static bool IsStage5DeliveryScene(string name) => name == "Stage5_Delivery" || name == "Stage5_Delivery_Practice";
        /// <summary>이동 담당이 주방/배달 진입 때 읽는 공통 속도(월드 단위/초). x=걷기, y=달리기.
        /// 본편과 튜토리얼 배달은 결승과 같은 5/7, 튜토리얼 주방은 4/5.6을 반환한다. 구독·상태 변경 없음.</summary>
        public static Vector2 GameplayMovementSpeeds(string sceneName) =>
            sceneName == "Kitchen" && CurrentChapterNumber <= 0
                ? new Vector2(4f, 5.6f) : new Vector2(5f, 7f);
        /// <summary>결승 배치 담당의 씬 이름 판별. 전용 주방에서만 true다.</summary>
        public static bool IsStage5KitchenScene(string name) => name == "Stage5_Kitchen";
        /// <summary>공통 실패 화면 담당 읽기: 확정된 강제 실패 사유. 일반 실패/진행 중이면 빈 문자열이다.
        /// 새 화면에서도 현재 값을 읽으며 정산/저장을 변경하지 않는다.</summary>
        public static string StageFailureReason => GameFlowController.Instance?.Session.LastResult?.FailureReason ?? "";
        /// <summary>공통 결과 프론트가 새 화면/매 프레임 읽는 확정 결과 사본. 진행 중/관리자 없음은 null.
        /// 구독 불필요, 금액 단위는 원이며 화면에서 재정산하지 않는다.</summary>
        public static ChapterResult StageResult => GameFlowController.Instance?.Session.LastResult;
        /// <summary>결과 화면의 사유 표시용 읽기. 제한시간이 있는 현재 회차의 시간이 0초일 때만 true.
        /// 관리자가 없으면 false. 새 화면도 즉시 읽을 수 있고 시간 변경/추가 Tick은 금지한다.</summary>
        public static bool StageTimeExpired => GameFlowController.Instance!=null && GameFlowController.Instance.Session.CurrentRules.HasTimeLimit && GameFlowController.Instance.Session.RemainingSeconds<=0;
#if UNITY_EDITOR
        /// <summary>에디터 플레이 메뉴 요청: 0~5번 실제 오프닝·게임을 시작하며 영구 저장을 차단한다.
        /// true=시작, false=전환 중 재시도 또는 잘못된 번호. Play 종료 때 차단이 해제된다.</summary>
        public static bool BeginEditorStagePlay(int stage) => GameFlowController.EnsureExists().BeginEditorStagePlay(stage);
        /// <summary>에디터 메뉴 전용: 0은 저장 차단, 1~5는 해당 엔딩 예약, -1/-2는 1번/튜토리얼 오프닝, -3은 튜토리얼 완료 소개. 준비 전이면 false, 다음 에디터 업데이트에 재시도한다.</summary>
        public static bool BeginEditorCutscenePreview(int endingStage)=>GameFlowController.EnsureExists().BeginEditorCutscenePreview(endingStage);
#endif
        /// <summary>5번 프론트/B 읽기: 오프닝 완료 후 입력 허용 여부. 구독 없이 현재 상태를 읽는다.</summary>
        public static bool CanPreviewStage5 => GameFlowController.Instance!=null && GameFlowController.Instance.IsStage5OpeningReady && GameFlowController.Instance.CanAcceptActions;
        /// <summary>5번 컷신 종료/스킵 담당: 시작 때 받은 token(회차 ID)으로 한 번 요청. 이전/중복/잘못된 씬이면 false.</summary>
        public static bool CompleteStage5Opening(int token)=>GameFlowController.Instance!=null && GameFlowController.Instance.CompleteStage5Opening(token);
        /// <summary>5번 미리보기 소유자가 시작 시 held=true, OnDisable 시 false 요청. owner는 소유 컴포넌트.
        /// 오프닝과 독립 프리뷰의 시계만 보류하며 입력/점수/재화는 변경하지 않는다. 관리자 없음은 무시한다.</summary>
        public static void HoldStage5PreviewClock(UnityEngine.Object owner,bool held)
        {
            if(GameFlowController.Instance!=null)GameFlowController.Instance.SetBusinessClockSuspended(owner,held);
        }
        /// <summary>엔딩 프론트 매 프레임 조회. A의 예약 여부이며 UI/재화 변경 없음, 구독/해제 불필요.</summary>
        public static bool IsStage1EndingPending => GameFlowController.Instance != null && GameFlowController.Instance.IsStage1EndingPending;
        /// <summary>엔딩 시작 때 보관하는 회차 ID(단위 없음). 예약 없음은 -1.</summary>
        public static int Stage1EndingToken => IsStage1EndingPending ? GameFlowController.Instance.Session.RunId : -1;
        /// <summary>엔딩 암전 뒤 현재 회차 ID로 요청. true면 주방 복귀 수락, 이전 회차/로딩/누락은 false.</summary>
        public static bool ReturnToStage1EndingKitchen(int runId) => GameFlowController.Instance != null && GameFlowController.Instance.ReturnToStage1EndingKitchen(runId);
        /// <summary>엔딩 종료/스킵 담당이 회차 ID로 요청. true면 한 번 정산 결과 연결, 중복/이전 회차는 false.
        /// 재화는 추가 지급하지 않는다.</summary>
        public static bool CompleteStage1Ending(int runId) => GameFlowController.Instance != null && GameFlowController.Instance.CompleteStage1Ending(runId);

        /// <summary>프론트/B 매 프레임 또는 새 화면에서 읽는 공통 엔딩 잠금. 구독 불필요, 시간/재화 변경 없음.</summary>
        public static bool IsEndingPending => GameFlowController.Instance!=null && GameFlowController.Instance.IsEndingPending;
        /// <summary>전환 프론트가 매 프레임 읽는 엔딩 후 선택 복귀 상태. true 동안 주방과 로딩 그림을 드러내지 않는다.
        /// 읽기 전용이며 구독 불필요. 완료/상태 변경은 A가 처리한다.</summary>
        public static bool IsReturningFromEnding => GameFlowController.Instance!=null && GameFlowController.Instance.IsReturningFromEnding;
        /// <summary>2번 프론트 예약 조회. 새 화면에서 즉시 읽으며 구독/해제 불필요.</summary>
        public static bool IsStage2EndingPending => GameFlowController.Instance!=null && GameFlowController.Instance.IsStage2EndingPending;
        /// <summary>학교 엔딩 프론트 Update에서 읽기: 마지막 학생 수령/문 닫힘이 끝난 엔딩 예약만 true. 상태/시간/재화는 변경하지 않는다.</summary>
        public static bool CanPlayStage2Ending => IsStage2EndingPending && !GameFlowController.Instance.Stage2DeliveryPresentationHeld;
        /// <summary>2번 연출 시작 때 보관하는 RunId. 예약 없음은 -1.</summary>
        public static int Stage2EndingToken => IsStage2EndingPending ? GameFlowController.Instance.Session.RunId : -1;
        /// <summary>2번 암전 뒤 RunId로 주방 복귀 요청. 이전 회차/로딩/씬 누락은 false.</summary>
        public static bool ReturnToStage2EndingKitchen(int token) => GameFlowController.Instance!=null && GameFlowController.Instance.ReturnToStage2EndingKitchen(token);
        /// <summary>2번 종료/스킵 담당이 저장한 RunId로 완료 요청. 중복/이전 회차/로딩은 false. 보상·해금은 A만 처리한다.</summary>
        public static bool CompleteStage2Ending(int token) => GameFlowController.Instance!=null && GameFlowController.Instance.CompleteStage2Ending(token);

        /// <summary>3번 프론트 예약 조회. 새 화면에서 즉시 읽으며 구독/해제 불필요.</summary>
        public static bool IsStage3EndingPending => GameFlowController.Instance!=null && GameFlowController.Instance.IsStage3EndingPending;
        /// <summary>3번 연출 시작 때 보관하는 RunId. 예약 없음은 -1.</summary>
        public static int Stage3EndingToken => IsStage3EndingPending ? GameFlowController.Instance.Session.RunId : -1;
        /// <summary>3번 암전 뒤 RunId로 주방 복귀 요청. 이전 회차/로딩/씬 누락은 false.</summary>
        public static bool ReturnToStage3EndingKitchen(int token) => GameFlowController.Instance!=null && GameFlowController.Instance.ReturnToStage3EndingKitchen(token);
        /// <summary>3번 종료/스킵 담당이 저장한 RunId로 완료 요청. 중복/이전 회차/로딩은 false. 보상·해금은 A만 처리한다.</summary>
        public static bool CompleteStage3Ending(int token) => GameFlowController.Instance!=null && GameFlowController.Instance.CompleteStage3Ending(token);

        /// <summary>프론트 매 프레임/새 화면 조회: 현재 챕터 번호. 세션 없으면 -1, 시간/재화 변경 없음.</summary>
        public static int CurrentChapterNumber => GameFlowController.Instance!=null ? GameFlowController.Instance.Session.ChapterNumber : -1;
        /// <summary>4번 프론트 읽기: 기존 성공 조건 충족 뒤의 예약 여부. 새 화면은 즉시 읽고 프레임마다 확인 가능하며 시간/재화는 변경하지 않는다.</summary>
        public static bool IsStage4EndingPending => GameFlowController.Instance!=null && GameFlowController.Instance.IsStage4EndingPending;
        /// <summary>4번 프론트: 재생 시작 때 보관하는 회차 토큰. 예약이 없으면 -1이며 완료 요청에 그대로 전달한다.</summary>
        public static int Stage4EndingToken => IsStage4EndingPending ? GameFlowController.Instance.Session.RunId : -1;
        /// <summary>4번 프론트: 종료/스킵 정리 뒤 호출. 현재 회차 정산을 한 번 확정하면 true, 중복/이전 토큰/로딩/미예약은 false. 추가 보상은 없다.</summary>
        public static bool CompleteStage4Ending(int token) => GameFlowController.Instance!=null && GameFlowController.Instance.CompleteStage4Ending(token);
        /// <summary>5번 엔딩 프론트 읽기. 성공 예약만 true. 활성화 시 현재 값을 읽고 Changed 알림은 GameFlowController에서 구독/해제한다.</summary>
        public static bool IsStage5EndingPending => GameFlowController.Instance!=null && GameFlowController.Instance.IsStage5EndingPending;
        /// <summary>프론트가 종료 화면의 회차 유효성을 확인할 때 읽는다. 관리자 없음은 -1, 구독 없이 현재 값을 읽으며 상태를 변경하지 않는다.</summary>
        public static int CurrentRunToken => GameFlowController.Instance!=null ? GameFlowController.Instance.Session.RunId : -1;
        /// <summary>프론트가 5번 엔딩 시작 시 보관할 회차 ID. 대기 없음은 -1이며 상태를 변경하지 않는다.</summary>
        public static int Stage5EndingToken => IsStage5EndingPending ? GameFlowController.Instance.Session.RunId : -1;
        /// <summary>프론트가 암전/스킵 정리 후 현재 토큰으로 호출. 실패/중복은 false, 성공은 기존 저장·결과 처리 한 번만 수행한다.</summary>
        public static bool CompleteStage5Ending(int token) => GameFlowController.Instance!=null && GameFlowController.Instance.CompleteStage5Ending(token);
        /// <summary>공통 엔딩 프론트 조회: 암전 대기 여부. 구독 불필요, 새 화면에서 즉시 읽는다.</summary>
        public static bool IsGenericEndingPending => GameFlowController.Instance!=null && GameFlowController.Instance.IsGenericEndingPending;
        /// <summary>공통 엔딩 시작 때 저장할 RunId. 대기 없으면 -1, 단위 없음.</summary>
        public static int GenericEndingToken => IsGenericEndingPending ? GameFlowController.Instance.Session.RunId : -1;
        /// <summary>공통 암전 완료 담당: 저장한 회차 ID로 결과 확정 요청. 중복/이전 회차는 false, 추가 보상 없음.</summary>
        public static bool CompleteGenericEnding(int token) => GameFlowController.Instance!=null && GameFlowController.Instance.CompleteGenericEnding(token);

        /// <summary>실패 화면 담당이 매 프레임/새 화면 진입 때 읽는 본편 실패 여부. 인자·단위 없음.
        /// 관리자/회차가 없거나 성공/튜토리얼이면 false. 학교의 마지막 정산 반응 중에도 false로 기다리고 문 닫힘 뒤 true가 된다.
        /// 발각 등 강제 실패는 즉시 표시한다. 구독·해제가 필요 없으며 시간·재화를 변경하지 않는다.</summary>
        public static bool IsStageFailure => GameFlowController.Instance != null && GameFlowController.Instance.HasRun &&
            GameFlowController.Instance.Stage1Mode && GameFlowController.Instance.Session.State == SessionState.Result &&
            GameFlowController.Instance.Session.LastResult != null && !GameFlowController.Instance.Session.LastResult.Passed &&
            !GameFlowController.Instance.Stage2ResultPresentationPending;

        /// <summary>시작 선택 프론트가 열릴 때 읽는 이어하기 가능 여부. 저장/진행 없음은 false, 조회만 하며 이벤트 구독 불필요.</summary>
        public static bool CanContinueGame => GameFlowController.EnsureExists().CanContinueGame;
        /// <summary>새 게임 이름 입력창이 읽는 최대 길이(자). 이름과 진행은 입력을 확정할 때만 저장한다.</summary>
        public static int PlayerNameLimit => GameFlowController.PlayerNameLimit;
        /// <summary>주인공 대사 표시 담당이 창을 열 때 읽는다. 진행 관리자나 저장 이름이 없으면 기본 이름을 반환한다.</summary>
        public static string PlayerName => GameFlowController.Instance?.PlayerName ?? GameFlowController.DefaultPlayerName;
        /// <summary>처음부터 확인 버튼이 이름(1~16자)을 전달한다. true면 이름을 저장하고 기존 진행을 초기화해 튜토리얼을 시작한다.
        /// 이름 오류/전환 중/씬 누락은 false로 무변경. true일 때만 이전 B/조리 데이터를 정리한다.</summary>
        public static bool StartFreshTutorial(string name) => GameFlowController.EnsureExists().StartFreshTutorial(name);
        /// <summary>이어하기 버튼 담당 호출. 인자 없음. true면 현재 회차 재개 또는 저장 해금 선택 화면/미완료 튜토리얼 로드.
        /// false면 저장 없음/전환 중/씬 누락이므로 메뉴 유지. 화면에서 재화·시간을 추가 변경하지 않는다.</summary>
        public static bool ContinueSavedGame() => GameFlowController.EnsureExists().ContinueSavedGame();
        /// <summary>상점/조리 프론트의 읽기 전용 조회 창구. 현재 잔액·구매 단계만 읽으며 변경은 TryBuy로 요청한다.</summary>
        public static GameSession ShopSession => GameFlowController.EnsureExists().Session;
        /// <summary>B 자동 조리/트레이 담당이 시작·입고 직전에 읽는 패티 기계 구매 여부. 관리자 없음/미구매는 false.
        /// 조회로 관리자를 생성하거나 저장/수량을 변경하지 않는다. 화면은 OnEnable에 ShopChanged 구독 후 즉시 조회하고 OnDisable에 해제한다.</summary>
        public static bool HasAutomaticPattyMachine => GameFlowController.Instance != null &&
            GameFlowController.Instance.Session.GetPurchaseLevel(ProgressionSettings.AutoPattyMachineId) > 0;
        /// <summary>상점 표시용 등록 상품 목록. 보유 단계로 각 상품의 GetNextPrice를 호출해 다음 비용(원)을 읽는다.</summary>
        public static System.Collections.Generic.IReadOnlyList<ShopItemDefinition> ShopOffers => GameFlowController.EnsureExists().Settings.shopItems;
        /// <summary>상점 표시 담당이 OnEnable에서 구독하고 OnDisable에서 해제. 구독 직후 ShopSession을 읽는다.</summary>
        public static event Action ShopChanged
        {
            add { GameFlowController.EnsureExists().Changed += value; }
            remove { if (GameFlowController.Instance != null) GameFlowController.Instance.Changed -= value; }
        }
        /// <summary>상품 버튼 담당이 영구 ID로 구매를 요청한다. 성공 때만 true, 저장·잔액 처리를 화면에서 중복하지 않는다.</summary>
        public static bool TryBuy(string id) => GameFlowController.EnsureExists().TryBuy(id);
        /// <summary>상점 도구 선택 UI 요청. ID/1~보유 단계를 전달하며 성공 때만 true. 별도 비용 차감 없이 저장·ShopChanged로 갱신한다.</summary>
        public static bool TrySetAppliedLevel(string id, int level) => GameFlowController.EnsureExists().TrySetAppliedLevel(id, level);

        /// <summary>선택 화면 프론트가 번호(0~5, 단위 없음)로 클리어 여부만 읽는다. 범위 오류는 false.
        /// 재선택/주문/재화/시간을 변경하지 않으며 표시용으로 사용한다.</summary>
        public static bool IsStageCleared(int stageNumber) => GameFlowController.EnsureExists().IsStageCleared(stageNumber);
        /// <summary>선택 프론트가 0~5번 해금 여부를 조회한다. 범위 오류는 false이며 화면에서 추가 해금하지 않는다.</summary>
        public static bool IsStageUnlocked(int stageNumber) => GameFlowController.EnsureExists().IsStageUnlocked(stageNumber);
        /// <summary>선택 화면 프론트가 열릴 때 읽는 성공 후 소개 대기 여부. 상태 변경은 확인 요청으로만 처리한다.</summary>
        public static bool StageIntroductionPending => GameFlowController.Instance!=null && GameFlowController.Instance.StageIntroductionPending;
        /// <summary>마지막 계속하기 담당 요청. 현재 선택 씬의 대기 소개를 한 번 확인하면 true, 중복/전환 중은 false.</summary>
        public static bool ConfirmStageIntroduction() => GameFlowController.EnsureExists().ConfirmStageIntroduction();
        /// <summary>선택 버튼 표시 담당: OnEnable 구독/OnDisable 해제. 실제 성공 기록 추가 시 색상만 갱신한다.
        /// 구독 직후 IsStageCleared를 읽어 현재 상태를 표시하고 중복 클리어 처리는 요청하지 않는다.</summary>
        public static event Action StageClearsChanged
        {
            add { GameFlowController.EnsureExists().StageClearsChanged += value; }
            remove { if (GameFlowController.Instance != null) GameFlowController.Instance.StageClearsChanged -= value; }
        }
        /// <summary>튜토리얼 오프닝 종료 담당 호출. true면 현재 설명 확인 수락, false면 중복/전환/다른 화면으로 무변경.
        /// 시계 잠금은 A가 관리하므로 프론트가 timeScale/시간을 직접 변경하지 않는다.</summary>
        public static bool ConfirmTutorialBriefing() => GameFlowController.EnsureExists().ConfirmTutorialBriefing();
        /// <summary>안내가 재연결 시 읽는 0번 패티 S 요청 기록. 자동 완성 조건으로 쓰지 않으며 본편은 false다.</summary>
        public static bool TutorialPattyLessonRead => IsTutorialMode && GameFlowController.Instance.TutorialPattyLessonRead;
        /// <summary>안내가 재연결 시 읽는 0번 재시도 튀김 S 요청 기록. 자동 완성 조건으로 쓰지 않으며 본편은 false다.</summary>
        public static bool TutorialFriesLessonRead => IsTutorialMode && GameFlowController.Instance.TutorialFriesLessonRead;
        /// <summary>주방 B가 매 프레임 첫 과열 대사를 넘겼는지 확인한다. 튜토리얼 외에는 false다.</summary>
        public static bool TutorialBurnExplained => IsTutorialMode && GameFlowController.Instance.TutorialBurnExplained;
        /// <summary>안내 담당이 탄 패티 대사의 Space 입력에서 호출한다. 인자 없음. 다른 단계·정지·중복은 false다.</summary>
        public static bool ConfirmTutorialBurn() => IsTutorialMode && GameFlowController.Instance.ConfirmTutorialBurn();
        /// <summary>조리 안내의 S 입력 담당. fries=true는 재시도 튀김, false는 패티이며 true일 때만 확인을 수락한다.
        /// 실패는 무변경. 안내는 로딩 잠금을 만들지 않으며 일반 이동과 조리를 유지한다.</summary>
        public static bool ConfirmTutorialCookingLesson(bool fries) => GameFlowController.EnsureExists().ConfirmTutorialCookingLesson(fries);
        /// <summary>조리 시간 소유자 B가 Cooking 슬롯 Tick 전에 호출. fries=true는 튀김, false는 패티.
        /// true는 Space 요청 한 번 소비, false는 무변경. 완성 시점 이동만 하며 음식은 지급하지 않는다.</summary>
        public static bool ConsumeTutorialCookingSkip(bool fries) => GameFlowController.Instance!=null && GameFlowController.Instance.ConsumeTutorialCookingSkip(fries);
        /// <summary>일시정지 메뉴 프론트가 열기 전에 읽는다. 진행 중 회차이고 로딩/전환 중이 아니면 true.
        /// 읽기 전용이며 화면 종류와 조립 모달 여부는 프론트가 추가 검사한다. false이면 메뉴 열기를 무시한다.</summary>
        public static bool CanOpenSystemMenu => GameFlowController.Instance != null && GameFlowController.Instance.HasRun &&
            GameFlowController.Instance.Session.State == SessionState.Playing && !IsLoading && !GameFlowController.Instance.IsSwitchingScene;
        /// <summary>프론트가 매 프레임 읽는 전역 메뉴/ESC 소비/튜토리얼 상태. 값을 직접 변경하지 않는다.</summary>
        public static bool IsSystemMenuOpen => GameFlowController.Instance != null && GameFlowController.Instance.IsSystemMenuOpen;
        /// <summary>이번 프레임 ESC 처리 여부. 다른 모달은 true이면 같은 ESC를 다시 처리하지 않는다.</summary>
        public static bool PauseShortcutConsumedThisFrame => GameFlowController.Instance != null && GameFlowController.Instance.PauseShortcutConsumedThisFrame;
        /// <summary>프론트가 읽는 실제 씬 전환 여부. 포장 창 등 소유한 모달 로딩과 구분한다.</summary>
        public static bool IsSceneSwitching => GameFlowController.Instance != null && GameFlowController.Instance.IsSwitchingScene;
        /// <summary>2번 프론트 읽기: 예약 여부. 새 씬에서도 즉시 조회하며 구독/해제 불필요, 시간/재화 변경 없음.</summary>
        public static bool IsStage2OpeningPending => GameFlowController.Instance != null && GameFlowController.Instance.IsStage2OpeningPending;
        /// <summary>2번 연출 시작 때 보관할 RunId(단위 없음). 예약 없음은 -1, 구독 불필요.</summary>
        public static int Stage2OpeningToken => IsStage2OpeningPending ? GameFlowController.Instance.Session.RunId : -1;
        /// <summary>Stage2_Start 직접 진입 담당: 기존 준비 씬/주방으로 이동 요청. 중복/전환/잘못된 씬은 false.</summary>
        public static bool StartStage2Opening() => GameFlowController.EnsureExists().StartStage2Opening();
        /// <summary>2번 완료/스킵 담당이 시작 때 저장한 RunId로 요청. 중복/이전 회차는 false. 시계와 주문을 추가 변경하지 않는다.</summary>
        public static bool CompleteStage2Opening(int token) => GameFlowController.Instance != null && GameFlowController.Instance.CompleteStage2Opening(token);
        /// <summary>공통 로더 없이 Stage4_Start에 도착했을 때 자동 진입 담당이 실제 로드 완료 후 한 번 호출한다. 인자 없음.
        /// 선택한 4번 회차를 유지해 Kitchen으로 이어 가며, 중복/다른 씬/다른 회차는 false·무변경이다.</summary>
        public static bool ContinueStage4StartToKitchen() => GameFlowController.EnsureExists().ContinueStage4StartToKitchen();
        /// <summary>3번 프론트 읽기: 예약 여부. 새 씬에서도 즉시 조회하며 구독/해제 불필요, 시간/재화 변경 없음.</summary>
        public static bool IsStage3OpeningPending => GameFlowController.Instance != null && GameFlowController.Instance.IsStage3OpeningPending;
        /// <summary>3번 연출 시작 때 보관할 RunId(단위 없음). 예약 없음은 -1, 구독 불필요.</summary>
        public static int Stage3OpeningToken => IsStage3OpeningPending ? GameFlowController.Instance.Session.RunId : -1;
        /// <summary>3~5번 직접 진입 담당: stageNumber(3~5, 기본 3)로 기존 준비 씬/주방 이동 요청. 중복/전환/잘못된 번호·씬은 false.</summary>
        public static bool StartStage3Opening(int stageNumber = 3) => GameFlowController.EnsureExists().StartStage3Opening(stageNumber);
        /// <summary>3번 완료/스킵 담당이 시작 때 저장한 RunId로 요청. 중복/이전 회차는 false. 시계와 주문을 추가 변경하지 않는다.</summary>
        public static bool CompleteStage3Opening(int token) => GameFlowController.Instance != null && GameFlowController.Instance.CompleteStage3Opening(token);
        /// <summary>1번 연출 프론트 읽기: 선택 버튼에서 예약한 입력/시계 잠금. 구독은 별도로 필요 없으며 새 화면도 즉시 읽는다.</summary>
        public static bool IsStage1OpeningPending => GameFlowController.Instance != null && GameFlowController.Instance.IsStage1OpeningPending;
        /// <summary>오프닝 프론트 읽기: 연출 잠금을 제외한 실제 씬 로딩/페이드 여부. false가 된 뒤 연출을 시작한다.</summary>
        public static bool IsSceneLoading => GameFlowController.Instance != null &&
            (GameFlowController.Instance.IsSwitchingScene || GameFlowController.Instance.Session.LoadingDepth > 0);
        /// <summary>오프닝 담당이 실제 본편 세션 준비 후 저장하는 회차 토큰(단위 없음). 완료/취소 시 그대로 전달한다.</summary>
        public static int Stage1OpeningToken => GameFlowController.EnsureExists().Session.RunId;
        /// <summary>오프닝 프론트: 주문 준비 또는 취소 정리 후 저장한 토큰으로 완료를 요청한다.
        /// 이전 회차/중복이면 false로 무변경이며 재화/시간을 별도로 수정하지 않는다.</summary>
        public static bool CompleteStage1Opening(int token) => GameFlowController.Instance != null && GameFlowController.Instance.CompleteStage1Opening(token);
        /// <summary>표시 담당이 읽는 실제 0번 회차 여부. 상태 변경은 시작/진행 요청을 사용한다.</summary>
        public static bool IsTutorialMode => GameFlowController.Instance != null && GameFlowController.Instance.TutorialMode;
        /// <summary>안내 담당이 실제 행동 관측을 보낼 수 있는 상태. 일반 씬 전환/정지 중에는 false다.</summary>
        public static bool CanGuideTutorial => IsTutorialMode && GameFlowController.Instance.CanAcceptActions;
        /// <summary>안내 화면을 새로 열 때 즉시 읽는 현재 단계. 화면에서 값을 직접 변경하지 않는다.</summary>
        public static TutorialGuideStep GuideStep => GameFlowController.EnsureExists().TutorialGuide.Step;
        /// <summary>전체 화면 ESC 프론트가 열기/닫기 때 호출. false이면 현재 표시 유지, 시간은 A만 제어한다.</summary>
        public static bool SetSystemMenuOpen(bool open) => GameFlowController.EnsureExists().SetSystemMenuOpen(open);
        /// <summary>전역 메뉴의 선택/메인 메뉴 버튼 연결. 전환 실패 시 false이며 현재 씬을 유지한다.</summary>
        public static bool ReturnToStageSelection() => GameFlowController.EnsureExists().ReturnToStageSelection();
        /// <summary>ESC 메뉴에서 현재 스테이지를 다시 시작한다. 진행 중/실패 상태에 맞춰 재도전 또는 재선택 흐름을 사용한다.</summary>
        public static bool RetryCurrentStage() => GameFlowController.EnsureExists().RetryCurrentStage();
        /// <summary>전역 메뉴 버튼 요청. 인자/반환값 없음, 전환 중이면 관리자가 요청을 무시한다.</summary>
        public static void ReturnToMenu() => GameFlowController.EnsureExists().ReturnToMenu();
        /// <summary>관측 프론트가 실제 수행값(월드 거리/개수)으로 안내 진행을 요청한다. 재화/음식을 수정하지 않는다.</summary>
        public static bool ObserveTutorialGuide(TutorialGuideObservation value) => GameFlowController.EnsureExists().ObserveTutorialGuide(value);

        /// <summary>프론트 공통 전환 담당이 BeforeSceneLoad에서 등록. 인자는 빌드 씬 이름이며 반환 열거자가 로드 완료까지 실행된다.
        /// 미등록이면 기본 비동기 로드. 화면 표시/시간 차감은 호출자가 중복 처리하지 않는다.</summary>
        public static Func<string, IEnumerator> SceneLoader { get; set; }
        /// <summary>기존 페이드/오프닝 담당이 읽는 공통 전환 진행 여부. 상태 변경 요청은 GameFlowController를 통한다.</summary>
        public static bool IsTransitionActive { get; set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTransition() { SceneLoader = null; IsTransitionActive = false; }
        /// <summary>씬 연결 담당이 코루틴으로 호출. 씬 이름은 Build Profiles 기준이며 완료까지 대기한다.
        /// 씬 누락은 예외로 전달한다. 연출 미등록 시에도 기본 로드는 동작한다.</summary>
        public static IEnumerator LoadScene(string sceneName)
        {
            if (SceneLoader != null) { yield return SceneLoader(sceneName); yield break; }
            var operation = SceneManager.LoadSceneAsync(sceneName);
            while (operation != null && !operation.isDone) yield return null;
        }

        /// <summary>메뉴 담당이 새 게임 시작 때 호출. true는 주방 스테이지 0 튜토리얼, false는 기존 Kitchen 일반 시작이다.
        /// 전환 중/씬 누락이면 관리자가 요청을 무시한다. 타이머/재화를 화면에서 중복 초기화하지 않는다.</summary>
        public static void StartGame(bool tutorial)
        {
            if (tutorial) GameFlowController.EnsureExists().StartTutorialGame();
            else GameFlowController.EnsureExists().StartNewGame();
        }
        /// <summary>전환 표현 담당이 로딩 시작에 구독하고 finally에서 해제한다. 새 회차가 되면 로딩 토큰을 다시 잡는다.
        /// 현재 잠금은 IsLoading으로 읽는다. 이 이벤트에서 재화/시간/진행을 변경하지 않는다.</summary>
        public static event Action RunReset
        {
            add { GameFlowController.EnsureExists().RunReset += value; }
            remove { if (GameFlowController.Instance != null) GameFlowController.Instance.RunReset -= value; }
        }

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
        /// <summary>학교·결승 포장 담당이 열 때 요청. 입력만 잠그고 시간은 계속 흐른다. 실패 -1, 성공은 닫기 때 쓸 회차 토큰이다.</summary>
        public static int BeginSchoolPacking(UnityEngine.Object owner) => GameFlowController.EnsureExists().BeginSchoolPacking(owner);
        /// <summary>학교·결승 포장 담당 매 프레임 조회. 이전 회차/종료/해제라면 false이므로 창을 닫는다. 조회만 하며 구독 불필요.</summary>
        public static bool OwnsSchoolPacking(UnityEngine.Object owner,int token) => GameFlowController.Instance!=null && GameFlowController.Instance.OwnsSchoolPacking(owner,token);
        /// <summary>학교 포장 선택/메모/확정 담당이 직전에 읽는 입력 허용 여부. 일시정지/실제 로딩/종료는 false다.</summary>
        public static bool CanUseSchoolPacking(UnityEngine.Object owner,int token) => GameFlowController.Instance!=null && GameFlowController.Instance.CanUseSchoolPacking(owner,token);
        /// <summary>학교 포장 닫기/OnDisable에서 자기 owner·token만 해제한다. 시간/재화/실제 로딩은 변경하지 않는다.</summary>
        public static void EndSchoolPacking(UnityEngine.Object owner,int token) {if(GameFlowController.Instance!=null)GameFlowController.Instance.EndSchoolPacking(owner,token);}
        /// <summary>자신의 로딩 토큰을 보유한 포장 UI만 읽는다. 월드 정지 중 창 내부 선택은 허용하지만,
        /// 실제 씬 전환·중첩 로딩·일시정지·정산 중에는 false다. 토큰 소유 확인은 호출자가 담당한다.</summary>
        public static bool CanUseOwnedOverlay(int runToken) => GameFlowController.Instance!=null &&
            GameFlowController.Instance.Session.RunId==runToken &&
            !GameFlowController.Instance.IsStage1OpeningPending && !IsStage2OpeningPending && !IsStage3OpeningPending && !IsEndingPending &&
            !GameFlowController.Instance.IsSwitchingScene && !GameFlowController.Instance.Session.IsPaused &&
            GameFlowController.Instance.Session.LoadingDepth==1 &&
            (!GameFlowController.Instance.HasRun || GameFlowController.Instance.Session.State==SessionState.Playing);
        /// <summary>튀김 시간 담당용 읽기 판정. ownedPackingOverlay는 포장 담당이 자기 잠금만 확인한 값이다.
        /// 포장 외 로딩·씬 전환·일시정지·정산에서는 false. 영업 타이머나 입력 잠금은 변경하지 않는다.</summary>
        public static bool CanAdvanceBackgroundCooking(bool ownedPackingOverlay)
        {
            var flow = GameFlowController.Instance;
            return flow == null || (!flow.IsSwitchingScene && !flow.Session.IsPaused &&
                !flow.IsStage1OpeningPending && !IsStage2OpeningPending && !IsStage3OpeningPending && !flow.IsEndingPending &&
                (!flow.HasRun || flow.Session.State == SessionState.Playing) &&
                (flow.Session.LoadingDepth == 0 || (ownedPackingOverlay && flow.Session.LoadingDepth == 1)));
        }
        /// <summary>포장 창을 ESC로 닫을 때 호출. 같은 입력으로 일시정지까지 열리는 것을 막는다.</summary>
        public static void ConsumePauseShortcut() {GameFlowController.Instance?.ConsumePauseShortcut();}
        /// <summary>조리 입력 담당이 읽는 전체 씬 로딩/포장/시작·엔딩 연출 입력 잠금 상태. 학교 포장은 입력만 막고 시계는 유지한다.
        /// 실제 씬 로딩 여부는 IsSceneLoading을 읽는다. 화면에서 직접 수정하지 않는다.</summary>
        public static bool IsLoading => GameFlowController.Instance!=null &&
            (GameFlowController.Instance.IsSwitchingScene || GameFlowController.Instance.Session.LoadingDepth>0 || GameFlowController.Instance.IsSchoolPackingOpen ||
             GameFlowController.Instance.IsStage1OpeningPending || IsStage2OpeningPending || IsStage3OpeningPending || IsEndingPending);
    }
}
