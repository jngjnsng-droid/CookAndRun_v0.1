using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using CookAndRun.Progression;
using Flow=CookAndRun.Progression.GameFlowController;

namespace CookAndRun.Delivery
{
    /// <summary>기존 씬 왕복 관리자. 실제 0번 단일 튜토리얼과 본편 세 주문을 구분해 보존하며 시간/돈은 A에 위임한다.</summary>
    public sealed class Stage1Run : MonoBehaviour
    {
        public static Stage1Run Instance {get;private set;}
        public TutorialDeliveryData recipeSource;
        /// <summary>B 시작 씬 담당이 새 회차 전에 연결. null은 기존 아파트/튜토리얼 유지. 주방 왕복 중 바꾸지 않는다.</summary>
        public DeliveryStageData stageData;
        /// <summary>프론트 읽기: 현재 배달 스테이지 번호. 시간/정산 변경 요청은 Flow를 사용한다.</summary>
        public int StageNumber => IsStudio?5:stageNumber == 4 || stageData == null ? stageNumber : stageData.stageNumber;
        /// <summary>프론트/B 읽기: 내부 다섯 집 슬롯을 실제 주소로 변환한다. 범위 밖은 빈 문자열.</summary>
        public string Address(int slot) => slot<0 || slot>=(IsStudio?3:5)?"":stageData!=null?stageData.addresses[slot]:(101+slot).ToString();
        /// <summary>화면 읽기: 실제 주소에 스테이지별 표시 단위를 붙인다. 주문/판정에는 원래 주소를 사용한다.</summary>
        public string DestinationLabel(string address)
        {
            if (IsStudio && int.TryParse(address, out int room) && room >= 101 && room <= 103)
                return $"제{room - 100}대기실";
            return IsSchool?SchoolOrderWording.Destination(address):address+(stageData!=null?"번지":"호");
        }
        [Tooltip("실제 0번 전용 주문. 본편 recipeSource와 분리해 튜토리얼 음료 변경이 본편에 전파되지 않게 한다.")]
        public TutorialDeliveryData tutorialSource;
        /// <summary>0번 주문/표시 연결 담당이 읽는 튜토리얼 전용 데이터. 기존 연결이 없을 때만 종전 원본을 사용한다.</summary>
        public TutorialDeliveryData TutorialSource => tutorialSource!=null?tutorialSource:recipeSource;
        [Tooltip("원 단위 기존 수익 데이터. 실제 주문 3개 정산 후 모두 정확하게 배달했을 때만 클리어.")]
        public int revenueTarget=20000, orderReward=8000;
        [Tooltip("배달 연습 회차에서만 true. 주문에 맞는 연습용 봉투를 미리 지급한다.")]
        public bool practiceMode;
        [Tooltip("시작 씬이 지정하는 본편 단계. 기존 씬은 1, 학교 씬은 2. 튜토리얼은 A의 실제 0번을 우선한다.")]
        public int stageNumber=1;
        /// <summary>프론트/B 읽기: 현재 학교 단계 여부. 주문·씬·표시를 선택할 때 사용하며 A 세션은 직접 변경하지 않는다.</summary>
        public bool IsSchool => !IsTutorial && stageNumber==2;
        /// <summary>결승의 주문·영수증·배달 담당 읽기. A가 시작한 현재 회차가 5번일 때만 true다.</summary>
        public bool IsStudio => Flow.Instance != null && Flow.Instance.HasRun && Flow.Instance.Session.ChapterNumber == 5;
        /// <summary>학교 B 담당: 같은 시도의 주방 왕복 동안 순찰 위치/방향을 보존한다. 새 시도에서만 null로 초기화한다.</summary>
        public SchoolPatrol SchoolPatrol {get;set;}
        /// <summary>학교 프론트가 읽고 확인 버튼에서 기록하는 회차별 도착 안내. 주방 왕복에는 유지, 재도전에는 초기화한다.</summary>
        public bool SchoolBriefingSeen {get;set;}
        /// <summary>학교 프론트의 조리 설명 확인 여부. 같은 회차 왕복에는 유지하고 재도전 때만 초기화한다.</summary>
        public bool SchoolCookingBriefingSeen {get;set;}
        /// <summary>주문 조회/포장 메모가 공유하는 0 기반 조회 탭. 전달 대상이나 정산에는 사용하지 않는다.</summary>
        public int ViewedOrderIndex {get;set;}
        readonly System.Collections.Generic.Dictionary<string,string> bagNotes=new System.Collections.Generic.Dictionary<string,string>();
        /// <summary>포장 창에서 0 기반 배달지 슬롯의 실제 ID를 읽는다. 범위 밖은 빈 문자열이다.</summary>
        public string BagNoteDestination(int slot)
        {
            // 튜토리얼 주택은 오프닝/씬 전환에서 주문 묶음이 아직 만들어지지 않아도 고정이다.
            if (IsTutorial) return slot == 0 ? TutorialSource?.order?.destinationId ?? "" : "";
            if (StageNumber == 4)
                return Batch != null && slot >= 0 && slot < Batch.OrderIds.Length
                    ? Batch.Delivery.ReadOrder(Batch.OrderIds[slot]).destinationId : "";
            return Address(slot);
        }
        /// <summary>포장 메모 프론트가 실제 배달지 ID의 표시 이름을 읽는다. 공원은 주문번호를 보여준다.</summary>
        public string BagNoteLabel(string destination)
        {
            if (IsTutorial) return "주택";
            if (StageNumber != 4) return DestinationLabel(destination);
            int index = Array.FindIndex(Batch.OrderIds, id => Batch.Delivery.ReadOrder(id).destinationId == destination);
            return index >= 0 ? $"주문 {index + 1}" : "";
        }
        /// <summary>프론트 포장 버튼이 새 봉투에 붙이는 수동 배달지 메모. id는 실제 봉투 ID, destination은 배달지 ID 또는 null(해제)이다.
        /// 주문 일치 여부를 판정하지 않으며 음식/정산을 바꾸지 않는다. 새 회차에는 삭제한다.</summary>
        public void SetBagNote(string id,string destination) {
            if(string.IsNullOrEmpty(id))return;
            if(destination==null){bagNotes.Remove(id);return;}
            if (Enumerable.Range(0, 5).Any(slot => BagNoteDestination(slot) == destination)) bagNotes[id] = destination;
        }
        /// <summary>가방/포장 표시가 열릴 때 읽는 수동 메모. 없으면 빈 문자열이며 정답/전달 대상은 뜻하지 않는다.</summary>
        public string ReadBagNote(string id) => id != null && bagNotes.TryGetValue(id, out var destination)
            ? BagNoteLabel(destination) : "";
        public Stage1HUD hud;
        [Header("스테이지별 기존 배달 씬")]
        public string tutorialDeliveryScene = "Tutorial_delivery", stage1DeliveryScene = "Stage1_Delivery";
        /// <summary>출발/재도전 버튼 담당 읽기: 0번 튜토리얼, 1번 아파트, stageData의 본편 배달 씬 이름.
        /// 3번·5번 연습은 _Practice 씬을 사용하며, 4번 연습은 본편 공원 씬을 공유한다.</summary>
        public string DeliveryScene => IsStudio ? "Stage5_Delivery"+(practiceMode?"_Practice":"") : IsTutorial ? tutorialDeliveryScene : IsSchool ? "Stage2_Delivery" :
            stageData != null ? stageData.deliveryScene + (practiceMode && StageNumber == 3 ? "_Practice" : "") : stage1DeliveryScene;
        /// <summary>표시/조리/B 담당 읽기: 실제 진행 모델의 0번 여부. 상태 변경은 A 또는 아래 진행 요청을 사용한다.</summary>
        public bool IsTutorial => Flow.Instance != null && Flow.Instance.TutorialMode;
        /// <summary>튜토리얼 B가 읽고 호출 수락 때 갱신하는 실제 벨/노크 기록. 같은 단계 왕복에서 보존한다.</summary>
        public DeliveryAction TutorialCalls { get; private set; }
        /// <summary>튜토리얼 화면 재연결 시 읽는 반응 확인 여부. OnDisable/씬 왕복으로 초기화하지 않는다.</summary>
        public bool TutorialResultAcknowledged { get; private set; }
        /// <summary>B 표시/콜백 담당 읽기: 명시적 재시도마다 증가. 씬 시작에 저장하고 이전 세대 콜백은 무시한다.</summary>
        public int TutorialDeliveryGeneration { get; private set; }
        /// <summary>안내 담당 읽기: 실제 영수증 요청 확인 여부. 메뉴 취소/씬 왕복/배달 재시도에 보존하고 새 튜토리얼에서 초기화한다.</summary>
        public bool TutorialRequestsRead { get; private set; }
        TutorialDeliveryCheckpoint tutorialCheckpoint;
        bool retryingTutorial;
        /// <summary>결과 표시 담당 읽기: 정확한 음식의 실패이며 실제 봉투 체크포인트가 있을 때만 배달 재시도가 가능하다.</summary>
        public bool CanRetryDeliveryOnly => IsTutorial && tutorialCheckpoint!=null && tutorialCheckpoint.CanRestore(Batch?.Delivery);
        public Stage1Batch Batch {get;private set;}
        public int SelectedOrder {get;set;}
        public int UnlockedStage {get;private set;}=1;
        public bool Ended {get;private set;}
        /// <summary>B 표현 읽기: 회차 소유 줄다리기. 씬 왕복에서 보존, 재도전 때만 교체. 변경 요청은 Flow 경유다.</summary>
        public NeighborhoodTugState Tug => Flow.EnsureExists().Session.Stage3Tug;
        public float? ReturnPositionX {get;set;}
        // 공원 씬 왕복은 배달·포박 경과 시간과 복귀 위치를 유지한다. 도주는 Session이 보관한다.
        internal bool RivalDeliveryAttemptStarted { get; set; }
        internal float RivalApproachElapsed { get; set; }
        internal float RivalSeparationElapsed { get; set; }
        internal bool RivalBagHandedOff { get; set; }
        internal Vector2? RivalBoundPosition { get; set; }
        internal float RivalBoundElapsed { get; set; }
        internal float? RivalReturnX { get; set; }
        internal int RivalDeliveryStop { get; set; } = -1;
        public int AttemptToken => Flow.EnsureExists().Session.RunId;
        /// <summary>현재 Kitchen 연결 담당이 등록하고 OnDisable에서 해제한다. 출발 전에 실제 포장 봉투를 인계한다.
        /// true면 출발 가능, false면 현재 씬을 유지한다. 씬 이동/시간 차감은 이 콜백에서 하지 않는다.</summary>
        public Func<bool> PrepareDeparture {get;set;}
        bool started;
        int practiceSerial;
        readonly System.Collections.Generic.HashSet<string> receivedBagIds=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        /// <summary>UI는 OnEnable에서 구독, OnDisable에서 해제한다. 구독 직후 Batch/Session을 읽고 금액을 별도 가산하지 않는다.</summary>
        public event Action Changed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterStage4Run()
        {
            GameplayLoadingBridge.RunReset -= CreateStage4Run;
            GameplayLoadingBridge.RunReset += CreateStage4Run;
        }

        static void CreateStage4Run()
        {
            if (Instance != null || !GameplayLoadingBridge.HasBusinessRun || GameplayLoadingBridge.CurrentChapterNumber != 4) return;
            var template = Resources.Load<Stage1Run>("Stage4Sabotage/Stage4Run");
            if (template == null)
            {
                Debug.LogError("Stage 4 주문·배달 프리팹이 없습니다.");
                return;
            }

            var run = Instantiate(template);
            if (!Flow.Instance.IsDeliveryPractice) return;

            // 배달 씬 컨트롤러가 열리기 전에 실제 주문과 연습 봉투를 준비한다.
            run.practiceMode = true;
            run.EnsureStarted();
        }

        void Awake()
        {
            if(Instance!=null && Instance!=this) {Destroy(gameObject);return;}
            Instance=this;DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded+=OnLoaded;
        }
        System.Collections.IEnumerator Start()
        {
            while (Flow.EnsureExists().IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive ||
                (SceneManager.GetActiveScene().name == "Stage5_Start" && !Flow.Instance.Stage5Mode)) yield return null;
            EnsureStarted();
        }
        void OnLoaded(Scene s,LoadSceneMode m)
        {
            if(s.name=="Stage_Select") {Destroy(gameObject);return;}
            if((s.name=="MainMenuScene" || s.name=="MainPlay") && (Flow.Instance==null || !Flow.Instance.HasRun)) {Destroy(gameObject);return;}
            if(hud!=null)hud.CloseOrders();
        }
        /// <summary>STAGE1 씬 시작 담당이 한 번 호출한다. 기존 인스턴스는 주문/시간을 초기화하지 않는다.</summary>
        public void EnsureStarted()
        {
            if(started)return;
            var f=Flow.EnsureExists();
            if(f.IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive)return;
            if (SceneManager.GetActiveScene().name == "Stage5_Delivery_Practice")
            {
                if (!f.Stage5Mode && !f.StartStudioDeliveryPractice()) return;
                practiceMode = true;
            }
            // 오프닝 씬에 저장된 Run은 5번 회차가 준비되기 전에 1번 회차를 만들면 안 된다.
            if(SceneManager.GetActiveScene().name=="Stage5_Start" && !f.Stage5Mode)return;
            if(stageData!=null)revenueTarget=stageData.revenueTarget;
            if(SceneManager.GetActiveScene().name=="Stage4_Start" && !f.IsStage3OpeningPending && !practiceMode)return;
            if(SceneManager.GetActiveScene().name=="Stage3_Start" && !f.IsStage3OpeningPending && !practiceMode)return;
            if(SceneManager.GetActiveScene().name=="Stage2_Start" && !f.IsStage2OpeningPending)return;
            bool preparedStage4 = StageNumber == 4 && f.Stage1Mode && f.Session.ChapterNumber == 4;
            if(!preparedStage4 && !IsStudio && !f.TutorialMode && !f.IsStage2OpeningPending && !f.IsStage3OpeningPending && !(stageNumber==2?f.StartStage2Session(revenueTarget):f.StartDeliveryStageSession(StageNumber,revenueTarget,stageData!=null && practiceMode)))return;
            started=true;f.ChapterEnded+=OnEnded;f.Stage1OpeningCompleting+=PrepareOpeningOrders;f.Stage2OpeningCompleting+=PrepareOpeningOrders;f.Stage3OpeningCompleting+=PrepareOpeningOrders;f.Stage5OpeningCompleted+=PrepareOpeningOrders;
            FreshAttempt();
        }
        void FreshAttempt()
        {
            Ended=false;SelectedOrder=0;ReturnPositionX=null;receivedBagIds.Clear();SchoolPatrol=null;SchoolBriefingSeen=false;
            SchoolCookingBriefingSeen=false;ViewedOrderIndex=0;bagNotes.Clear();
            ResetRivalEncounter();
            Batch=new Stage1Batch(unchecked(Environment.TickCount+AttemptToken),AttemptToken.ToString());
            TutorialCalls=DeliveryAction.None;
            TutorialResultAcknowledged=false;
            TutorialDeliveryGeneration++;TutorialRequestsRead=false;tutorialCheckpoint=null;retryingTutorial=false;
            if(IsTutorial)Batch.InitializeTutorial(TutorialSource.order);
            else if(stageData!=null) {
                if(StageNumber!=4 || !Flow.Instance.IsStage3OpeningPending) PrepareStageDataOrders();
            }
            else if(!Flow.EnsureExists().IsStage1OpeningPending && !Flow.Instance.IsStage2OpeningPending && !Flow.Instance.IsStage3OpeningPending)NextBatch();
        }
        void PrepareStageDataOrders()
        {
            bool initialized = StageNumber == 4
                ? Batch.InitializeStage4(stageData.orders, stageData.addresses, stageData.residentIds)
                : Batch.InitializeNeighborhood(stageData.NeighborhoodProfiles(), stageData.addresses);
            if (!initialized) throw new InvalidOperationException($"스테이지 {StageNumber} 주문 데이터 오류");
            if(practiceMode)SupplyPracticeBags();
            NotifyChanged();
        }
        // A가 현재 회차의 연출 완료 요청을 수락한 뒤에만 첫 주문을 준비한다.
        // 5번 Run이 시작 씬에 먼저 배치되어 있어도 오프닝 완료 때 준비한다. 주방 진입 후 중복 생성하지 않는다.
        // 프론트는 Run의 주문 데이터를 직접 변경하지 않고 A에 완료를 요청한다.
        void PrepareOpeningOrders()
        {
            if(started && !Ended && !IsTutorial && Batch!=null && Batch.BatchNumber==0) {
                if(StageNumber==4 && stageData!=null)PrepareStageDataOrders();
                else NextBatch();
            }
        }
        /// <summary>모든 주문 결과 확인 후 호출한다. 남은 음식 봉투·금액·시간을 유지하고 새 주문 ID를 발급한다.</summary>
        public bool NextBatch()
        {
            if(IsTutorial || Ended || Flow.Instance.IsEndingPending || stageData!=null || recipeSource==null)return false;
            var recipe=recipeSource.order.expected;
            if(!(IsStudio?Batch.InitializeStudio(recipe,orderReward):Batch.Next(recipe,orderReward,IsSchool)))return false;
            SelectedOrder=0;ViewedOrderIndex=0;
            if(practiceMode)SupplyPracticeBags();
            NotifyChanged();return true;
        }
        void SupplyPracticeBags()
        {
            foreach(var id in Batch.OrderIds) Batch.Delivery.AddBag(new Bag {
                id=IsStudio?id:$"연습-{AttemptToken}-{++practiceSerial}",contents=Batch.Delivery.ReadOrder(id).expected});
        }
        /// <summary>요리팀 포장 완료 연결: 실제 구성과 고유 봉투 ID, 포장 시작 당시 AttemptToken을 전달.
        /// true일 때만 요리팀에서 보관함 제거를 확정한다. 재도전 이전/종료/중복/잘못된 봉투는 false로 무소비.
        /// 요리팀이 모든 재료 차감을 준비한 뒤 동기 호출하고, 성공 뒤에만 포장 연출을 한다.</summary>
        public bool TryReceiveCookedBag(Bag bag,int attemptToken)
        {
            if(!started || Ended || attemptToken!=AttemptToken || !Flow.Instance.CanAcceptActions || bag==null || Batch.Delivery.BagCount>=5 || receivedBagIds.Contains(bag.id))return false;
            bool accepted=Batch.Delivery.AddBag(bag);if(accepted) {receivedBagIds.Add(bag.id);NotifyChanged();}return accepted;
        }
        /// <summary>배달 Controller 원자적 수락 콜백. 음식/행동/호수 감액을 A의 최대비율 정산에 단 한 번 전달한다.</summary>
        public bool Settle(DeliveryResult result,int room,int token)
        {
            if(IsTutorial || Ended || token!=AttemptToken)return false;
            var order=Batch.Delivery.ReadOrder(result.OrderId);var bag=Batch.Delivery.ReadBag(result.BagId);
            if(order==null || bag==null)return false;
            string destination = result.ActualRecipientId != null ? order.destinationId : Address(room-101);
            int penalty = result.WrongRecipient ? 100 : Stage1Batch.Penalty(order, bag, result.Actions, destination);
            var violations=new System.Collections.Generic.List<OrderViolation>();
            if(penalty>0)violations.Add(new OrderViolation("DELIVERY_REQUEST",penalty));
            if(result.PaymentPenaltyPercent>0)violations.Add(new OrderViolation("CASH_CHANGE",result.PaymentPenaltyPercent));
            var outcome=new OrderOutcome(token,Flow.Instance.Session.ChapterNumber,order.orderId,order.displayPrice,violations);
            return IsStudio?Flow.Instance.TrySettleStudioOrder(room-100,outcome):Flow.Instance.TrySettleStage1Order(outcome);
        }
        void ResetRivalEncounter()
        {
            RivalDeliveryAttemptStarted = false;
            RivalApproachElapsed = 0;
            RivalSeparationElapsed = 0;
            RivalBagHandedOff = false;
            RivalBoundPosition = null;
            RivalBoundElapsed = 0;
            RivalReturnX = null;
            RivalDeliveryStop = -1;
        }
        void OnEnded(ChapterResult result)
        {
            if(!started || !Flow.Instance.Stage1Mode)return;
            Ended=true;
            ResetRivalEncounter();
            foreach(var id in Batch.Delivery.BagIds)Batch.Delivery.RemoveBag(id);
            if(result.Passed)UnlockedStage=Math.Min(3,Math.Max(UnlockedStage,result.ChapterNumber+1));
            NotifyChanged();
        }
        /// <summary>호환용 자동 마감 요청. 세 주문 처리 후 마감을 수락하면 true이며 전부 정확할 때만 클리어 확인을 준비한다.
        /// 미달/이미 종료면 false. 통과 여부는 A의 LastResult.Passed를 읽는다. 버튼에서는 호출하지 않는다.</summary>
        public bool Clear() => !Ended && (StageNumber==4?Flow.Instance.TryClearStage4():StageNumber==3?Flow.Instance.TryClearStage3():IsSchool?Flow.Instance.TryClearStage2():Flow.Instance.TryClearStage1());
        /// <summary>현재 본편 단계를 재도전한다. A가 보유 재화를 유지하고 시도 수익/주문/시간을 초기화한다. 이전 콜백은 토큰으로 거부한다.</summary>
        public void Retry()
        {
            if(!Ended)return;
            if(IsStudio)
            {
                if(Flow.Instance.Session.LastResult?.Passed == false) Flow.Instance.RetryCurrentStage();
                return;
            }
            if(!Flow.Instance.RetryStage1())return;
            FreshAttempt();Flow.Instance.LoadGameplayScene(practiceMode?DeliveryScene:"Kitchen");
        }
        /// <summary>저장된 이동 버튼 연결. 씬 왕복에서 주문·가방·시간은 보존하며 로딩만 타이머에서 제외한다.</summary>
        public bool Travel(string scene)
        {
            if(Ended || !Flow.Instance.CanAcceptActions || Flow.Instance.Session.Stage4EarlyClearRequested)return false;
            if((stageData!=null || IsStudio) && practiceMode && scene!=DeliveryScene)return Flow.Instance.ReturnToStageSelection();
            if(GameplayLoadingBridge.IsKitchenScene(SceneManager.GetActiveScene().name) && !GameplayLoadingBridge.IsKitchenScene(scene) && scene!="Making_Burger" && scene!=DeliveryScene)return false;
            if(scene==DeliveryScene && GameplayLoadingBridge.IsKitchenScene(SceneManager.GetActiveScene().name) && !practiceMode) {
                if(PrepareDeparture==null || !PrepareDeparture() || Batch.Delivery.BagCount==0)return false;
            }
            return Flow.Instance.LoadGameplayScene(scene);
        }
        /// <summary>튜토리얼 B가 유효 호출 직후 요청한다. 단위는 행동 비트이며, 본편/잘못된 행동은 무시한다.</summary>
        public void RecordTutorialCall(DeliveryAction action)
        {
            if(IsTutorial && (action==DeliveryAction.Bell || action==DeliveryAction.Knock))TutorialCalls|=action;
        }
        /// <summary>B 안내가 영수증 상세 요청을 실제 표시한 뒤 호출. 인자/반환 없음. 본편은 무시하고 주문/음식을 변경하지 않는다.</summary>
        public void MarkTutorialRequestsRead() { if(IsTutorial)TutorialRequestsRead=true; }
        /// <summary>B 원자적 전달 수락 콜백: 소비 전 실제 주문과 선택 봉투를 복사하고 A에 결과를 보고한다.
        /// 세대는 씬 시작 값. 오래된 콜백/중복/본편은 false로 무소비. 보상 지급 없음.</summary>
        public bool AcceptTutorialDelivery(DeliveryResult result,int generation)
        {
            if(result==null || !IsTutorial || retryingTutorial || generation!=TutorialDeliveryGeneration)return false;
            var order=Batch.Delivery.ReadOrder(result.OrderId);var bag=Batch.Delivery.ReadBag(result.BagId);
            if(order==null || bag==null)return false;
            var checkpoint=new TutorialDeliveryCheckpoint(order,bag);
            if(!Flow.Instance.ReportTutorialDelivery(AttemptToken,result.Success))return false;
            tutorialCheckpoint=checkpoint;return true;
        }
        /// <summary>튜토리얼 반응 확인 뒤 복귀 버튼 담당이 한 번 호출. 공유 세션의 실제 성공과 A의 반응 종료를 확인한다.
        /// 성공하면 스테이지 선택 화면을 연다. 본편 초기 주문/180초는 1번 선택 때 시작한다. 실패/중복/로딩 중은 false.</summary>
        public bool CompleteTutorial()
        {
            if(!IsTutorial || !TutorialResultAcknowledged || Batch.Delivery.GetResult(Batch.OrderIds[0])?.Success!=true ||
                !Flow.Instance.CompleteTutorialStage(AttemptToken,revenueTarget))return false;
            return true;
        }
        /// <summary>0번 결과 버튼 담당이 확인된 실패에서 한 번 호출. 실제 음식 일치+체크포인트가 있으면 실제 봉투만
        /// 한 번 복원해 기존 배달 시작 씬, 음식 오류면 봉투 복원 없이 Kitchen으로 이동한다. 시간/재화/회차는 유지한다.
        /// 성공/본편/정지/중복/미등록 씬은 false. 메뉴 닫기나 일반 씬 재진입에서는 호출하지 않는다.</summary>
        public bool RetryTutorialDelivery()
        {
            if(!IsTutorial || retryingTutorial || !TutorialResultAcknowledged || Batch.Delivery.GetResult(Batch.OrderIds[0])?.Success!=false ||
                !Flow.Instance.CanAcceptActions || Flow.Instance.IsSwitchingScene || GameplayLoadingBridge.IsTransitionActive)return false;
            bool deliveryOnly=CanRetryDeliveryOnly;
            string destination=deliveryOnly?DeliveryScene:"Kitchen";
            if(!Application.CanStreamedLevelBeLoaded(destination))return false;
            retryingTutorial=true;
            bool prepared=deliveryOnly?
                tutorialCheckpoint.TryRestore(Batch.Delivery,()=>Flow.Instance.PrepareTutorialRetry(AttemptToken,true)):
                Flow.Instance.PrepareTutorialRetry(AttemptToken) && Batch.Delivery.ReopenFailedTutorialOrder(Batch.OrderIds[0]);
            if(!prepared){retryingTutorial=false;return false;}
            TutorialDeliveryGeneration++;TutorialCalls=DeliveryAction.None;TutorialResultAcknowledged=false;
            ReturnPositionX=null;tutorialCheckpoint=null;
            bool loaded=Flow.Instance.LoadGameplayScene(destination);
            retryingTutorial=false;NotifyChanged();return loaded;
        }
        /// <summary>B가 NPC 반응 종료 후 확인 버튼에서 호출. 실제 저장된 결과와 A 반응 단계를 검증하고 확인 여부를 보존한다.
        /// 결과 없음/정지/중복 확인은 false. 단계 전환은 이후 복귀 버튼에서 요청한다.</summary>
        public bool AcknowledgeTutorialResult()
        {
            if(!IsTutorial || TutorialResultAcknowledged || Batch.Delivery.GetResult(Batch.OrderIds[0])==null ||
                !Flow.Instance.TryFinishCustomerReaction())return false;
            TutorialResultAcknowledged=true;return true;
        }
        public void NotifyChanged()
        {
            if(Changed==null)return;
            foreach(Action listener in Changed.GetInvocationList())try{listener();}catch(Exception error){Debug.LogException(error,this);}
        }
        void OnDestroy()
        {
            if(Instance!=this)return;
            if(Flow.Instance!=null) {Flow.Instance.ChapterEnded-=OnEnded;Flow.Instance.Stage1OpeningCompleting-=PrepareOpeningOrders;Flow.Instance.Stage2OpeningCompleting-=PrepareOpeningOrders;Flow.Instance.Stage3OpeningCompleting-=PrepareOpeningOrders;Flow.Instance.Stage5OpeningCompleted-=PrepareOpeningOrders;}
            SceneManager.sceneLoaded-=OnLoaded;Instance=null;
        }
    }
}
