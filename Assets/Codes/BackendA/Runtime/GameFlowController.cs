using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

namespace CookAndRun.Progression
{
    /// <summary>B/프론트가 읽는 주문 진행 단계. 단계 변경은 아래 Try... 함수를 통해 요청한다.</summary>
    public enum OrderPhase { AwaitingOrder, Cooking, Delivery, CustomerReaction }

    /// <summary>
    /// 백엔드 A의 연결 창구. 프론트는 이 클래스의 함수로 동작을 요청하고 Session/이벤트로 결과를 읽는다.
    /// 게임 실행 시 자동 생성되므로 씬이나 프리팹에 수동 부착할 필요가 없다.
    /// Canvas, 버튼, 이미지, 화면은 생성하지 않는다. 화면 제작과 표시/숨김은 프론트 담당이다.
    /// </summary>
    // B의 Update에서 확정된 배달 결과를 먼저 받은 후 이 LateUpdate에서 시간을 마감한다.
    [DefaultExecutionOrder(10000)]
    public sealed class GameFlowController : MonoBehaviour
    {
        /// <summary>자동 생성된 단일 관리자. 프론트 OnEnable에서는 EnsureExists()로 참조를 얻는다.</summary>
        public static GameFlowController Instance { get; private set; }
        /// <summary>화면에 표시할 현재 값. 프론트/B는 읽기만 하고 변경 요청은 이 관리자의 함수로 보낸다.</summary>
        public GameSession Session { get; private set; }
        /// <summary>상품 표시용 정보/챕터 설정. 플레이 도중 UI에서 가격이나 규칙을 변경하지 않는다.</summary>
        public ProgressionSettings Settings { get; private set; }
        /// <summary>주문 화면/조리/배달/NPC 반응 중 현재 단계. 실제 화면 전환은 프론트가 처리한다.</summary>
        public OrderPhase Phase { get; private set; }
        /// <summary>현재 처리 중인 주문 ID. 미완료 주문이 없거나 결과가 확정되면 null이다.</summary>
        public string ActiveOrderId { get; private set; }
        /// <summary>본편 회차가 시작됐는지 여부. false이면 프론트는 영업용 표시를 숨긴다.</summary>
        public bool HasRun { get; private set; }
        /// <summary>씬 전환 중 여부. 프론트는 전환 중 중복 클릭을 막고 원하는 로딩 연출을 표시한다.</summary>
        public bool IsSwitchingScene { get; private set; }
        /// <summary>조리/배달 입력 허용 여부. 상점/결과 버튼은 이 값 대신 Session.State를 확인한다.</summary>
        public bool CanAcceptActions => HasRun && Session.CanAcceptActions && !Session.Stage3Tug.InProgress && !IsSwitchingScene && !IsStage1OpeningPending && !IsStage2OpeningPending && !IsStage3OpeningPending && !IsEndingPending && !(Stage5Mode && IsStage5OpeningPending) && !IsSchoolPackingOpen &&
            Session.StudioRace?.Phase != Stage5RacePhase.Encounter && Session.StudioRace?.Phase != Stage5RacePhase.Recovering;


        private UnityEngine.Object schoolPackingOwner;
        private int schoolPackingToken;
        /// <summary>학교·결승 포장 담당/입력 담당 읽기: 포장이 소유한 월드 입력 잠금이다. 영업 시계/조리 시간/로딩 깊이는 변경하지 않는다.
        /// Changed를 OnEnable 구독/OnDisable 해제하고 새 화면에서는 현재 값을 즉시 읽는다.</summary>
        public bool IsSchoolPackingOpen => schoolPackingOwner!=null && HasRun && Session.RunId==schoolPackingToken &&
            (Session.ChapterNumber==2 || Session.StudioRace != null);
        /// <summary>학교·결승 포장창 열기 직전에 호출. owner는 창 컨트롤러, 반환값은 닫기/OnDisable에 돌려줄 회차 토큰(단위 없음).
        /// 종료/일시정지/로딩/이미 열린 창/다른 스테이지이면 -1이며 무변경. A의 시계와 사장 게이지가 계속 흐른다.</summary>
        public int BeginSchoolPacking(UnityEngine.Object owner)
        {
            string scene = SceneManager.GetActiveScene().name;
            bool schoolKitchen = Session?.ChapterNumber == 2 && scene == "Kitchen";
            bool studioKitchen = Session?.StudioRace != null && GameplayLoadingBridge.IsKitchenScene(scene);
            if(owner==null || !CanAcceptActions || !Stage1Mode || (!schoolKitchen && !studioKitchen))return -1;
            schoolPackingOwner=owner;schoolPackingToken=Session.RunId;Publish();return schoolPackingToken;
        }
        /// <summary>학교 포장 담당이 매 프레임 읽는 현재 진행 회차의 소유 여부. false면 창을 닫고 늦은 입력을 버린다.
        /// 일시정지/실제 로딩 중에는 소유를 유지하되 CanUseSchoolPacking은 false다. 별도 이벤트 구독 없이 조회 가능.</summary>
        public bool OwnsSchoolPacking(UnityEngine.Object owner,int token) => owner!=null && IsSchoolPackingOpen &&
            schoolPackingOwner==owner && schoolPackingToken==token && Session.State==SessionState.Playing && !IsEndingPending;
        /// <summary>학교 포장 선택/메모/확정 직전에 조회. 소유자와 회차가 맞아도 일시정지/로딩/시간 종료는 false다.
        /// 조회는 음식·재화·시간을 변경하지 않는다.</summary>
        public bool CanUseSchoolPacking(UnityEngine.Object owner,int token) => OwnsSchoolPacking(owner,token) && Session.CanAcceptActions &&
            !IsSwitchingScene && !IsStage1OpeningPending && !IsStage2OpeningPending && !IsSystemMenuOpen;
        /// <summary>학교 포장창 닫기/시간 종료/OnDisable에서 시작 때 받은 owner·token으로 한 번 호출한다.
        /// 다른 소유자/이전 창의 중복 해제는 false·무변경. 실제 로딩이나 다른 화면의 잠금을 해제하지 않는다.</summary>
        public bool EndSchoolPacking(UnityEngine.Object owner,int token)
        {
            if(owner==null || schoolPackingOwner!=owner || schoolPackingToken!=token)return false;
            schoolPackingOwner=null;Publish();return true;
        }

        /// <summary>프론트/B 읽기: 선택 화면 1번 또는 Stage1_Start 직접 실행의 시작 연출이 끝나기 전에는 true다.
        /// 입력/영업 시계만 차단하며 로딩 깊이나 Time.timeScale은 변경하지 않는다.
        /// Changed를 OnEnable에서 구독/OnDisable에서 해제하고 구독 직후 이 값을 읽는다.</summary>
        public bool IsStage1OpeningPending { get; private set; }

        /// <summary>B 주문 담당이 세션 준비 시 구독하고 OnDestroy에서 해제한다. 1번 연출 완료 요청이
        /// 수락된 뒤 입력/시계를 풀기 직전에 한 번 호출한다. B는 첫 주문만 준비하고 시간/재화를 변경하지 않는다.
        /// 새 화면은 이 이벤트를 재실행하지 말고 IsStage1OpeningPending/현재 주문 묶음을 읽는다.</summary>
        public event Action Stage1OpeningCompleting;
        private bool completingStage1Opening;

        /// <summary>1번 오프닝 담당이 연출 완료 또는 취소 정리 때 한 번 호출한다. A가 B에 첫 주문 준비를 알린 후 잠금을 해제한다.
        /// 인자는 연출 중 Stage1 세션의 RunId(단위 없음). 현재 회차만 해제하며 이전 회차/중복은 false다.
        /// 주문 생성·재화 변경은 하지 않는다. 화면에서 시계를 별도로 시작하지 않는다.</summary>
        public bool CompleteStage1Opening(int runId)
        {
            if (!IsStage1OpeningPending || Session.RunId != runId || completingStage1Opening) return false;
            completingStage1Opening = true;
            try { Stage1OpeningCompleting?.Invoke(); }
            finally
            {
                IsStage1OpeningPending = false;
                completingStage1Opening = false;
                skipClockThroughFrame = Time.frameCount;
                Publish();
            }
            return true;
        }

        /// <summary>프론트/B 읽기: 2번 오프닝 잠금. Changed를 OnEnable 구독/OnDisable 해제하고 즉시 현재 값을 읽는다.</summary>
        public bool IsStage2OpeningPending { get; private set; }
        /// <summary>B 주문 담당이 준비 때 구독/파괴 때 해제. 2번 연출 완료 시 첫 묶음만 준비한다.
        /// 새 화면은 현재 Batch를 읽고 이 이벤트를 재실행하지 않는다. 시간/재화를 변경하지 않는다.</summary>
        public event Action Stage2OpeningCompleting;
        bool completingStage2Opening;
        /// <summary>선택/직접 Stage2_Start 진입 담당 요청. 기존 챕터 2 규칙으로 새 회차와 오프닝을 준비한다.
        /// 잘못된 씬/전환/중복이면 false. 기존 준비 씬을 통해 Run/HUD와 주방을 연결한다.</summary>
        public bool StartStage2Opening()
        {
            string scene=SceneManager.GetActiveScene().name;
            if(IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive || IsStage2OpeningPending || IsStage3OpeningPending ||
                (scene!="Stage_Select" && scene!="Stage2_Start") || (scene=="Stage_Select" && (!IsStageUnlocked(2) || StageIntroductionPending)) || !CanLoad("Stage2_Start") || !CanLoad("Kitchen"))return false;
            Session=FreshSession(Settings.BuildRules());
            if(!Session.StartSelectedChapter(2))return false;
            IsStage1OpeningPending=false;IsStageClearPending=false;IsStage1EndingPending=false;IsStage2EndingPending=false;IsStage3EndingPending=false;IsGenericEndingPending=false;IsStage2OpeningPending=true;
            Stage1Mode=true;HasRun=true;publishedStage1Orders=0;clockHolders.Clear();
            Phase=OrderPhase.AwaitingOrder;ActiveOrderId=null;skipClockThroughFrame=Time.frameCount;
            // 학교 전용 Run의 주문 보상·배달 씬을 유지한다. 준비 씬 직접 실행은 주방으로 이어간다.
            Publish();StartCoroutine(LoadSceneRoutine(scene=="Stage2_Start"?"Kitchen":"Stage2_Start",false));return true;
        }
        /// <summary>2번 연출 종료/스킵 담당: 시작 때 저장한 RunId(단위 없음)로 요청한다.
        /// 현재 주방 회차에 한 번만 첫 주문 준비를 알리고 입력/시계를 복구한다. 이전 토큰/로딩/중복은 false.</summary>
        public bool CompleteStage2Opening(int runId)
        {
            if(!IsStage2OpeningPending || Session.RunId!=runId || completingStage2Opening || IsSwitchingScene || Session.LoadingDepth>0 ||
                SceneManager.GetActiveScene().name!="Kitchen")return false;
            completingStage2Opening=true;
            try { Stage2OpeningCompleting?.Invoke(); }
            finally { IsStage2OpeningPending=false;completingStage2Opening=false;skipClockThroughFrame=Time.frameCount;Publish(); }
            return true;
        }

        /// <summary>프론트/B 읽기: 3·4번 공통 오프닝 및 5번 시작 연출 잠금. Changed를 OnEnable 구독/OnDisable 해제하고 즉시 현재 값을 읽는다.</summary>
        public bool IsStage3OpeningPending { get; private set; }
        /// <summary>B 주문 담당이 준비 때 구독/파괴 때 해제. 3·4번 연출 완료 시 현재 단계의 첫 주문 묶음만 준비한다.
        /// 새 화면은 현재 Batch를 읽고 이 이벤트를 재실행하지 않는다. 시간/재화를 변경하지 않는다.</summary>
        public event Action Stage3OpeningCompleting;
        bool completingStage3Opening;
        /// <summary>선택/직접 시작 씬 진입 담당 요청. stageNumber 3은 주택가 회의실, 4는 재료 발견, 5는 최종전 오프닝 진입이다.
        /// 잘못된 씬/전환/중복이면 false. 기존 준비 씬을 통해 Run/HUD와 주방을 연결한다.</summary>
        public bool StartStage3Opening(int stageNumber = 3)
        {
            if (stageNumber == 5) return StartStudioFinal();
            string scene=SceneManager.GetActiveScene().name;
            if((stageNumber!=3 && stageNumber!=4) || IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive || IsStage2OpeningPending || IsStage3OpeningPending ||
                (scene!="Stage_Select" && scene!="Stage"+stageNumber+"_Start") || (scene=="Stage_Select" && (!IsStageUnlocked(stageNumber) || StageIntroductionPending)) || !CanLoad("Stage3_Start") || !CanLoad("Kitchen"))return false;
            Session=FreshSession(Settings.BuildRules());
            if(!Session.StartSelectedChapter(stageNumber))return false;
            IsStage1OpeningPending=false;IsStageClearPending=false;IsStage1EndingPending=false;IsStage2EndingPending=false;IsStage3EndingPending=false;IsGenericEndingPending=false;IsStage2OpeningPending=false;IsStage3OpeningPending=true;
            Stage1Mode=true;HasRun=true;publishedStage1Orders=0;clockHolders.Clear();
            Phase=OrderPhase.AwaitingOrder;ActiveOrderId=null;skipClockThroughFrame=Time.frameCount;
            if(stageNumber==4)RunReset?.Invoke();
            Publish();StartCoroutine(LoadSceneRoutine(stageNumber==4?(scene=="Stage4_Start"?"Kitchen":"Stage4_Start"):scene=="Stage3_Start"?"Kitchen":"Stage3_Start",false));return true;
        }

        /// <summary>결승 주방 설치 담당이 읽는다. 결승 회차가 활성화되어 있으면 true다.</summary>
        public bool Stage5Mode => HasRun && Session.StudioRace != null;
        /// <summary>주방 복귀 담당이 읽는 현재 회차의 목적지 씬 이름이다.</summary>
        public string KitchenSceneName => Stage5Mode ? "Stage5_Kitchen" : "Kitchen";
        /// <summary>결승 전용 씬의 첫 카메라 연출 담당이 읽는다. 주방 재방문 시 false다.</summary>
        public bool IsStage5OpeningPending { get; private set; }
        /// <summary>결승 주방 카메라 담당이 안내 완료 후 현재 runId(단위 없음)를 전달한다. 반환값 없음. 이전 회차·중복 완료는 무시하며 시계/재화를 별도로 변경하지 않는다.</summary>
        public void CompleteStage5KitchenIntroduction(int runId)
        {
            if (!Stage5Mode || !IsStage5OpeningPending || Session.RunId != runId) return;
            IsStage5OpeningPending = false;
            skipClockThroughFrame = Time.frameCount;
            Publish();
        }

        /// <summary>선택 화면과 결승 시작/전용 주방 직접 실행에서 호출한다. 새 회차와 주문을 준비하며 중복 요청은 false다.</summary>
        public bool StartStudioFinal()
            => BeginStudioFinal(false);
        /// <summary>전용 Stage5_Delivery_Practice 씬의 Run이 첫 초기화 때 호출한다. 인자·단위 없음.
        /// true면 독립 5번 연습 회차 준비 완료. 진행 중/로딩/다른 씬은 false로 유지한다.
        /// 주문·봉투는 B가 준비하며 연습은 저장·해금하지 않고 선택 복귀 시 원래 Session을 복원한다.</summary>
        public bool StartStudioDeliveryPractice() => BeginStudioFinal(true);
        bool BeginStudioFinal(bool practice)
        {
            string scene = SceneManager.GetActiveScene().name;
            if (HasRun || IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive ||
                (practice ? scene != "Stage5_Delivery_Practice" : scene != "Stage5_Start" && scene != "Stage_Select" && scene != "Stage5_Kitchen") ||
                (scene == "Stage_Select" && StageIntroductionPending) ||
                !CanLoad("Stage5_Kitchen") || !CanLoad("Stage5_Delivery")) return false;
            var next = FreshSession(Settings.BuildRules(), practice);
            if (!next.PrepareSelectedChapter(5) || !next.ConfigureRivalTiming(Settings.stage5RivalCookingSeconds,
                Settings.stage5RivalDeliverySeconds) || !next.StartChapter()) return false;
            if (practice) { beforePractice = Session; IsDeliveryPractice = true; }
            Session = next;
            if (!practice && Settings.stage5KitchenFoulsEnabled)
                Session.ConfigureKitchenFouls(Settings.stage5FoulFirstDelay, Settings.stage5FoulHelpDuration,
                    Settings.stage5FoulInterval, Settings.stage5FoulHelpMultiplier);
            IsStage5OpeningPending = !practice;
            IsStage3OpeningPending = !practice && scene != "Stage5_Kitchen";
            Stage1Mode = true;
            HasRun = true;
            publishedStage1Orders = 0;
            ActiveOrderId = null;
            Phase = OrderPhase.AwaitingOrder;
            clockHolders.Clear();
            skipClockThroughFrame = Time.frameCount;
            RunReset?.Invoke();
            Publish();
            if (scene == "Stage_Select") StartCoroutine(LoadSceneRoutine("Stage5_Start", false));
            return true;
        }
        /// <summary>5번 B 연결 담당: 시작 전에 구독하고 OnDisable에 해제한다. 인자 없음.
        /// 새 화면은 IsStage5OpeningReady를 읽는다. 먼저 배치된 Run은 빈 첫 묶음만 준비하고,
        /// Run이 아직 없으면 전용 주방 진입 때 준비한다. 기존 주문·봉투를 중복 생성하거나 정산하지 않는다.</summary>
        public event Action Stage5OpeningCompleted;
        /// <summary>프론트/B 읽기: 현재 5번 회차 오프닝 완료 여부. Session은 표시용으로만 읽는다.</summary>
        public bool IsStage5OpeningReady => HasRun && Session.ChapterNumber==5 && !IsStage3OpeningPending && !IsSwitchingScene;
        /// <summary>5번 연출 종료/스킵 담당: 시작 때 받은 runId(단위 없음)로 한 번 요청한다.
        /// 준비 씬의 현재 토큰만 수락하며 중복/로딩/오래된 토큰은 false. 일반 플레이는 최종전 주방으로, 에디터 프리뷰는 독립 이동으로 이어진다.</summary>
        public bool CompleteStage5Opening(int runId)
        {
            if(!IsStage3OpeningPending || Session.ChapterNumber!=5 || Session.RunId!=runId || completingStage3Opening ||
                IsSwitchingScene || Session.LoadingDepth>0 || SceneManager.GetActiveScene().name!="Stage5_Start")return false;
            completingStage3Opening=true;IsStage3OpeningPending=false;
            if (IsEditorCutscenePreview) IsStage5OpeningPending=false;
            try { Stage5OpeningCompleted?.Invoke(); }
            finally { completingStage3Opening=false;skipClockThroughFrame=Time.frameCount;Publish(); }
            if (!IsEditorCutscenePreview) StartCoroutine(LoadSceneRoutine("Stage5_Kitchen", false));
            return true;
        }

        /// <summary>3번 연출 종료/스킵 담당: 시작 때 저장한 RunId(단위 없음)로 요청한다.
        /// 현재 주방 회차에 한 번만 첫 주문 준비를 알리고 입력/시계를 복구한다. 이전 토큰/로딩/중복은 false.</summary>
        public bool CompleteStage3Opening(int runId)
        {
            if(!IsStage3OpeningPending || Session.RunId!=runId || completingStage3Opening || IsSwitchingScene || Session.LoadingDepth>0 ||
                SceneManager.GetActiveScene().name!="Kitchen")return false;
            completingStage3Opening=true;
            try { Stage3OpeningCompleting?.Invoke(); }
            finally { IsStage3OpeningPending=false;completingStage3Opening=false;skipClockThroughFrame=Time.frameCount;Publish(); }
            return true;
        }

        /// <summary>Stage1Entry 전용: 공통 프론트 로더가 없을 때 준비 씬에서 주방으로 이어간다.
        /// 인자 없음. 예약된 본편/공통 준비 씬/로딩 완료에서만 true. 일반 입력 잠금은 유지한다.
        /// 다른 씬/중복/미등록 주방은 false로 현재 씬을 유지하며 주문을 생성하지 않는다.</summary>
        public bool ContinueStage1OpeningToKitchen()
        {
            if ((!IsStage1OpeningPending && !IsStage2OpeningPending && !IsStage3OpeningPending) || !Stage1Mode || IsSwitchingScene || Session.LoadingDepth > 0 ||
                (SceneManager.GetActiveScene().name != "Stage1_Start" && SceneManager.GetActiveScene().name != "Stage2_Start" && SceneManager.GetActiveScene().name != "Stage3_Start") || !CanLoad("Kitchen")) return false;
            StartCoroutine(LoadSceneRoutine("Kitchen", false));
            return true;
        }

        /// <summary>
        /// 프론트 표시 갱신 알림. OnEnable에서 구독 후 즉시 한 번 현재 값을 읽고, OnDisable에서 해제한다.
        /// 시간 표시 때문에 매 프레임도 발생한다. 이 이벤트에서 주문 생성/구매/상태 변경을 반복 호출하지 않는다.
        /// </summary>
        public event Action Changed;
        /// <summary>회차 초기화 알림. B는 주문/조리 데이터를, 프론트는 이전 결과와 선택 표시를 정리한다.</summary>
        public event Action RunReset;
        /// <summary>로딩 완료 후 챕터 타이머 시작 알림. B는 첫 주문을 준비하고 프론트는 영업 화면을 표시한다.</summary>
        public event Action ChapterStarted;
        /// <summary>세 주문 완료 또는 실패 확정 시 한 번 전달되는 결과. B는 미완료 작업을 중단하고 프론트는 정산 화면을 표시한다.</summary>
        public event Action<ChapterResult> ChapterEnded;
        /// <summary>
        /// 주문 정산 성공 알림. 마지막 영수증은 Session.SettledOrders의 마지막 항목에서 읽는다.
        /// 이후 NPC 반응 연출은 프론트/B가 실행하며, 연출 종료 시 TryFinishCustomerReaction()을 호출한다.
        /// </summary>
        public event Action OrderSettled;
        /// <summary>구매 성공한 상품 ID. 잔액/구매 단계 반영 후 발생하며, 실제 장비 효과 적용은 B/프론트 담당이다.</summary>
        public event Action<string> ItemPurchased;

        private readonly System.Collections.Generic.HashSet<UnityEngine.Object> clockHolders = new System.Collections.Generic.HashSet<UnityEngine.Object>();
        /// <summary>기존 이름을 유지한 1·2번 공유 Run/HUD 연결 모드. 실제 단계는 Session.ChapterNumber로 읽는다.</summary>
        public bool Stage1Mode {get;private set;}
        /// <summary>프론트/B 읽기: 실제 A 챕터 번호가 0인 조리·배달 튜토리얼. 화면 표시에만 0을 덧씌우지 않는다.</summary>
        public bool TutorialMode => HasRun && Session.ChapterNumber == 0;
        /// <summary>선택 화면 담당 읽기: 성공 반응을 확인하고 튜토리얼 완료가 수락되면 true다.
        /// Changed를 OnEnable에 구독/OnDisable에 해제하고 구독 직후 현재 값을 읽는다. 재선택으로 지우거나 재화에 반영하지 않는다.</summary>
        public bool TutorialCleared => IsStageCleared(0);
        private int clearedStageMask;
        private const string ClearedStagesKey = "CookAndRun.ClearedStages";
        readonly PlayerProgressStore progressStore=new PlayerProgressStore();
#if UNITY_EDITOR
        bool editorCutscenePreview, editorStagePlay;
        /// <summary>에디터 개별 플레이 메뉴가 Play 진입 후 요청한다. stage=0~5(단위 없음).
        /// 유효한 요청은 즉시 영구 저장을 차단하고 Stage_Select 준비 완료 후 실제 선택 경로를 시작하면 true다.
        /// 전환 중에는 false로 재시도하며 잘못된 번호는 무변경이다. 연출 프리뷰와 달리 본편·배달·엔딩까지 진행한다.
        /// 차단은 Play 종료 때 해제되며 프론트는 Session을 읽고 상태 변경은 기존 Flow 요청을 사용한다.</summary>
        public bool BeginEditorStagePlay(int stage)
        {
            if(stage < 0 || stage > 5)return false;
            editorStagePlay = true;
            return TrySelectStage(stage);
        }

        /// <summary>에디터 미리보기 전용: endingStage=0은 저장 차단만, 1~3·5는 엔딩 예약, 4는 즉시 결산, -1은 1번 오프닝, -2는 튜토리얼 진입, -3은 튜토리얼 완료 후 지도 소개.
        /// 메뉴가 Play 진입 후 호출하며 로딩/중복이면 false로 재시도한다. 테스트용 0원 주문은 메모리에만 반영한다.
        /// 플레이 종료 시 인스턴스와 함께 해제되며 빌드에서는 제공하지 않는다.</summary>
        public bool BeginEditorCutscenePreview(int endingStage)
        {
            editorCutscenePreview=true;
            if(endingStage==0)return true;
            if(IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive)return false;
            if(endingStage==-2)return StartTutorialGame();
            if(endingStage==-3){
                if(!CanLoad("Stage_Select"))return false;
                StageIntroductionPending=true;StartCoroutine(LoadSceneRoutine("Stage_Select",false));return true;
            }
            if(endingStage==-1){
                if(IsStage1OpeningPending || !CanLoad("Stage1_Start"))return false;
                IsStage1OpeningPending=true;StartCoroutine(LoadSceneRoutine("Stage1_Start",false));return true;
            }
            if(endingStage<1 || endingStage>5 || IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive || IsEndingPending)return false;
            var previewRules=new ChapterRules[5];
            for(int i=0;i<previewRules.Length;i++)previewRules[i]=new ChapterRules(i+1,300,0);
            Session=new GameSession(Session.Wallet,Settings.allowNegativeWallet,previewRules,Session.PurchaseLevels,Session.AppliedLevels);
            if(!Session.StartSelectedChapter(endingStage))return false;
            if(endingStage==5) {
                for(int room=1;room<=Stage5DeliveryRace.RoomCount;room++) {
                    if(!Session.TryBeginStudioEncounter(Session.RunId,room) ||
                       !Session.TryResolveStudioEncounter(Session.RunId,room,true) ||
                       !Session.TrySettleStudioOrder(room,new OrderOutcome(Session.RunId,5,"editor-ending-preview-"+room,0)))return false;
                }
            } else if(endingStage==4) {
                for(int order=0;order<3;order++)
                    if(!Session.TrySettleOrder(new OrderOutcome(Session.RunId,4,"editor-result-preview-"+order,0)))return false;
                if(!Session.TryBeginStage4CourierChase(0,0,-100,100) || !Session.TryBindStage4Courier() || !Session.TryFinishEarly())return false;
            } else Session.TrySettleOrder(new OrderOutcome(Session.RunId,endingStage,"editor-ending-preview",0));
            if(endingStage==1)Session.TryFinishEarly();
            IsStage1OpeningPending=IsStage2OpeningPending=IsStage3OpeningPending=IsStage5OpeningPending=false;
            Stage1Mode=true;HasRun=true;clockHolders.Clear();
            Phase=OrderPhase.AwaitingOrder;ActiveOrderId=null;
            IsStage1EndingPending=endingStage==1;IsStage2EndingPending=endingStage==2;
            IsStage3EndingPending=endingStage==3;IsGenericEndingPending=endingStage==4 || endingStage==5;IsStageClearPending=false;
            skipClockThroughFrame=Time.frameCount;Publish();
            return true;
        }
#endif
        /// <summary>프론트 읽기: 에디터 메뉴의 독립 연출 프리뷰 여부. 구독 없이 읽으며 빌드에서는 항상 false다.</summary>
        public bool IsEditorCutscenePreview {
            get {
#if UNITY_EDITOR
                return editorCutscenePreview;
#else
                return false;
#endif
            }
        }
        void SaveProgress() {
#if UNITY_EDITOR
            if(editorCutscenePreview || editorStagePlay)return;
#endif
            if(Session!=null && !IsDeliveryPractice)progressStore.Save(Session.Wallet,clearedStageMask,Session.PurchaseLevels,Session.AppliedLevels,PlayerName); }
        /// <summary>프론트 읽기: 전용 배달 연습 회차 여부. 연습 정산/클리어는 영구 저장하지 않는다. 종료는 ReturnToStageSelection을 요청한다.</summary>
        public bool IsDeliveryPractice {get;private set;}
        GameSession beforePractice;
        void RestoreDeliveryPractice()
        {
            if(!IsDeliveryPractice)return;
            Session=beforePractice;beforePractice=null;IsDeliveryPractice=false;
            HasRun=false;Stage1Mode=false;clockHolders.Clear();
        }
        GameSession FreshSession(ChapterRules[] rules, bool studioPractice = false)
        {
            var gameplayRules = rules.Select(rule =>
            {
                bool standardDelivery = rule.ChapterNumber is >= 1 and <= 3;
                bool relaxedDelivery = rule.ChapterNumber is >= 1 and <= 4;
                return new ChapterRules(rule.ChapterNumber, standardDelivery ? 180 : rule.DurationSeconds,
                    rule.RevenueTarget, rule.MinimumAccuracyPercent, relaxedDelivery ? 3 : rule.CompletedOrderTarget,
                    studioPractice || IsDeliveryPractice || rule.ChapterNumber == 0 ? 0 : 4000,
                    relaxedDelivery ? 2 : rule.RequiredAccurateOrders);
            }).ToArray();
            return new GameSession(Session.Wallet, Settings.allowNegativeWallet, gameplayRules, Session.PurchaseLevels, Session.AppliedLevels);
        }
        /// <summary>선택 프론트가 단계 번호(단위 없음)로 진입 가능 여부를 읽는다. 구현된 0~5번은 클리어 기록과 관계없이 true다.
        /// 범위 오류는 false. StageClearsChanged를 활성화 때 구독하고 비활성화 때 해제한 뒤 새 화면에서는 즉시 읽는다.</summary>
        public bool IsStageUnlocked(int stageNumber) => stageNumber >= 0 && stageNumber <= 5;
        /// <summary>선택 화면 담당: OnEnable 구독/OnDisable 해제. 실제 성공으로 클리어 기록이 추가되면 호출한다.
        /// 새 화면은 이벤트 재실행 대신 IsStageCleared(0~5)를 즉시 읽는다. 재화/시간/해금은 변경하지 않는다.</summary>
        public event Action StageClearsChanged;
        /// <summary>선택 표시 담당이 단계 번호(0~5, 단위 없음)로 조회한다. 기록된 클리어면 true,
        /// 미클리어/범위 오류는 false다. 표시용이며 클리어한 단계의 재선택을 차단하지 않는다.</summary>
        public bool IsStageCleared(int stageNumber) => stageNumber >= 0 && stageNumber <= 5 && (clearedStageMask & (1 << stageNumber)) != 0;
        private void RecordStageClear(int stageNumber)
        {
#if UNITY_EDITOR
            if(editorCutscenePreview || editorStagePlay)return;
#endif
            if(IsDeliveryPractice)return;
            if (stageNumber < 0 || stageNumber > 5 || IsStageCleared(stageNumber)) return;
            clearedStageMask |= 1 << stageNumber;
            PlayerPrefs.SetInt(ClearedStagesKey, clearedStageMask);
            SaveProgress();
            StageClearsChanged?.Invoke();
        }
        /// <summary>선택 화면 프론트가 읽는 튜토리얼 성공 후 소개 대기 여부. 성공 완료에서만 true가 된다.
        /// Changed를 OnEnable 구독/OnDisable 해제하고 화면을 열 때 즉시 읽는다. 시간/재화는 변경하지 않는다.</summary>
        public bool StageIntroductionPending { get; private set; }
        /// <summary>선택 화면 소개의 마지막 계속하기 담당 호출. Stage_Select 전환 완료 후 대기 중이면 한 번 true.
        /// 중복/다른 씬/전환 중은 false. 소개만 확인하며 스테이지 시작·해금·재화 저장을 수행하지 않는다.</summary>
        public bool ConfirmStageIntroduction()
        {
            if(!StageIntroductionPending || IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive ||
                SceneManager.GetActiveScene().name!="Stage_Select")return false;
            StageIntroductionPending=false;Publish();return true;
        }
        private bool tutorialSucceeded, tutorialDeliveryReported;
        private int publishedStage1Orders;
        /// <summary>표시 전용: 모달 UI 또는 1번 시작/엔딩 연출이 영업 시계를 보류했는지 여부.
        /// 모달 조회는 입력을 유지하고 시작 연출은 CanAcceptActions로 차단한다. 이 값 자체는 timeScale을 변경하지 않는다.</summary>
        public bool IsClockSuspended => clockHolders.Count>0 || (Stage5Mode && IsStage5OpeningPending) || IsEndingPending || IsStage1OpeningPending || IsStage2OpeningPending || IsStage3OpeningPending || (TutorialMode && !TutorialBriefingConfirmed);
        private int skipClockThroughFrame = -1;
        private int studioClockFrame = -1;
        private int consumedPauseShortcutFrame = -1;
        private bool ownsSettings;
        private bool pausedBeforeSystemMenu;
        /// <summary>전체 화면 프론트가 읽는 ESC 메뉴 열림 여부. 화면 재연결 때 현재 값을 즉시 읽는다.</summary>
        public bool IsSystemMenuOpen { get; private set; }
        /// <summary>다른 입력 담당이 읽는 이번 프레임 ESC 소비 여부. 중복 창 닫기/정지를 방지한다.</summary>
        public bool PauseShortcutConsumedThisFrame => consumedPauseShortcutFrame == Time.frameCount;
        /// <summary>프론트 표시용 단계 상태. 변경은 ObserveTutorialGuide 요청으로만 진행한다.</summary>
        public TutorialGuideState TutorialGuide { get; } = new TutorialGuideState();
        /// <summary>튜토리얼 프론트가 재연결 시 읽는 게임 소개 확인 여부. 새 회차에서만 초기화한다.</summary>
        public bool TutorialBriefingConfirmed { get; private set; }
        /// <summary>튜토리얼 오프닝 종료 담당 호출. 인자 없음. 현재 0번 주방 설명 확인을 한 번 수락하면 true.
        /// 잘못된 화면/중복/전환 중은 false. 기존 로딩 잠금이 남아 있으면 시계는 계속 멈추며 UI가 직접 시간을 더하지 않는다.</summary>
        public bool ConfirmTutorialBriefing()
        {
            if(!TutorialMode || TutorialBriefingConfirmed || IsSwitchingScene || SceneManager.GetActiveScene().name!="Kitchen")return false;
            TutorialBriefingConfirmed=true;skipClockThroughFrame=Time.frameCount;Publish();return true;
        }
        /// <summary>전역 ESC 표시 담당 호출. true는 열기, false는 닫기. 로딩 중 열기는 거절한다.
        /// 현재 재화/음식은 유지하며 기존 정지 여부를 보존한다. Changed는 OnEnable 구독/OnDisable 해제 후
        /// IsSystemMenuOpen/Session을 즉시 읽는다. 프론트가 별도로 Time.timeScale을 변경하지 않는다.</summary>
        public bool SetSystemMenuOpen(bool open)
        {
            if (open == IsSystemMenuOpen) return true;
            if (open && (IsStage2OpeningPending || IsStage3OpeningPending || IsEndingPending || IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive)) return false;
            if (open) pausedBeforeSystemMenu = Session.IsPaused;
            IsSystemMenuOpen = open;
            if (HasRun && Session.State == SessionState.Playing) Session.SetPaused(open || pausedBeforeSystemMenu);
            skipClockThroughFrame = Time.frameCount;
            Publish(); return true;
        }
        /// <summary>조리/B와 안내가 재연결 때 읽는 패티·튀김 설명 확인 여부. 직접 상태/재고를 바꾸지 않는다.</summary>
        public bool TutorialPattyLessonRead { get; private set; }
        /// <summary>조리/B와 안내가 재연결 때 읽는 감자튀김 설명 확인 여부. 새 튜토리얼에서 초기화하며 직접 변경하지 않는다.</summary>
        public bool TutorialFriesLessonRead { get; private set; }
        /// <summary>조리/B가 첫 과열 대사를 넘겼는지 읽는다. 새 튜토리얼 회차에서 초기화한다.</summary>
        public bool TutorialBurnExplained { get; private set; }
        /// <summary>안내 담당이 탄 첫 패티 대사에서 Space를 누르면 호출한다. 인자 없음.
        /// 조작 가능한 튜토리얼 주방 패티 단계에서 한 번 true, 중복·다른 단계는 false. 음식은 변경하지 않는다.</summary>
        public bool ConfirmTutorialBurn()
        {
            if (!TutorialMode || !CanAcceptActions || TutorialBurnExplained ||
                SceneManager.GetActiveScene().name != "Kitchen" || TutorialGuide.Step != TutorialGuideStep.CookPatty)
                return false;
            TutorialBurnExplained = true;
            Publish();
            return true;
        }
        bool pendingPattySkip,pendingFriesSkip;
        /// <summary>조리 설명의 S 입력 담당 호출. fries=true는 재시도 감자튀김, false는 패티.
        /// 조작 가능한 해당 0번 조리 단계에서 한 번만 true다. 중복/정지/로딩/다른 단계는 false.
        /// B는 ConsumeTutorialCookingSkip으로 요청을 한 번 소비해 진행 중 슬롯의 대기만 건너뛰며 회수/지급은 기존 상호작용을 사용한다.</summary>
        public bool ConfirmTutorialCookingLesson(bool fries)
        {
            if(!TutorialMode || !CanAcceptActions || SceneManager.GetActiveScene().name!="Kitchen" ||
                TutorialGuide.Step!=(fries?TutorialGuideStep.RetryFries:TutorialGuideStep.CookPatty) ||
                (fries?TutorialFriesLessonRead:TutorialPattyLessonRead))return false;
            if(fries){TutorialFriesLessonRead=true;pendingFriesSkip=true;}else{TutorialPattyLessonRead=true;pendingPattySkip=true;}
            Publish();return true;
        }

        /// <summary>조리 시간 소유자 B가 Cooking 슬롯의 Tick 직전에 호출. fries=true는 튀김, false는 패티.
        /// 수락된 S 요청을 한 번만 소비하면 true. 요청 없음/로딩/정지/다른 단계는 false다.
        /// true일 때 해당 슬롯만 완성 시점까지 진행한다. 음식 회수·지급은 기존 F 상호작용을 유지한다.</summary>
        public bool ConsumeTutorialCookingSkip(bool fries)
        {
            if(!TutorialMode || !CanAcceptActions || TutorialGuide.Step!=(fries?TutorialGuideStep.RetryFries:TutorialGuideStep.CookPatty))return false;
            bool pending=fries?pendingFriesSkip:pendingPattySkip;
            if(fries)pendingFriesSkip=false;else pendingPattySkip=false;
            return pending;
        }

        /// <summary>튜토리얼 프론트가 실제 이동 거리(월드 단위)·음식 수량(개)을 관측한 뒤 호출한다.
        /// true는 안내 한 단계 진행. 튜토리얼 외/정지/로딩/부족한 행동이면 false이며 게임 상태를 소비하지 않는다.</summary>
        public bool ObserveTutorialGuide(TutorialGuideObservation observation)
        {
            bool ownedPacking = observation.ownedPackingOverlay && Session.LoadingDepth == 1 && !Session.IsPaused && !IsSwitchingScene && !IsSystemMenuOpen;
            if (!TutorialMode || (!CanAcceptActions && !ownedPacking) || !TutorialGuide.Observe(observation)) return false;
            Publish(); return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearStatic() { Instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            EnsureExists();
        }

        /// <summary>
        /// 관리자 참조를 얻는다. 없을 때만 작동용 오브젝트를 생성하며 화면은 만들지 않는다.
        /// 런타임에 생성되므로 프론트는 Inspector 드래그 연결 대신 이 함수로 참조를 얻는다.
        /// </summary>
        public static GameFlowController EnsureExists()
        {
            if (Instance != null) return Instance;
            return new GameObject("GameFlow (Backend A)").AddComponent<GameFlowController>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Settings = Resources.Load<ProgressionSettings>("ProgressionSettings");
            if (Settings == null)
            {
                Settings = ScriptableObject.CreateInstance<ProgressionSettings>();
                ownsSettings = true;
            }
            var saved=progressStore.Load(Settings.initialWallet,PlayerPrefs.GetInt(ClearedStagesKey,0));
            PlayerName = ValidatePlayerName(saved.PlayerName) ?? DefaultPlayerName;
            if (saved.HasLevelCorrections) progressStore.Save(saved.Wallet, saved.ClearedStages, saved.Purchases, saved.AppliedLevels, PlayerName);
            clearedStageMask=saved.ClearedStages;
            Session=new GameSession(Settings.allowNegativeWallet?saved.Wallet:Math.Max(0,saved.Wallet),Settings.allowNegativeWallet,Settings.BuildRules(),saved.Purchases,saved.AppliedLevels);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Time.timeScale = 1f;
            Instance = null;
            if (ownsSettings) Destroy(Settings);
        }

        /// <summary>표시/복귀 담당이 읽는 이번 실행의 시작 메뉴. MainPlay와 기존 메뉴의 경로를 섞지 않는다.</summary>
        public string MenuSceneName { get; private set; } = "MainMenuScene";

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (IsDeliveryPractice && scene.name != ResultDeliveryScene()) RestoreDeliveryPractice();
            if (scene.name == "Store" && !HasRun && Session.State == SessionState.Ready)
                StartCoroutine(PrepareDirectStore());
            // Kitchen을 에디터에서 직접 실행해도 동일한 CH 1 초기화 경로를 사용한다.
            if (scene.name == "Kitchen" && !IsSwitchingScene && !HasRun)
            {
                // Awake에서 등록된 페이드 로딩 토큰을 ResetRun으로 지우지 않는다.
                HasRun = true;
                Phase = OrderPhase.AwaitingOrder;
                ActiveOrderId = null;
                RunReset?.Invoke();
                Publish();
                StartCoroutine(StartWhenReady());
            }
            else if ((scene.name == "MainMenuScene" || scene.name == "MainPlay") && !IsSwitchingScene)
            {
                MenuSceneName=scene.name;
                // 진행 중 MainPlay를 다시 열면 현재 단계/시계를 보존하고 메뉴 동안 일시정지한다.
                if (HasRun) { SetPaused(true); return; }
                HasRun = false;
                IsStageClearPending=false;IsStage1EndingPending=false;IsStage2EndingPending=false;IsStage3EndingPending=false;IsGenericEndingPending=false;Stage1Mode=false;clockHolders.Clear();
                Session=FreshSession(Settings.BuildRules());
                Phase = OrderPhase.AwaitingOrder;
                ActiveOrderId = null;
                RunReset?.Invoke();
                Publish();
            }
        }

        /// <summary>Practice 씬의 시작 컴포넌트가 준비 완료 후 한 번 호출한다. 인자는 없으며,
        /// 공원 배달 연습 회차를 준비하고 전환을 시작하면 true다. 중복 호출, 다른 씬, 로딩 중이거나 대상 씬이 없으면 false로 유지한다.
        /// 연습 회차의 보상과 클리어 기록은 영구 저장하지 않는다.</summary>
        public bool TryStartStage4DeliveryPractice()
        {
            const string deliveryScene = "Stage4_Delivery";
            if (SceneManager.GetActiveScene().name != "Practice" || HasRun || IsDeliveryPractice ||
                IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive || Session.LoadingDepth > 0 ||
                !CanLoad(deliveryScene)) return false;

            beforePractice = Session;
            IsDeliveryPractice = true;
            ResetRun(4);
            StartPreparedChapter();
            StartCoroutine(LoadSceneRoutine(deliveryScene, false));
            return true;
        }

        private void Update()
        {
            if (GameplayLoadingBridge.IsKitchenScene(SceneManager.GetActiveScene().name) && HasRun && Session.State == SessionState.Playing && Session.LoadingDepth==0 && !IsSwitchingScene && (!Stage1Mode || !IsClockSuspended || Session.IsPaused) &&
                consumedPauseShortcutFrame != Time.frameCount && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                SetPaused(!Session.IsPaused);
        }

        /// <summary>UI가 Update에서 ESC로 창을 닫을 때 먼저 호출한다. 같은 프레임의 일시정지 토글만
        /// 소비하며 영업 시간은 정지하지 않는다. 이 관리자는 UI보다 뒤에 Update한다.</summary>
        public void ConsumePauseShortcut() {consumedPauseShortcutFrame=Time.frameCount;}

        private void LateUpdate()
        {
            if (!HasRun) return;
            if (Session.StudioRace != null)
            {
                AdvanceStudioClock();
                Publish();
                return;
            }
            bool wasPlaying = Session.State == SessionState.Playing;
            // 재개/로딩 완료 프레임의 delta에 정지 구간이 섞이는 것을 막는다.
            double delta = Time.frameCount <= skipClockThroughFrame ? 0d : Time.unscaledDeltaTime;
            clockHolders.RemoveWhere(owner=>owner==null);
            Session.AdvanceTime(IsClockSuspended ? 0 : delta);
            if (wasPlaying && Session.State == SessionState.Result)
            {
                // 시간 종료로 성공한 2번도 결과 표시/해금 전에 같은 엔딩을 거친다.
                if(Session.ChapterNumber==2 && Session.LastResult!=null && Session.LastResult.Passed)
                { IsStage2EndingPending=true;Publish();return; }
                if(Session.ChapterNumber==3 && Session.LastResult!=null && Session.LastResult.Passed)
                { IsStage3EndingPending=true;Publish();return; }
                if(Session.ChapterNumber==4 && !IsDeliveryPractice && Session.LastResult?.Passed==true)
                { IsGenericEndingPending=true;Publish();return; }
                if (Session.LastResult?.Passed == true)
                {
                    if (Session.ChapterNumber == 4) IsStageClearPending = true;
                    else RecordStageClear(Session.LastResult.ChapterNumber);
                }
                ActiveOrderId = null; // 미완료 주문은 정산하지 않는다.
                Phase = OrderPhase.AwaitingOrder;
                ApplyTimeScale();
                ChapterEnded?.Invoke(Session.LastResult); // B는 조리/입력/진행 중 주문을 정리한다.
            }
            Publish();
        }

        private void ApplyTimeScale()
        {
            // 조리에서 Time.deltaTime/WaitForSeconds를 사용하면 일시정지와 함께 멈춘다.
            bool finalSchoolDelivery=Stage2ResultPresentationPending || IsStage2EndingPending && Stage2DeliveryPresentationHeld;
            Time.timeScale = !IsStage2OpeningPending && !IsStage3OpeningPending && (!IsEndingPending || finalSchoolDelivery) && !IsSystemMenuOpen && (!HasRun || ((Session.State == SessionState.Playing || finalSchoolDelivery) &&
                !Session.IsPaused && Session.LoadingDepth == 0 && !IsSwitchingScene)) ? 1f : 0f;
        }

        private void Publish() { ApplyTimeScale(); Changed?.Invoke(); }

        private void ResetRun(int chapter = 1)
        {
            IsStage1OpeningPending = false;
            IsStage2OpeningPending = false; IsStage3OpeningPending = false;
            Session=FreshSession(Settings.BuildRules());
            Session.PrepareSelectedChapter(chapter);
            IsStageClearPending=false;IsStage1EndingPending=false;IsStage2EndingPending=false;IsStage3EndingPending=false;IsGenericEndingPending=false;Stage1Mode=chapter==4;clockHolders.Clear();
            publishedStage1Orders = 0;
            HasRun = true;
            ActiveOrderId = null;
            Phase = OrderPhase.AwaitingOrder;
            skipClockThroughFrame = Time.frameCount;
            RunReset?.Invoke();
            Publish();
        }

        /// <summary>
        /// 프론트의 게임 시작/CH 1 재시작 버튼에서 호출한다. 저장 재화/구매는 유지하고 회차/주문을 초기화한 뒤 Kitchen을 로드한다.
        /// Kitchen은 Scene List에 등록되어 있어야 한다. 로딩이 끝나면 타이머가 자동 시작된다.
        /// </summary>
        public void StartNewGame()
        {
            if (IsSwitchingScene) return;
            if (!CanLoad("Kitchen")) return;
            ResetRun();
            StartCoroutine(LoadSceneRoutine("Kitchen", true));
        }

        /// <summary>시작 메뉴 표시 담당이 열릴 때 읽는 이어하기 가능 여부. 인자·단위 없음.
        /// 실행 중 회차 또는 저장 프로필/기존 클리어 기록이 있으면 true. 조회는 저장을 변경하지 않는다.</summary>
        public bool CanContinueGame => HasRun || PlayerPrefs.HasKey(PlayerProgressStore.DefaultKey) ||
            PlayerPrefs.GetInt(ClearedStagesKey, 0) != 0;

        internal const string DefaultPlayerName = "버거 셰프";
        internal const int PlayerNameLimit = 16;
        /// <summary>대사 표시 담당이 대사를 열 때 읽는 주인공 이름. 구형 저장이나 직접 실행은 기본 이름을 사용한다. 구독은 필요 없다.</summary>
        public string PlayerName { get; private set; } = DefaultPlayerName;

        static string ValidatePlayerName(string value)
        {
            value = value?.Trim();
            if (string.IsNullOrEmpty(value) || value.Length > PlayerNameLimit) return null;
            foreach (char character in value)
                if (char.IsControl(character)) return null;
            return value;
        }

        /// <summary>기존 이름 입력이 없는 호출 담당. 기본 이름으로 처음부터 시작하고 전환 실패 시 false를 반환한다.</summary>
        public bool StartFreshTutorial() => StartFreshTutorial(DefaultPlayerName);

        /// <summary>시작 메뉴의 이름 확인에서 호출한다. name은 앞뒤 공백을 뺀 1~16자다. 이름과 초기 진행을 저장하고 튜토리얼을 시작한다.
        /// 잘못된 이름/전환 중/씬 누락은 false로 무변경이며 true일 때만 프론트/B가 이전 음식·Run을 정리한다.</summary>
        public bool StartFreshTutorial(string name)
        {
            string validatedName = ValidatePlayerName(name);
            if (validatedName == null) return false;
            if (IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive || !CanLoad("Stage1_Start")) return false;
            PlayerName = validatedName;
            HasRun = false;
            StageIntroductionPending = false;
            clearedStageMask = 0;
            PlayerPrefs.DeleteKey(ClearedStagesKey);
            Session = new GameSession(Settings.initialWallet, Settings.allowNegativeWallet, Settings.BuildRules());
            SaveProgress();
            StageClearsChanged?.Invoke();
            return StartTutorialGame();
        }

        /// <summary>시작 메뉴 이어하기 버튼에서 호출. 인자 없음. 실행 중 회차는 주방에서 재개한다.
        /// 재실행 후에는 저장 재화·구매·해금으로 선택 화면을 연다. 튜토리얼 미완료면 튜토리얼부터 재시작한다.
        /// 위치/조리 중 상태는 영구 저장하지 않는다. 저장 없음/전환 중/씬 누락은 false로 현재 메뉴 유지.</summary>
        public bool ContinueSavedGame()
        {
            if (!CanContinueGame || IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive) return false;
            if (HasRun) return ResumeMainPlay();
            return TutorialCleared ? ReturnToStageSelection() : StartTutorialGame(true);
        }

        /// <summary>MainPlay 새 게임 담당이 호출. 실제 0번·제한 미설정 세션으로 시작 씬을 로드한다.
        /// preserveWallet는 종전 연결 호환 인자다. 이제 새 튜토리얼/재선택 모두 저장 재화(원)와 구매를 보존한다.
        /// 진행 중이면 false로 보존하며 재개는 ResumeMainPlay를 사용한다. 본편 수익/완료 기록은 시작하지 않는다.</summary>
        public bool StartTutorialGame(bool preserveWallet = false)
        {
            if (HasRun || IsSwitchingScene || !CanLoad("Stage1_Start")) return false;
            IsStage1OpeningPending = false;
            IsStage2OpeningPending = false; IsStage3OpeningPending = false;
            Session = FreshSession(new[] { new ChapterRules(0, 0, 0) });
            TutorialGuide.Reset(); TutorialBurnExplained=false; TutorialBriefingConfirmed=false; TutorialPattyLessonRead=TutorialFriesLessonRead=false; pendingPattySkip=pendingFriesSkip=false;
            IsStageClearPending = false; IsStage1EndingPending = false; IsStage2EndingPending = false; IsStage3EndingPending = false; IsGenericEndingPending = false; Stage1Mode = false; tutorialSucceeded = false; tutorialDeliveryReported = false; clockHolders.Clear();
            HasRun = true; Phase = OrderPhase.AwaitingOrder; ActiveOrderId = null;
            RunReset?.Invoke(); Session.StartChapter(); skipClockThroughFrame = Time.frameCount;
            StartCoroutine(LoadSceneRoutine("Stage1_Start", false));
            return true;
        }

        /// <summary>프론트/B: 튜토리얼 성공 확인 또는 플레이 중 선택 화면 복귀 버튼에서 호출한다.
        /// 인자 없음. true면 Stage_Select 로딩 시작, 전환 중/씬 누락이면 false로 현재 화면을 유지한다.
        /// 선택 중 영업 시간은 흐르지 않고 현재 재화는 보존한다. Changed는 OnEnable 구독/OnDisable 해제 후
        /// HasRun/Session을 즉시 읽는다. 프론트에서 시간/재화를 추가 초기화하지 않는다.</summary>
        public bool ReturnToStageSelection()
        {
            if (IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive || !CanLoad("Stage_Select")) return false;
            RestoreDeliveryPractice();
            IsStage1OpeningPending = false;
            IsStage2OpeningPending = false; IsStage3OpeningPending = false;
            HasRun = false;
            IsStageClearPending = false; IsStage1EndingPending = false; IsStage2EndingPending = false; IsStage3EndingPending = false; IsGenericEndingPending = false; Stage1Mode = false;
            clockHolders.Clear();
            ActiveOrderId = null;
            Phase = OrderPhase.AwaitingOrder;
            Session.SetPaused(false);
            RunReset?.Invoke();
            Publish();
            StartCoroutine(LoadSceneRoutine("Stage_Select", false));
            return true;
        }

        /// <summary>프론트 상점 버튼 요청. Stage_Select에서만 Store로 이동한다. 소개/영업/정지/전환 중은 false다.
        /// 보유금과 구매는 보존하고 상점 상태만 준비한다. UI가 별도로 Session이나 저장값을 수정하지 않는다.</summary>
        public bool OpenStore()
        {
            if (HasRun || IsSystemMenuOpen || StageIntroductionPending || IsSwitchingScene || Session.LoadingDepth > 0 ||
                GameplayLoadingBridge.IsTransitionActive || SceneManager.GetActiveScene().name != "Stage_Select" || !CanLoad("Store")) return false;
            Session = FreshSession(Settings.BuildRules());
            if (!Session.TryOpenShop()) return false;
            Publish();
            StartCoroutine(LoadSceneRoutine("Store", false));
            return true;
        }
        IEnumerator PrepareDirectStore()
        {
            // Store를 에디터에서 직접 열어도 기존 로딩 토큰을 버리지 않고 완료를 기다린다.
            while (SceneManager.GetActiveScene().name == "Store" && (IsSwitchingScene || Session.LoadingDepth > 0)) yield return null;
            if (SceneManager.GetActiveScene().name == "Store" && !HasRun && Session.TryOpenShop()) Publish();
        }

        /// <summary>프론트: Stage_Select의 0~5번 버튼이 번호(정수, 단위 없음)를 전달한다.
        /// 클리어 기록과 관계없이 0~5번을 선택한다. 0은 튜토리얼, 1~4는 기존 오프닝과 전용 배달, 5는 최종전 오프닝과 전용 주방으로 연결한다.
        /// true면 로딩 시작, 잠금/소개 대기/범위 오류/다른 화면/전환 중/씬 누락이면 false이며 현재 상태를 유지한다.
        /// 스테이지 1의 시간/주문 시작은 기존 Stage1Entry가 처리하므로 버튼에서 중복 시작하지 않는다.</summary>
        public bool TrySelectStage(int stageNumber)
        {
            if (!IsStageUnlocked(stageNumber) || StageIntroductionPending || IsSwitchingScene ||
                GameplayLoadingBridge.IsTransitionActive || SceneManager.GetActiveScene().name != "Stage_Select") return false;
            if (stageNumber == 0) return StartTutorialGame(true);
            if (stageNumber == 2) return StartStage2Opening();
            if (stageNumber >= 3) return StartStage3Opening(stageNumber);
            string sceneName = "Stage" + stageNumber + "_Start";
            if (!CanLoad(sceneName)) return false;
            IsStage1OpeningPending = stageNumber == 1;
            StartCoroutine(LoadSceneRoutine(sceneName, false));
            return true;
        }

        /// <summary>공통 로더 없이 Stage4_Start에 도착했을 때 자동 진입 담당이 한 번 호출한다.
        /// 인자 없음. 선택 화면에서 준비한 4번 회차·구매 정보를 유지하며 Kitchen에서 오프닝을 재생한다. 주문과 시계는 오프닝 완료 후 시작한다.
        /// 에디터에서 준비 씬을 직접 실행한 경우에만 4번 회차를 새로 준비한다.
        /// true면 전환 시작. 다른 씬/다른 회차/이미 시작/로딩/중복 요청은 false이며 상태를 바꾸지 않는다.</summary>
        public bool ContinueStage4StartToKitchen()
        {
            if (SceneManager.GetActiveScene().name != "Stage4_Start" || IsSwitchingScene || Session.LoadingDepth > 0 ||
                GameplayLoadingBridge.IsTransitionActive || !CanLoad("Kitchen")) return false;
            if (!HasRun) return StartStage3Opening(4);
            if (!IsStage3OpeningPending || Session.ChapterNumber != 4 || Session.State != SessionState.Playing) return false;
            StartCoroutine(LoadSceneRoutine("Kitchen", false));
            return true;
        }

        /// <summary>MainPlay의 계속 시작 담당: 진행 회차가 있을 때 주방을 다시 연다. 단계/음식/시계를 초기화하지 않는다.
        /// 로딩/진행 없음이면 false. 메뉴 재호출 시의 일시정지만 해제한다.</summary>
        public bool ResumeMainPlay()
        {
            if (!HasRun || IsSwitchingScene || (Session.State != SessionState.Playing && Session.State != SessionState.Result) || !CanLoad("Kitchen")) return false;
            SetPaused(false);
            StartCoroutine(LoadSceneRoutine(KitchenSceneName, false));return true;
        }

        /// <summary>B의 실제 전달 확정 직후 호출. 현재 0번 회차 토큰과 성공 판정을 전달하며 보상/본편 완료 건수는 가산하지 않는다.
        /// 결과·NPC 반응 중에도 A 시계는 진행한다. 잘못된 회차/중복 결과는 false다.</summary>
        public bool ReportTutorialDelivery(int token, bool success)
        {
            if (!TutorialMode || !CanAcceptActions || token != Session.RunId || tutorialDeliveryReported) return false;
            tutorialDeliveryReported = true; tutorialSucceeded = success; Phase = OrderPhase.CustomerReaction; Publish(); return true;
        }

        /// <summary>0번 B가 확인한 실패를 재시도할 때 현재 회차 token으로 호출한다. deliveryOnly는 실제 음식 일치와
        /// 봉투 체크포인트를 검증한 Stage1Run만 true로 전달한다. true면 조리/포장 안내를 유지하고 배달부터 재개한다.
        /// 시간/재화/회차는 유지한다. 성공/중복/오래된 토큰은 false이며 프론트가 별도로 음식/보상을 지급하지 않는다.</summary>
        public bool PrepareTutorialRetry(int token, bool deliveryOnly = false)
        {
            if(!TutorialMode || !CanAcceptActions || token!=Session.RunId || !tutorialDeliveryReported || tutorialSucceeded || Phase!=OrderPhase.AwaitingOrder)return false;
            tutorialDeliveryReported=false;
            if(deliveryOnly)TutorialGuide.RestartDelivery();
            else
            {
                TutorialGuide.RestartCooking();
                TutorialFriesLessonRead = pendingFriesSkip = false;
            }
            Publish();return true;
        }

        /// <summary>B가 성공 결과의 NPC 반응·확인을 마친 뒤 계속 버튼에서 호출한다.
        /// token은 현재 회차 ID, target은 기존 연결 호환용 본편 목표(원)다. 성공/반응 종료를 검증하고
        /// true이면 선택 화면을 연다. 실패/중복은 false이며 본편 세션은 스테이지 1 선택 때 시작한다.</summary>
        public bool CompleteTutorialStage(int token, long target)
        {
            if (!TutorialMode || !CanAcceptActions || token != Session.RunId || !tutorialSucceeded || Phase != OrderPhase.AwaitingOrder || target<0) return false;
            if (!ReturnToStageSelection()) return false;
            tutorialSucceeded = false;
            StageIntroductionPending = true;
            RecordStageClear(0);
            Publish();
            return true;
        }

        /// <summary>
        /// 준비된 챕터를 시작한다. 일반 시작/다음 챕터 흐름에서는 관리자가 자동 호출하므로 UI의 중복 호출은 불필요하다.
        /// false이면 아직 로딩 중이거나 시작 가능한 상태가 아니다. 프론트가 타이머를 별도로 시작하지 않는다.
        /// </summary>
        public bool StartPreparedChapter()
        {
            if (!HasRun || IsSwitchingScene || Session.LoadingDepth > 0 || !Session.StartChapter()) return false;
            Phase = OrderPhase.AwaitingOrder;
            ActiveOrderId = null;
            skipClockThroughFrame = Time.frameCount;
            Publish();
            ChapterStarted?.Invoke();
            return true;
        }

        private IEnumerator StartWhenReady()
        {
            int runId = Session.RunId;
            // sceneLoaded는 다른 오브젝트의 Start보다 먼저 발생할 수 있다.
            yield return null;
            while (Session.RunId == runId && Session.LoadingDepth > 0) yield return null;
            if (!HasRun || Session.RunId != runId || IsSwitchingScene) yield break;
            StartPreparedChapter();
        }

        /// <summary>
        /// 프론트 일시정지 버튼은 true, 계속하기 버튼은 false를 전달한다. Esc 처리도 기존대로 유지된다.
        /// 화면은 만들지 않으므로 프론트가 Session.IsPaused를 읽어 패널을 표시/숨김 처리한다.
        /// 정지 중 UI 연출은 unscaled time을 사용한다. 상점/결과/엔딩에서는 무시된다.
        /// </summary>
        public void SetPaused(bool paused)
        {
            if (!HasRun || IsEndingPending || Session.State != SessionState.Playing) return;
            Session.SetPaused(paused);
            skipClockThroughFrame = Time.frameCount;
            Publish();
        }

        /// <summary>
        /// 프론트의 페이드/비동기 준비가 시작될 때 호출하고 반환된 회차 토큰을 저장한다.
        /// 완료/취소 시 finally 또는 OnDisable에서 EndLoading(token)을 반드시 한 번 호출한다.
        /// 중첩 로딩이 모두 끝나야 재개되며 NPC 반응 연출에는 이 함수를 사용하지 않는다.
        /// </summary>
        public int BeginLoading() { Session.BeginLoading(); Publish(); return Session.RunId; }
        /// <summary>BeginLoading에서 보관한 토큰으로 완료 통보. 이전 회차의 늦은 콜백은 현재 로딩을 해제하지 않는다.</summary>
        public void EndLoading(int runId)
        {
            if (Session.RunId == runId) EndLoading();
        }
        /// <summary>관리자 내부의 동일 회차 로딩 종료용. 프론트/B의 비동기 작업은 토큰 인자를 받는 버전을 사용한다.</summary>
        public void EndLoading()
        {
            Session.EndLoading();
            skipClockThroughFrame = Time.frameCount;
            Publish();
        }

        /// <summary>
        /// B가 새 주문을 확정할 때 호출한다. ID는 챕터 안에서 유일해야 하며 회차/챕터 번호도 이 시점에 보관한다.
        /// true일 때만 주문을 제시하고 조리를 시작한다. false이면 정지/로딩/종료/중복/기존 주문 진행 여부를 확인한다.
        /// </summary>
        public bool TryBeginOrder(string orderId)
        {
            if (!CanAcceptActions || Phase != OrderPhase.AwaitingOrder || string.IsNullOrWhiteSpace(orderId)) return false;
            foreach (var settled in Session.SettledOrders)
                if (settled.Outcome.OrderId == orderId) return false;
            ActiveOrderId = orderId;
            Phase = OrderPhase.Cooking;
            Publish();
            return true;
        }

        /// <summary>B가 조리·포장 완료 후 호출. true일 때 배달 이동을 시작하고, false이면 이동/연출을 진행하지 않는다.</summary>
        public bool TryBeginDelivery()
        {
            if (!CanAcceptActions || Phase != OrderPhase.Cooking) return false;
            Phase = OrderPhase.Delivery;
            Publish();
            return true;
        }

        /// <summary>
        /// B가 전달과 필요한 결제 판정을 모두 끝낸 프레임의 Update/입력 콜백에서 한 번 호출한다.
        /// true이면 정산과 이벤트가 반영됐다. false이면 종료/단계/ID/토큰 문제 등으로 거부됐으므로 성공 연출·추가 지급을 하지 않는다.
        /// 프론트는 보상을 직접 계산하거나 더하지 않고 이벤트에서 확정된 영수증을 읽는다.
        /// </summary>
        public bool TryCompleteOrder(OrderOutcome outcome)
        {
            if (!CanAcceptActions || Phase != OrderPhase.Delivery || outcome == null ||
                outcome.OrderId != ActiveOrderId || !Session.TrySettleOrder(outcome)) return false;
            ActiveOrderId = null;
            Phase = OrderPhase.CustomerReaction;
            SaveProgress();

            OrderSettled?.Invoke();
            Publish();
            return true;
        }

        /// <summary>
        /// 프론트/B의 NPC 반응 연출이 끝났을 때 호출한다. 연출을 생략할 경우에도 한 번 호출해야 다음 주문을 받을 수 있다.
        /// 반응 중에도 시간은 흐른다. 이미 영업이 끝나 false를 반환하면 다음 주문을 만들지 않는다.
        /// </summary>
        public bool TryFinishCustomerReaction()
        {
            if (!CanAcceptActions || Phase != OrderPhase.CustomerReaction) return false;
            Phase = OrderPhase.AwaitingOrder;
            Publish();
            return true;
        }

        /// <summary>
        /// 프론트 정산 화면의 확인 버튼에서 호출. 통과한 CH 1~4는 Shop, 실패/CH 5는 Ending으로 전환한다.
        /// true 후 Session.State와 LastResult.Passed로 표시할 화면을 선택한다. 화면/씬은 이 함수가 생성하지 않는다.
        /// </summary>
        public bool ContinueFromResult()
        {
            if (IsEndingPending || !Session.ContinueAfterResult()) return false;
            Publish();
            return true;
        }

        /// <summary>
        /// 프론트 상점의 다음 챕터 버튼에서 호출. 보유금/구매를 유지하며 Kitchen 로딩 후 다음 180초를 시작한다.
        /// false이면 상점 상태가 아니거나 로딩/씬 등록을 확인한다. UI에서 챕터 번호를 직접 증가시키지 않는다.
        /// </summary>
        public bool StartNextChapter()
        {
            if (IsSwitchingScene || Session.LoadingDepth > 0 || !CanLoad("Kitchen") || !Session.PrepareNextChapter()) return false;
            ActiveOrderId = null;
            Phase = OrderPhase.AwaitingOrder;
            StartCoroutine(LoadSceneRoutine("Kitchen", true));
            return true;
        }

        /// <summary>상점 레벨 선택 UI가 영구 상품 ID와 적용할 단계(1~보유 최대)를 전달한다.
        /// 네 강화 상품만 허용하며 변경 성공 시 저장/Changed를 발행한다. 실패/동일 값은 false, 재화·구매 이벤트는 변경하지 않는다.</summary>
        public bool TrySetAppliedLevel(string itemId, int level)
        {
            if (IsSwitchingScene || IsSystemMenuOpen || Session.IsPaused || Session.LoadingDepth > 0 || Session.State != SessionState.Shop ||
                !ProgressionSettings.IsUpgradeable(itemId) || level > ProgressionSettings.MaxUpgradeLevel) return false;
            if (!Session.TrySetAppliedLevel(itemId, level)) return false;
            SaveProgress(); Publish(); return true;
        }

        /// <summary>
        /// 프론트 구매 버튼에서 Settings.shopItems에 등록된 고유 id를 전달한다(표시 이름/배열 번호가 아님).
        /// true일 때만 구매 완료를 표시한다. false이면 상태/잔액/최대 단계/상품 설정을 확인하며 실패 사유 코드는 아직 제공하지 않는다.
        /// 금액 차감과 구매 단계 기록은 여기서 처리하므로 프론트/B가 중복 차감하지 않는다.
        /// bool 반환 메서드는 프론트의 void 버튼 핸들러에서 호출하고 결과를 처리한다. 연결 예시는 Documentation 참고.
        /// </summary>
        public bool TryBuy(string itemId)
        {
            if (IsSwitchingScene || IsSystemMenuOpen || Session.IsPaused || Session.State != SessionState.Shop) return false;
            var items = Settings.shopItems;
            if (items == null) return false;
            foreach (var item in items)
            {
                if (item == null || item.id != itemId) continue;
                if (string.IsNullOrWhiteSpace(item.id)) return false;
                int? price = item.GetNextPrice(Session.GetPurchaseLevel(item.id));
                if (!price.HasValue || !Session.TryPurchase(new ShopOffer(item.id, price.Value, item.maxLevel))) return false;
                SaveProgress();
                ItemPurchased?.Invoke(item.id);
                Publish();
                return true;
            }
            return false;
        }

        /// <summary>
        /// 프론트/B가 배달 구역 또는 주방으로 이동할 때 호출. 회차/주문/재화를 유지하고 로딩 시간을 타이머에서 제외한다.
        /// Scene List에 등록된 정확한 씬 이름을 전달한다. 연출은 프론트 담당이며 이 함수는 실제 씬 로딩만 처리한다.
        /// </summary>
        public bool LoadGameplayScene(string sceneName)
        {
            if (sceneName == "Kitchen") sceneName = KitchenSceneName;
            if (!CanAcceptActions || !CanLoad(sceneName)) return false;
            StartCoroutine(LoadSceneRoutine(sceneName, false));
            return true;
        }

        /// <summary>프론트의 메인 메뉴 버튼에서 호출. 현재 회차를 초기화하고 시작했던 메뉴(MainPlay/기존 MainMenuScene)를 로드한다.</summary>
        public void ReturnToMenu()
        {
            if (IsSwitchingScene || !CanLoad(MenuSceneName)) return;
            RestoreDeliveryPractice();
            IsStage1OpeningPending = false;
            IsStage2OpeningPending = false; IsStage3OpeningPending = false;
            Session=FreshSession(Settings.BuildRules());
            IsStageClearPending=false;IsStage1EndingPending=false;IsStage2EndingPending=false;IsStage3EndingPending=false;IsGenericEndingPending=false;Stage1Mode=false;clockHolders.Clear();
            HasRun = false;
            ActiveOrderId = null;
            Phase = OrderPhase.AwaitingOrder;
            RunReset?.Invoke();
            StartCoroutine(LoadSceneRoutine(MenuSceneName, false));
        }

        /// <summary>STAGE1 세션 담당이 최초 진입 시 한 번 호출. STAGE1은 180초로 시작하며 기존 타이머를 재사용한다.
        /// target은 목표 금액(원). 직접 Stage1_Start 실행도 연출을 예약하며 B는 완료 이벤트까지 첫 주문을 기다린다.
        /// 새 세션이면 true, 기존 본편/전환/잘못된 목표면 false로 상태를 유지한다.
        /// 재도전도 같은 규칙을 사용하고, 요리·배달 씬 왕복은 시간을 초기화하지 않는다.</summary>
        public bool StartStage1Session(long target)
            => StartDeliveryStageSession(1,target);
        /// <summary>B 공통 Run의 새 회차 시작: stageNumber는 1 또는 3, target은 원 단위의 기본 검증 목표다.
        /// practice는 3번 전용 연습 씬 시작에만 true(기본 false). 연습은 저장/해금을 차단하고 선택 복귀 때 이전 Session으로 복원한다.
        /// 로딩/진행 중/잘못된 값은 false로 유지한다. 시간·구매·재화 준비는 여기서만 하며 화면에서 중복 변경하지 않는다.</summary>
        public bool StartDeliveryStageSession(int stageNumber,long target,bool practice=false)
        {
            if(IsSwitchingScene || Stage1Mode || target<0 || (stageNumber!=1 && stageNumber!=3))return false;
            if(practice && stageNumber!=3)return false;
            if(practice){beforePractice=Session;IsDeliveryPractice=true;}
            Session=FreshSession(new[]{new ChapterRules(1,180,target),new ChapterRules(2,180,target),new ChapterRules(3,180,target)});
            Session.PrepareSelectedChapter(stageNumber);
            IsStage3EndingPending=false;IsGenericEndingPending=false;IsStageClearPending=false;IsStage1EndingPending=false;IsStage2EndingPending=false;Stage1Mode=true;publishedStage1Orders=0;HasRun=true;Phase=OrderPhase.AwaitingOrder;ActiveOrderId=null;clockHolders.Clear();
            if(stageNumber==1 && SceneManager.GetActiveScene().name=="Stage1_Start")IsStage1OpeningPending=true;
            Session.StartChapter();skipClockThroughFrame=Time.frameCount;Publish();return true;
        }
        /// <summary>학교 시작 담당이 최초 진입에 호출. 목표는 원 단위, 제한 시간은 180초다.
        /// Stage1Mode는 기존 공통 조리/배달 연결의 호환 플래그이며 실제 단계는 Session.ChapterNumber=2다.
        /// 중복/전환 중/음수 목표면 false. 씬 왕복에서는 재호출하지 않는다.</summary>
        public bool StartStage2Session(long target)
        {
            if (IsSwitchingScene || Stage1Mode || target < 0) return false;
            Session = FreshSession(new[] { new ChapterRules(1,180,target), new ChapterRules(2,180,target), new ChapterRules(3,300,target) });
            Session.PrepareSelectedChapter(2);
            Stage1Mode=true;publishedStage1Orders=0;HasRun=true;IsStage1OpeningPending=false;IsStage2OpeningPending=false;
            IsStageClearPending=false;IsStage1EndingPending=false;IsStage2EndingPending=false;
            Phase=OrderPhase.AwaitingOrder;ActiveOrderId=null;clockHolders.Clear();
            Session.StartChapter();skipClockThroughFrame=Time.frameCount;Publish();return true;
        }
        /// <summary>학교 순찰 B 담당: 실제 경계 범위 진입 시 현재 RunId(단위 없음)로 요청한다.
        /// 현재 2번 진행 중일 때만 즉시 전체 실패한다. 이전 회차/정지/중복/다른 단계는 false로 무변경.
        /// 결과 UI는 ChapterEnded를 OnEnable에 구독, OnDisable에 해제하고 새 화면에서 Session.LastResult를 읽는다.
        /// 이 함수가 종료를 확정하므로 프론트에서 돈·시간·봉투를 추가 차감하지 않는다.</summary>
        public bool ReportSchoolDetection(int runId)
        {
            if (!Stage1Mode || Session.ChapterNumber != 2 || runId != Session.RunId || !CanAcceptActions ||
                !Session.TryFailChapter("선생님에게 들켰어요!")) return false;
            ActiveOrderId=null;Phase=OrderPhase.AwaitingOrder;clockHolders.Clear();
            Publish();ChapterEnded?.Invoke(Session.LastResult);return true;
        }
        /// <summary>STAGE1 UI 소유자가 OnDisable에서 false로 반드시 해제. 중첩 창은 소유자별로 독립 유지한다.</summary>
        public void SetBusinessClockSuspended(UnityEngine.Object owner,bool held)
        {
            if(owner==null || Session?.StudioRace != null)return;
            bool changed=held?clockHolders.Add(owner):clockHolders.Remove(owner);
            if(changed)skipClockThroughFrame=Time.frameCount;
        }
        /// <summary>STAGE1 공유 주문 판정의 원자적 수락 콜백. 시간/토큰/중복을 재검사하며 재화 계산은 기존 모델에 위임한다.</summary>
        public bool TrySettleStage1Order(OrderOutcome outcome)
        {
            if(!Stage1Mode || !CanAcceptActions || !Session.TrySettleOrder(outcome))return false;
            SaveProgress();return true;
        }

        UnityEngine.Object kitchenWitnessOwner;
        int kitchenWitnessFrame = -1, kitchenWitnessIncident;
        /// <summary>5번 직접 목격 담당: 매 Update에 실제 메인 카메라/플레이어 위치를 검사한 결과를 전달한다.
        /// owner=연출 컴포넌트, runId=현재 회차, incidentId=직원 출현 번호, directWitness=상대 주방에서 실제로 본 경우만 true.
        /// 모니터 영상은 false다. OnDisable에서 false로 해제한다. 무효 회차/다른 씬/미도움은 무시하며 시간·재화를 변경하지 않는다.</summary>
        public void SetStage5KitchenWitness(UnityEngine.Object owner, int runId, int incidentId, bool directWitness)
        {
            if (owner == null) return;
            if (!directWitness) { if (kitchenWitnessOwner == owner) { kitchenWitnessOwner = null; kitchenWitnessFrame = -1; } return; }
            if (!Stage5Mode || Session.RunId != runId || Session.KitchenFoul?.IsHelping != true ||
                Session.KitchenFoul.IncidentId != incidentId || SceneManager.GetActiveScene().name != "Stage5_Kitchen") return;
            kitchenWitnessOwner = owner; kitchenWitnessIncident = incidentId; kitchenWitnessFrame = Time.frameCount;
        }
        /// <summary>5번 F 신고 담당: 같은 프레임에 직접 목격을 등록한 owner와 현재 회차·출현 번호로 요청한다.
        /// 첫 유효 신고만 true이며 화면은 이때 말풍선/음성을 한 번 재생한다. 모니터만 관찰/이전 회차/중복/정지/로딩은 false다.
        /// 제재·게이지는 A가 처리하므로 화면은 시간을 추가 차감하거나 5초를 별도 적용하지 않는다.</summary>
        /// <remarks>표시 담당은 approachSeconds에 거리/속도로 계산한 접근 시간(영업 초)을 전달한다.
        /// 생략 시 호환용 2초, 0 이하/비유한 값은 false다. A가 이 시간 이후 카드 제재를 시작하므로 화면은 시간을 중복 변경하지 않는다.</remarks>
        public bool TryReportStage5KitchenFoul(UnityEngine.Object owner, int runId, int incidentId,
            double approachSeconds = Stage5KitchenFoulState.RefereeSeconds)
        {
            if (!Stage5Mode || !CanAcceptActions || IsClockSuspended || IsSystemMenuOpen || IsSwitchingScene ||
                SceneManager.GetActiveScene().name != "Stage5_Kitchen" || owner == null || owner != kitchenWitnessOwner ||
                kitchenWitnessFrame != Time.frameCount || kitchenWitnessIncident != incidentId || Session.RunId != runId) return false;
            AdvanceStudioClock();
            if (!Session.TryReportKitchenFoul(runId, incidentId, approachSeconds)) return false;
            kitchenWitnessOwner = null; kitchenWitnessFrame = -1; Publish(); return true;
        }

        private void AdvanceStudioClock()
        {
            if (studioClockFrame == Time.frameCount || Session.State != SessionState.Playing) return;
            studioClockFrame = Time.frameCount;
            clockHolders.RemoveWhere(owner => owner == null);
            double delta = IsClockSuspended || Time.frameCount <= skipClockThroughFrame ? 0 : Time.unscaledDeltaTime;
            Session.AdvanceTime(delta);
            if (Session.State == SessionState.Result) PublishStudioResult();
        }

        private void PublishStudioResult()
        {
            if (Session.LastResult.Passed && !IsDeliveryPractice) { IsGenericEndingPending = true; Publish(); return; }
            ActiveOrderId = null;
            Phase = OrderPhase.AwaitingOrder;
            clockHolders.Clear();
            var result = Session.LastResult;
            Publish();
            ChapterEnded?.Invoke(result);
        }

        private bool CanUseStudioRace(int runId)
        {
            if (!HasRun || Session.StudioRace == null || Session.RunId != runId) return false;
            AdvanceStudioClock();
            return Session.CanAcceptActions && !IsSwitchingScene && !IsSystemMenuOpen && !IsClockSuspended && !IsSchoolPackingOpen;
        }

        /// <summary>결승 복도 B 담당. 각 방 앞 구간에 처음 진입할 때 현재 RunId와 대기실 번호(1~3)를 보낸다.
        /// true면 입력을 미니게임에 넘긴다. 중복·정지·다른 방·마감된 회차는 false다. 영업 시계는 계속 흐른다.</summary>
        public bool RecordStudioEncounter(int runId, int roomNumber)
        {
            if (!CanUseStudioRace(runId) || !Session.TryBeginStudioEncounter(runId, roomNumber)) return false;
            Publish();
            return true;
        }

        int studioParcelTickFrame = -1;
        /// <summary>B 봉투 쟁탈 담당이 잡기 연출 뒤 프레임당 한 번 현재 RunId, delta(초), F 유지 여부를 전달한다.
        /// 정지 중에도 호출해 재개 시 유지 키를 차단한다. true는 현재 2번 조우에 반영, 다른 회차/중복 프레임/잘못된 delta는 false다.
        /// UI는 Session.StudioRace.ParcelTug의 Gauge/Active/Won을 매 프레임 읽는다. 구독은 불필요하며 돈·시간·봉투를 중복 변경하지 않는다.
        /// 종료 자세가 끝나면 기존 ResolveStudioEncounter로 결과를 한 번 확정한다.</summary>
        public bool TickStudioParcelTug(int runId, double seconds, bool held)
        {
            var race = Session.StudioRace;
            if (!HasRun || Session.RunId != runId || Session.State != SessionState.Playing || race == null ||
                race.RoomNumber != 2 || race.Phase != Stage5RacePhase.Encounter || studioParcelTickFrame == Time.frameCount ||
                double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0) return false;
            studioParcelTickFrame = Time.frameCount;
            race.AdvanceParcelTug(seconds, held, Session.IsPaused || Session.LoadingDepth > 0 || IsSwitchingScene ||
                IsSystemMenuOpen || IsClockSuspended || GameplayLoadingBridge.IsTransitionActive);
            return true;
        }

        /// <summary>결승 방해 담당. 조우 때 받은 회차·방 번호와 방어 성공 여부로 한 번 호출한다. 거절 시 false.
        /// 실패 시 방 2는 즉시 종료, 방 1·3은 1.8초 회복 뒤 현재 문까지 기어간다. 연출은 시계·게이지를 별도로 진행하거나 정지하지 않는다.</summary>
        public bool ResolveStudioEncounter(int runId, int roomNumber, bool succeeded)
        {
            if (!CanUseStudioRace(runId) || !Session.TryResolveStudioEncounter(runId, roomNumber, succeeded)) return false;
            if (Session.State == SessionState.Result) PublishStudioResult();
            else Publish();
            return true;
        }

        /// <summary>결승 배달 B 담당. 봉투 소비 전 현재 방 번호(1~3)와 생성 당시 회차가 담긴 주문 판정을 전달한다.
        /// true이면 B가 봉투·주문을 확정한 뒤 PublishStage1Settlement를 한 번 호출한다. false이면 소비와 지급을 모두 보류한다.</summary>
        public bool TrySettleStudioOrder(int roomNumber, OrderOutcome outcome)
        {
            if (outcome == null || !CanUseStudioRace(outcome.RunId) || !Session.TrySettleStudioOrder(roomNumber, outcome)) return false;
            SaveProgress();
            return true;
        }
        /// <summary>배달 세션의 봉투/완료까지 확정한 뒤 한 번 호출한다. 정산 콜백 중 재진입 종료를 막기 위해 알림을 분리한다.</summary>
        public void PublishStage1Settlement()
        {
            if(!Stage1Mode || Session.CompletedOrders<=publishedStage1Orders)return;
            publishedStage1Orders=Session.CompletedOrders;
            if (Session.StudioRace != null && Session.State == SessionState.Result)
            {
                OrderSettled?.Invoke();
                PublishStudioResult();
                return;
            }
            // 첫 실제 정산 프레임에 잠근다. UI/다음 묶음 생성보다 먼저 판정한다.
            if(Session.ChapterNumber==2)TryClearStage2();
            else if(Session.ChapterNumber==1)TryClearStage1();
            else if(Session.ChapterNumber==3)TryClearStage3();
            else if(Session.ChapterNumber==4)TryClearStage4();

            OrderSettled?.Invoke();Publish();
        }
        /// <summary>결과 프론트 읽기: 성공 마감 뒤 배달 맵의 클리어 확인 대기. 실패 결과는 false다.
        /// Changed를 OnEnable 구독/OnDisable 해제하고 새 화면에서 즉시 읽는다. 재화·시간을 변경하지 않는다.</summary>
        public bool IsStageClearPending { get; private set; }
        bool PrepareStageClear()
        {
            if(IsStageClearPending || !Session.TryFinishEarly())return false;
            PublishStageClearResult();
            return true;
        }

        /// <summary>배달 건별 결과의 종료 버튼이 현재 회차 ID(단위 없음)와 함께 호출한다.
        /// true는 수락이며, 공원에서 포획이 남으면 먼저 포획을 진행한다. 이전 회차·로딩·미달·중복은 false다.
        /// Changed는 화면 OnEnable/OnDisable에서 구독·해제하고 현재 Session과 LastResult를 즉시 읽는다. 버튼에서 보상을 계산하지 않는다.</summary>
        public bool TryFinishAfterMinimumOrders(int runId)
        {
            if (!Stage1Mode || Session.RunId != runId || !CanAcceptActions || IsSystemMenuOpen ||
                Stage2DeliveryPresentationHeld || GameplayLoadingBridge.IsTransitionActive ||
                !IsResultDeliveryScene() || !Session.TryChooseEarlyClear()) return false;

            if (Session.State == SessionState.Result) PublishStageClearResult();
            else Publish();
            return true;
        }

        void PublishStageClearResult()
        {
            // 두 실패로 조기 마감한 학교는 남은 학생 반응/문 닫힘을 기다리지 않고 실패 화면을 연다.
            if(Session.ChapterNumber==2 && !Session.LastResult.Passed && Session.CompletedOrders<Session.CurrentRules.CompletedOrderTarget)
                stage2DeliveryPresentationOwner=null;
            if (Session.LastResult.ClearBonus > 0) SaveProgress();
            // 4번은 세 건 처리·두 건 이상 성공 + 포획 판정 이후 엔딩을 먼저 보여 준다.
            bool parkEnding=Session.ChapterNumber==4 && Session.LastResult.Passed && !IsDeliveryPractice;
            IsGenericEndingPending=parkEnding;
            IsStageClearPending=Session.LastResult.Passed && !parkEnding;
            ActiveOrderId=null;Phase=OrderPhase.AwaitingOrder;
            Publish();if(!parkEnding)ChapterEnded?.Invoke(Session.LastResult);
        }
        /// <summary>기존 클리어 이미지의 확인 버튼 담당: 현재 RunId(단위 없음)로 1~3번 엔딩을 한 번 시작한다. 4번은 엔딩 후 결산을 닫고 선택 화면으로 돌아간다.
        /// 현재 1~4번 배달 맵·성공 결과에서만 true. 이전 회차/중복/로딩은 false. 보상은 다시 지급하지 않는다.</summary>
        public bool ConfirmStageClear(int runId)
        {
            if(!IsStageClearPending || Stage2DeliveryPresentationHeld || Session.RunId!=runId || IsSwitchingScene || Session.LoadingDepth>0 ||
                GameplayLoadingBridge.IsTransitionActive || Session.LastResult?.Passed!=true ||
                (!IsResultDeliveryScene() && !(IsEditorCutscenePreview && Session.ChapterNumber==4)))return false;
            if(Session.ChapterNumber==4)
            {
                return ReturnToStageSelection();
            }
            IsStageClearPending=false;
            if(IsDeliveryPractice)return ReturnToStageSelection();
            if(Session.ChapterNumber==1)IsStage1EndingPending=true;
            else if(Session.ChapterNumber==2)IsStage2EndingPending=true;
            else if(Session.ChapterNumber==3)IsStage3EndingPending=true;
            Publish();return true;
        }
        string ResultDeliveryScene() => "Stage" + Session.ChapterNumber
            + "_Delivery" + (IsDeliveryPractice && (Session.ChapterNumber == 3 || Session.ChapterNumber == 5) ? "_Practice" : "");

        bool IsResultDeliveryScene()
        {
            string scene = SceneManager.GetActiveScene().name;
            return scene == ResultDeliveryScene() || Session.ChapterNumber == 1 && scene == "Stage1_Delivery_Practice";
        }

        /// <summary>엔딩 프론트/B 읽기: 주문 세 건 정산 후 연출 대기 여부.
        /// Changed를 OnEnable 구독/OnDisable 해제하고 새 화면은 즉시 이 값을 읽는다. 시간/돈을 직접 바꾸지 않는다.</summary>
        public bool IsStage1EndingPending { get; private set; }
        /// <summary>B 정산 확정 뒤 자동 호출. 세 건 처리 또는 두 번째 실패 뒤 마감 수락은 true이며 두 건 이상 성공하면 클리어한다.
        /// 실패면 LastResult.Passed=false, 미달·중복·종료면 false다. 성공 보상은 마감 시 한 번 기록한다.</summary>
        public bool TryClearStage1()
        {
            if(!Stage1Mode || Session.ChapterNumber != 1 || !CanAcceptActions ||
                (Session.CompletedOrders < 3 && !Session.OrderSuccessTargetUnreachable))return false;
            return PrepareStageClear();
        }
        /// <summary>B 공원 담당: 세 건 정산 직후, 두 번째 실패 직후 또는 포획 확정 직후 호출한다.
        /// 성공 기준 충족 후 미포획이면 진행을 유지한다. 마감 수락은 true, 중복은 false다.</summary>
        public bool TryClearStage4()
        {
            if (!Stage1Mode || Session.ChapterNumber != 4 || !CanAcceptActions ||
                (Session.CompletedOrders < 3 && !Session.OrderSuccessTargetUnreachable && !Session.Stage4EarlyClearRequested))
                return false;
            return PrepareStageClear();
        }
        /// <summary>프론트/B 읽기: 어느 엔딩이든 입력·주문·HUD를 잠근다. Changed 구독/해제 후 새 화면에서 즉시 읽는다.</summary>
        public bool IsEndingPending => IsStage1EndingPending || IsStage2EndingPending || IsStage3EndingPending || IsGenericEndingPending;
        /// <summary>공통 엔딩 프론트 읽기. Changed를 OnEnable 구독/OnDisable 해제하고 즉시 이 값을 읽는다.
        /// 주문 세 건 완료 후 암전 대기 상태이며 화면에서 시간/재화를 변경하지 않는다.</summary>
        public bool IsGenericEndingPending { get; private set; }
        /// <summary>4번 엔딩 프론트 읽기: 세 건 처리·두 건 이상 성공과 비서 포획을 모델이 성공 판정한 뒤 예약한다.
        /// Changed를 OnEnable 구독/OnDisable 해제하고 새 화면은 즉시 읽는다. Session은 표시만 하며 보상을 변경하지 않는다.</summary>
        public bool IsStage4EndingPending => IsGenericEndingPending && HasRun && Session.ChapterNumber==4 &&
            Session.State==SessionState.Result && Session.LastResult?.Passed==true;
        /// <summary>4번 프론트: 정상 종료/스킵의 암전 중 시작 시 저장한 runId(회차 번호)로 호출한다.
        /// true면 결산을 열고 결과 알림/해금을 한 번 확정한다. 이전 토큰/중복/로딩/미예약은 false이며 추가 보상은 없다.</summary>
        public bool CompleteStage4Ending(int runId)
        {
            if(!IsStage4EndingPending || Session.RunId!=runId || IsSwitchingScene || Session.LoadingDepth>0)return false;
            IsGenericEndingPending=false;IsStageClearPending=true;RecordStageClear(4);
            ActiveOrderId=null;Phase=OrderPhase.AwaitingOrder;Publish();ChapterEnded?.Invoke(Session.LastResult);return true;
        }
        /// <summary>5번 엔딩 프론트 읽기: A의 성공 예약만 표시한다. Changed는 OnEnable 구독/OnDisable 해제하고 새 화면은 즉시 읽는다.
        /// 실제 최종전의 승리 결과를 사용한다. 에디터 프리뷰만 합성 주문을 사용한다. 프론트는 Session을 수정하거나 새 점수/보상을 계산하지 않는다.</summary>
        public bool IsStage5EndingPending => IsGenericEndingPending && HasRun && Session.ChapterNumber==5 &&
            Session.State==SessionState.Result && Session.LastResult!=null && Session.LastResult.Passed;
        /// <summary>5번 엔딩 프론트가 암전/스킵 정리 후 저장한 RunId로 호출. true면 기존 결과·저장·ChapterEnded를 한 번 확정한다.
        /// 실패/다른 챕터/이전 토큰/중복/로딩이면 false. 화면은 재화/시간을 다시 변경하지 않는다.</summary>
        public bool CompleteStage5Ending(int runId) => IsStage5EndingPending && CompleteGenericEnding(runId);
        /// <summary>공통 엔딩 프론트가 암전 완료 때 저장한 RunId로 한 번 호출한다.
        /// 현재 회차만 결과/해금을 확정한다. 중복/이전 토큰/로딩 중은 false, 추가 보상은 없다.</summary>
        public bool CompleteGenericEnding(int runId)
        {
            if(Session.ChapterNumber==4)return CompleteStage4Ending(runId);
            if(!IsGenericEndingPending || Session.RunId!=runId || IsSwitchingScene || Session.LoadingDepth>0)return false;
            if(Session.ChapterNumber==5) {
                if(!IsStage5EndingPending)return false;
            } else if(!Session.TryFinishEarly())return false;
            IsGenericEndingPending=false;RecordStageClear(Session.ChapterNumber);
            ActiveOrderId=null;Phase=OrderPhase.AwaitingOrder;Publish();ChapterEnded?.Invoke(Session.LastResult);return true;
        }
        /// <summary>2번 엔딩 예약 여부. Changed를 OnEnable 구독/OnDisable 해제하며 시간·돈은 직접 바꾸지 않는다.</summary>
        public bool IsStage2EndingPending { get; private set; }
        UnityEngine.Object stage2DeliveryPresentationOwner;
        int stage2DeliveryPresentationToken;
        /// <summary>학교 B/엔딩 표시 담당 읽기: 수락한 학생 전달의 표시만 남았는지 여부.
        /// 세 건 마감 뒤에는 시계/게임 입력을 잠그고 성공 또는 실패 반응만 끝낸다. Changed 구독/해제 후 현재 값을 읽는다.</summary>
        public bool Stage2DeliveryPresentationHeld => stage2DeliveryPresentationOwner!=null && HasRun &&
            Session.ChapterNumber==2 && Session.RunId==stage2DeliveryPresentationToken;
        /// <summary>학교 B/결과 화면 읽기: 세 건 정산 후 마지막 학생 반응·문 닫힘을 끝내는 동안 true다.
        /// 성공/오배달 실패 모두 적용하고 발각 등 강제 실패에는 false다. Changed를 OnEnable 구독·OnDisable 해제하며 새 화면도 현재 값을 읽는다.
        /// 이 동안 결과 화면만 기다린다. 정산·배달 시간은 이미 확정됐으므로 화면에서 다시 변경하지 않는다.</summary>
        public bool Stage2ResultPresentationPending => Stage2DeliveryPresentationHeld && Session.State==SessionState.Result &&
            Session.LastResult!=null && Session.LastResult.CompletedOrderTarget>0 &&
            Session.LastResult.CompletedOrders>=Session.LastResult.CompletedOrderTarget && string.IsNullOrEmpty(Session.LastResult.FailureReason);
        /// <summary>학교 B가 봉투 소비 확정 직후, PublishStage1Settlement 전에 held=true로 호출한다.
        /// 문 닫힘 완료/OnDisable/중단에서 같은 owner와 회차 token으로 false를 한 번 호출한다. 잘못된 회차/소유자는 false·무변경.
        /// 원·초 인자는 없고 재정산하지 않는다. 엔딩 담당은 보류 중 화면 전환하지 않는다.</summary>
        public bool SetStage2DeliveryPresentation(UnityEngine.Object owner,int token,bool held)
        {
            if(owner==null || !HasRun || Session.ChapterNumber!=2 || Session.RunId!=token)return false;
            if(held) {
                if(!CanAcceptActions || Stage2DeliveryPresentationHeld && stage2DeliveryPresentationOwner!=owner)return false;
                stage2DeliveryPresentationOwner=owner;stage2DeliveryPresentationToken=token;
            } else {
                if(stage2DeliveryPresentationOwner!=owner || stage2DeliveryPresentationToken!=token)return false;
                stage2DeliveryPresentationOwner=null;
            }
            Publish();return true;
        }
        /// <summary>B 정산 확정 후 호출. 2번 세 건 정산 또는 두 번째 실패 뒤 마감 수락은 true. 두 실패는 학생 반응 대기를 해제하고 즉시 실패·재도전을 표시한다.
        /// 인자 없음. 미달/다른 단계/정지/중복은 false다. 성공 보상은 마감 시 한 번 기록한다.</summary>
        public bool TryClearStage2()
        {
            if(!Stage1Mode || Session.ChapterNumber!=2 || !CanAcceptActions ||
                (Session.CompletedOrders < 3 && !Session.OrderSuccessTargetUnreachable))return false;
            return PrepareStageClear();
        }
        /// <summary>2번 엔딩 암전 후 저장한 RunId로 주방 복귀 요청. 현재 예약만 true, 이전 토큰/로딩/씬 누락은 false.</summary>
        public bool ReturnToStage2EndingKitchen(int runId)
        {
            if(!IsStage2EndingPending || Stage2DeliveryPresentationHeld || Session.RunId!=runId || IsSwitchingScene || !CanLoad("Kitchen"))return false;
            if(SceneManager.GetActiveScene().name!="Kitchen")StartCoroutine(LoadSceneRoutine("Kitchen",false));
            return true;
        }
        /// <summary>2번 종료/스킵/참조 누락 정리 담당: 시작 때 저장한 RunId로 호출.
        /// 주방 로딩 완료 후 한 번만 기존 성공 결과/클리어 기록/해금을 확정한다. 중복/이전 토큰/로딩 중은 false, 추가 보상 없음.</summary>
        public bool CompleteStage2Ending(int runId)
        {
            if(!IsStage2EndingPending || Stage2DeliveryPresentationHeld || Session.RunId!=runId || IsSwitchingScene || Session.LoadingDepth>0 ||
                SceneManager.GetActiveScene().name!="Kitchen")return false;
            if(Session.State==SessionState.Playing && !Session.TryFinishEarly())return false;
            if(Session.LastResult==null || !Session.LastResult.Passed)return false;
            IsStage2EndingPending=false;RecordStageClear(2);
            ActiveOrderId=null;Phase=OrderPhase.AwaitingOrder;
            if(IsEditorCutscenePreview){Publish();ChapterEnded?.Invoke(Session.LastResult);return true;}
            IsReturningFromEnding=true;Publish();StartCoroutine(ReturnAfterEnding(runId));return true;
        }
        /// <summary>3번 엔딩 예약 여부. Changed를 OnEnable 구독/OnDisable 해제하며 시간·돈은 직접 바꾸지 않는다.</summary>
        public bool IsStage3EndingPending { get; private set; }
        /// <summary>B 정산 확정 후 호출. 3번 세 건 정산 또는 두 번째 실패 뒤 마감 수락은 true. 두 건 이상 성공하면 클리어 확인, 두 실패는 즉시 실패·재도전이다.
        /// 인자 없음. 미달/다른 단계/정지/중복은 false다. 성공 보상은 마감 시 한 번 기록한다.</summary>
        public bool TryClearStage3()
        {
            if(!Stage1Mode || Session.ChapterNumber!=3 || !CanAcceptActions ||
                (Session.CompletedOrders < 3 && !Session.OrderSuccessTargetUnreachable))return false;
            return PrepareStageClear();
        }
        /// <summary>3번 엔딩 암전 후 저장한 RunId로 주방 복귀 요청. 현재 예약만 true, 이전 토큰/로딩/씬 누락은 false.</summary>
        public bool ReturnToStage3EndingKitchen(int runId)
        {
            if(!IsStage3EndingPending || Session.RunId!=runId || IsSwitchingScene || !CanLoad("Kitchen"))return false;
            if(SceneManager.GetActiveScene().name!="Kitchen")StartCoroutine(LoadSceneRoutine("Kitchen",false));
            return true;
        }
        /// <summary>3번 종료/스킵/참조 누락 정리 담당: 시작 때 저장한 RunId로 호출.
        /// 주방 로딩 완료 후 한 번만 기존 성공 결과/클리어 기록/해금을 확정한다. 중복/이전 토큰/로딩 중은 false, 추가 보상 없음.</summary>
        public bool CompleteStage3Ending(int runId)
        {
            if(!IsStage3EndingPending || Session.RunId!=runId || IsSwitchingScene || Session.LoadingDepth>0 ||
                SceneManager.GetActiveScene().name!="Kitchen")return false;
            if(Session.State==SessionState.Playing && !Session.TryFinishEarly())return false;
            if(Session.LastResult==null || !Session.LastResult.Passed)return false;
            IsStage3EndingPending=false;RecordStageClear(3);
            ActiveOrderId=null;Phase=OrderPhase.AwaitingOrder;
            if(IsEditorCutscenePreview){Publish();ChapterEnded?.Invoke(Session.LastResult);return true;}
            IsReturningFromEnding=true;Publish();StartCoroutine(ReturnAfterEnding(runId));return true;
        }
        /// <summary>엔딩 담당이 암전 뒤 현재 RunId(단위 없음)로 주방 복귀 요청. true는 로딩 시작.
        /// 이전 회차/중복 로딩/주방 누락은 false. 일반 입력은 계속 차단한다.</summary>
        public bool ReturnToStage1EndingKitchen(int runId)
        {
            if(!IsStage1EndingPending || Session.RunId!=runId || IsSwitchingScene || !CanLoad("Kitchen"))return false;
            if(SceneManager.GetActiveScene().name!="Kitchen")StartCoroutine(LoadSceneRoutine("Kitchen",false));
            return true;
        }
        /// <summary>엔딩 담당이 종료/스킵/참조 누락 정리에서 현재 RunId로 한 번 호출한다.
        /// true이면 기존 결과/클리어 저장/ChapterEnded로 연결. 이전 회차/중복은 false, 추가 보상은 없다.</summary>
        public bool CompleteStage1Ending(int runId)
        {
            if(!IsStage1EndingPending || Session.RunId!=runId || IsSwitchingScene || Session.LoadingDepth>0 || Session.LastResult?.Passed!=true)return false;
            IsStageClearPending=false;IsStage1EndingPending=false;IsStage2EndingPending=false;IsStage3EndingPending=false;IsGenericEndingPending=false;
            if(Session.LastResult.Passed)RecordStageClear(Session.LastResult.ChapterNumber);
            ActiveOrderId=null;Phase=OrderPhase.AwaitingOrder;
            if(IsEditorCutscenePreview){Publish();ChapterEnded?.Invoke(Session.LastResult);return true;}
            IsReturningFromEnding=true;Publish();StartCoroutine(ReturnAfterEnding(runId));return true;
        }
        /// <summary>전환 프론트 읽기: 엔딩 종료부터 선택 화면 준비 완료까지 검정 가림을 유지한다.
        /// Changed를 OnEnable 구독/OnDisable 해제하고 새 화면에서 현재 값을 읽는다. 시간/재화는 변경하지 않는다.</summary>
        public bool IsReturningFromEnding { get; private set; }
        private IEnumerator ReturnAfterEnding(int runId)
        {
            try
            {
                while(IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive)yield return null;
                if(Session.RunId==runId && HasRun && !IsEndingPending && Session.LastResult?.Passed==true && ReturnToStageSelection())
                    while(IsSwitchingScene)yield return null;
            }
            finally { IsReturningFromEnding=false;Publish(); }
        }
        /// <summary>B 줄다리기 담당: 게이지 0에서 현재 회차 토큰을 전달한다. 3번 Playing의 최초 실패만 true.
        /// 수익과 무관하게 기존 LastResult/ChapterEnded로 실패를 확정한다. UI는 OnEnable 구독/OnDisable 해제하고 재진입 시 Session.LastResult를 읽는다.
        /// 화면에서 금액/시간/실패를 다시 계산하지 않는다.</summary>
        public bool TryFailStage3(int runId)
        {
            if (!Stage1Mode || Session.ChapterNumber != 3 || Session.RunId != runId || !Session.TryForceFailure()) return false;
            clockHolders.Clear(); ActiveOrderId=null; Phase=OrderPhase.AwaitingOrder;
            ApplyTimeScale(); Publish(); ChapterEnded?.Invoke(Session.LastResult); return true;
        }
        /// <summary>B 공원 담당: 위장 배달 중인 직원에게 접근하면 현재 회차 ID와 직원·플레이어·맵 경계의 월드 X로 도주를 시작한다.
        /// 현재 공원 씬의 각 배달 시도에서 처음 시작할 때만 true다. 중복·정지·전환·오래된 회차는 false다.</summary>
        public bool TryBeginStage4CourierChase(int runId, double x, double playerX, double leftEdge, double rightEdge)
            => CanAdvanceStage4Courier(runId) && Session.TryBeginStage4CourierChase(x, playerX, leftEdge, rightEdge);

        /// <summary>B 공원 담당: 추격 중 프레임마다 delta(초)와 플레이어 X(월드)를 전달한다.
        /// clipToTerrain은 출발 X·목표 X·보도 기준 점프 높이에서 물리상 이동 가능한 X를 반환한다.
        /// 정지·전환·오래된 회차는 무시하며 표시부는 Session.Stage4CourierChase를 읽는다.</summary>
        public void TickStage4CourierChase(int runId, double seconds, double playerX, Func<double,double,double,double> clipToTerrain)
        {
            if (CanAdvanceStage4Courier(runId)) Session.AdvanceStage4CourierChase(seconds, playerX, clipToTerrain);
        }

        /// <summary>B 공원 담당: 지상 잡기 범위에서 F가 수락되면 현재 회차 ID를 넘긴다.
        /// true에서만 포박 위치와 12초 타이머를 정한 뒤 TryClearStage4를 호출한다. 중복·정지·이전 회차는 false다.</summary>
        public bool TryBindStage4Courier(int runId)
            => CanAdvanceStage4Courier(runId) && Session.TryBindStage4Courier();

        /// <summary>B 공원 담당: 포박 만료(true) 또는 거리 조건으로 추격 이탈(false)이 확정되면 회차 ID와 기대 포박 상태를 넘긴다.
        /// true에서만 현재 위치의 가까운 주민에게 복귀한다. 이전 회차·정지·다른 씬·상태 불일치는 false다.</summary>
        public bool TryEndStage4CourierChase(int runId, bool expectedBound = true)
            => CanAdvanceStage4Courier(runId) && Session.TryEndStage4CourierChase(expectedBound);

        bool CanAdvanceStage4Courier(int runId) => Stage1Mode && CanAcceptActions && Session.RunId == runId &&
            !IsSystemMenuOpen && SceneManager.GetActiveScene().name == "Stage4_Delivery";

        /// <summary>B 공원 담당: 배달 시도 한 번의 제한 시간(초)이다.</summary>
        public const float Stage4RivalDeliverySeconds = 10f;

        /// <summary>B 공원 담당: 접근 제한 시간이 끝났을 때 현재 회차 ID를 넘긴다. 일시정지·로딩·다른 씬·오래된 회차는 false다.
        /// true면 실패 결과를 한 번 확정한다. 결과 화면은 Session.LastResult를 읽고 기존 ChapterEnded 알림을 사용한다.</summary>
        public bool ReportStage4RivalTimeout(int runId)
        {
            if (!Stage1Mode || Session.ChapterNumber != 4 || Session.RunId != runId || !CanAcceptActions ||
                IsSystemMenuOpen || GameplayLoadingBridge.IsTransitionActive || SceneManager.GetActiveScene().name != "Stage4_Delivery" ||
                !Session.TryFailChapter($"{Stage4RivalDeliverySeconds:0}초 안에 경쟁사 직원에게 접근하지 못했어요.")) return false;
            clockHolders.Clear();
            ActiveOrderId = null;
            Phase = OrderPhase.AwaitingOrder;
            Publish();
            ChapterEnded?.Invoke(Session.LastResult);
            return true;
        }
        /// <summary>B 광장 담당: 최초 범위 통과 때 현재 회차 토큰과 실제 F 유지 여부 전달. 주문 완료·방향 조건 없음.
        /// 중복/정지/씬 전환은 false. true 후에만 안내를 표시하고 TickStage3Tug를 호출한다.</summary>
        public bool TryBeginStage3Tug(int runId,bool held)
        {
            if(!Stage1Mode || !CanAcceptActions || Session.RunId!=runId || !Session.TryBeginStage3Tug(held))return false;
            skipClockThroughFrame=Time.frameCount;Publish();return true;
        }
        /// <summary>B 정체 공개 연출 담당: 승리 후 비니를 벗기는 순간 현재 회차 runId를 전달한다.
        /// 최초 공개만 true, 다른 회차/정지/전환/미승리/중복은 false로 무변경이다. 현재 상태는 Session.Stage3Tug.IdentityRevealed로 읽는다.
        /// Changed는 OnEnable 구독/OnDisable 해제하며 새 화면은 구독 직후 현재 값을 읽는다. 시간 잠금은 연출 소유자가 종료/OnDisable에 해제한다.</summary>
        public bool TryRevealStage3Spy(int runId)
        {
            if(!Stage1Mode || Session.RunId!=runId || IsSwitchingScene || IsSystemMenuOpen || !Session.TryRevealStage3Spy())return false;
            Publish();return true;
        }
        /// <summary>B 광장 담당: 최초 통과 때 벤치/플레이어/맵 양끝 X(월드 단위)와 회차 토큰 전달.
        /// true면 탈취→놀람→추격을 시작한다. 중복/정지/전환은 false. 주문/봉투는 변경하지 않는다.</summary>
        public bool TryBeginStage3Encounter(int runId,double benchX,double playerX,double leftEdge,double rightEdge)
        {
            if(!Stage1Mode || !CanAcceptActions || Session.RunId!=runId || !Session.TryBeginStage3Encounter(benchX,playerX,leftEdge,rightEdge))return false;
            skipClockThroughFrame=Time.frameCount;Publish();return true;
        }
        /// <summary>B 추격 담당: 프레임마다 delta(초), 실제 플레이어 X(월드), F 유지 여부와 회차 토큰 전달.
        /// 잡는 거리 안에 들어오면 A가 줄다리기로 전환한다. 정지/로딩은 멈추며 오래된 토큰은 무시한다.
        /// UI는 Changed를 OnEnable 구독/OnDisable 해제하고 재진입 때 Session.Stage3Tug.Phase를 읽는다.</summary>
        public void TickStage3Encounter(int runId,double seconds,double playerX,bool held)
        {
            if(Session.RunId!=runId)return;
            Session.AdvanceStage3Encounter(seconds,playerX,held,IsSwitchingScene || IsSystemMenuOpen);
        }
        /// <summary>B 지도 연결 담당: 씬 시작에 실제 전봇대 손 접점/담벽 발 위치의 X와 보도 기준 높이(월드 단위)를 등록한다.
        /// 현재 회차에서 조우 전만 true. 재진입/오래된 토큰/조우 뒤는 false로 기존 지형 상태를 보존한다.</summary>
        public bool ConfigureStage3Climbs(int runId,ThiefClimbSpot[] spots) => Session.RunId==runId && Session.ConfigureStage3Climbs(spots);
        /// <summary>B 승리 표현 담당: 도둑의 실제 발 X(월드)로 가까운 맵 끝 퇴장 시작. 승리 전/중복/이전 회차는 false.</summary>
        public bool BeginStage3Exit(int runId,double thiefX) => Session.RunId==runId && Session.BeginStage3Exit(thiefX);
        /// <summary>B 월드 담당: 승리 퇴장을 프레임마다 초 단위로 진행한다. 입력 잠금 없이 달리며 정지/로딩은 멈춘다.
        /// 새 화면은 Session.Stage3Tug.IsExiting/ThiefX를 읽는다. Changed는 OnEnable 구독/OnDisable 해제한다.</summary>
        public void TickStage3Exit(int runId,double seconds)
        {
            if(Session.RunId==runId)Session.AdvanceStage3Exit(seconds,IsSwitchingScene || IsSystemMenuOpen);
        }
        /// <summary>B 줄다리기 담당: 프레임당 한 번 현재 F 유지와 delta(초)를 전달. 정지 중에도 호출해 재개 시 유지 키 차단.
        /// 패배는 기존 ChapterEnded를 한 번 발행한다. UI는 OnEnable 구독/OnDisable 해제, 재진입 시 LastResult를 읽고 봉투/금액은 변경하지 않는다.</summary>
        public void TickStage3Tug(int runId,double seconds,bool held)
        {
            if(Session.RunId!=runId || !Session.Stage3Tug.Active)return;
            Session.AdvanceStage3Tug(seconds,held,IsSwitchingScene || IsSystemMenuOpen);
            if(Session.State==SessionState.Result) {
                clockHolders.Clear();ActiveOrderId=null;Phase=OrderPhase.AwaitingOrder;
                ApplyTimeScale();Publish();ChapterEnded?.Invoke(Session.LastResult);
            }
        }
        /// <summary>기존 실패 화면 재도전 담당: 실패 회차만 새로 준비하며 false이면 현재 상태 유지.</summary>
        public bool RetryStage1()
        {
            if(!Stage1Mode || IsSwitchingScene || !Session.RetryChapter(true))return false;
            clockHolders.Clear();publishedStage1Orders=0;Phase=OrderPhase.AwaitingOrder;ActiveOrderId=null;
            Session.StartChapter();skipClockThroughFrame=Time.frameCount;Publish();return true;
        }
        /// <summary>프론트의 ESC 메뉴에서 현재 스테이지를 다시 시작한다. 인자 없음. true면 재도전 시작, 회차 없음·로딩 중이면 false.
        /// 결승은 선택 화면을 거쳐 새 주문과 주방을 준비한다. 에디터에서 직접 시작한 회차의 재도전도 지도 해금 기록을 변경하지 않는다.</summary>
        public bool RetryCurrentStage()
        {
            if (!HasRun || IsSwitchingScene || Session.LoadingDepth > 0 || GameplayLoadingBridge.IsTransitionActive) return false;
            if (IsDeliveryPractice && Session.ChapterNumber == 5)
            {
                if (!ReturnToStageSelection()) return false;
                StartCoroutine(RetryStudioPracticeAfterSelection());
                return true;
            }
            if (TutorialMode)
            {
                if (!ReturnToStageSelection()) return false;
                StartCoroutine(RetryAfterStageSelection(0));
                return true;
            }
            if (Stage1Mode && Session.StudioRace == null && Session.State == SessionState.Result && Session.LastResult != null && !Session.LastResult.Passed)
            {
                return RetryStage1();
            }
            int chapter = Stage1Mode ? Session.ChapterNumber : 0;
            if (chapter < 1 || (chapter > 3 && chapter != 5)) return false;
            if (!ReturnToStageSelection()) return false;
            StartCoroutine(RetryAfterStageSelection(chapter));
            return true;
        }
        IEnumerator RetryStudioPracticeAfterSelection()
        {
            while (IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive) yield return null;
            if (SceneManager.GetActiveScene().name == "Stage_Select" && CanLoad("Stage5_Delivery_Practice"))
                yield return LoadSceneRoutine("Stage5_Delivery_Practice", false);
        }
        private IEnumerator RetryAfterStageSelection(int stageNumber)
        {
            while (IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive)
                yield return null;
            if (SceneManager.GetActiveScene().name != "Stage_Select") yield break;
            TrySelectStage(stageNumber);
        }
        private static bool CanLoad(string sceneName)
        {
            if (!string.IsNullOrWhiteSpace(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName)) return true;
            Debug.LogError($"장면 '{sceneName}'을 열 수 없습니다. Build Profiles의 Scene List에 등록하세요.");
            return false;
        }

        private IEnumerator LoadSceneRoutine(string sceneName, bool startChapter)
        {
            IsSwitchingScene = true;
            BeginLoading();
            try
            {
                yield return GameplayLoadingBridge.LoadScene(sceneName);
                yield return null;
            }
            finally
            {
                IsSwitchingScene = false;
                EndLoading();
            }
            // 공통 로더가 없는 경우 Stage4_Start의 자동 진입이 주방 로드를 이어받는다.
            if (startChapter && SceneManager.GetActiveScene().name == "Kitchen") yield return StartWhenReady();
        }
    }
}
