using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;

namespace CookAndRun.Progression
{
    /// <summary>
    /// A가 단독 관리하는 진행·재화 계산 모델. Unity 메인 스레드에서 사용한다.
    /// 프론트/B는 프로퍼티를 읽고, 변경 요청은 GameFlowController를 통해 보낸다.
    /// 아래 변경 함수를 직접 호출하면 관리자 이벤트/씬 전환/주문 단계 처리가 누락될 수 있다.
    /// 화면이나 오브젝트에는 붙이지 않는 일반 C# 클래스다.
    /// </summary>
    public sealed class GameSession
    {
        private static int nextRunId;
        private readonly long initialWallet;
        private readonly bool allowNegativeWallet;
        private readonly ChapterRules[] rules;
        private readonly List<OrderSettlement> settledOrders = new List<OrderSettlement>();
        private readonly HashSet<string> settledOrderIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> purchases = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string,int> appliedLevels = new Dictionary<string,int>(StringComparer.Ordinal);
        private readonly ReadOnlyCollection<OrderSettlement> readOnlyOrders;
        private long chapterStartWallet;
        private long baseRewardTotal;
        private long discountTotal;
        private long changeLossTotal;

        /// <summary>표시할 단계. 일시정지는 별도 IsPaused, 로딩은 LoadingDepth/관리자 IsSwitchingScene으로 확인한다.</summary>
        public SessionState State { get; private set; }
        /// <summary>현재 챕터 번호(CH 1~5). 프론트의 챕터 제목에 사용한다.</summary>
        public int ChapterNumber { get; private set; }
        /// <summary>남은 영업 시간(초). 표시할 때만 올림하여 분:초로 변환하고 실제 값은 변경하지 않는다.</summary>
        public double RemainingSeconds { get; private set; }
        /// <summary>표시 담당: 현재 스테이지에서 실제 진행된 영업 시간(초). 정지/로딩은 제외하며 제한 없는 0번에서도 같은 A 시계로 누적한다.</summary>
        public double ElapsedSeconds { get; private set; }
        /// <summary>결승 HUD/B 담당 읽기. 현재 회차의 방·방해·회복 상태. 다른 스테이지에서는 null이다. 상태 변경은 GameFlowController에 요청한다.</summary>
        public Stage5DeliveryRace StudioRace { get; private set; }
        /// <summary>5번 표시 담당 읽기: 현재 회차의 직원·심판 상태. 다른 단계/미설정 회차는 null. 변경은 Flow로 요청한다.</summary>
        public Stage5KitchenFoulState KitchenFoul { get; private set; }
        /// <summary>5번 NPC/게이지 읽기: 도움과 제재를 반영한 사장 진행 초. 플레이어 경과 시간으로 대체하지 않는다.</summary>
        public double RivalElapsedSeconds { get; private set; }
        /// <summary>결승 HUD 담당 읽기. 도움/제재를 반영한 사장 진행 초로 계산한 게이지(0~1). Changed 구독 후 표시만 갱신한다.</summary>
        public double RivalProgress01 => StudioRace == null ? 0 : Math.Min(1, RivalElapsedSeconds / (RivalCookingSeconds + RivalDeliverySeconds));
        /// <summary>A가 5번 회차 시작 직후 설정한다. 첫 출현/재출현은 영업 초, multiplier는 1보다 큰 배율이다.
        /// duration은 기존 연결 호환용으로 무시한다. 직원은 신고 수락 또는 사장 조리 종료까지 계속 돕는다.
        /// 프론트는 직접 호출하지 않는다. 다른 단계/이미 진행한 회차는 false, 잘못된 수치는 구성 예외다.</summary>
        public bool ConfigureKitchenFouls(double firstDelay, double duration, double interval, double multiplier)
        {
            if (StudioRace == null || ElapsedSeconds != 0 || RivalElapsedSeconds != 0) return false;
            KitchenFoul = new Stage5KitchenFoulState(firstDelay, duration, interval, multiplier); return true;
        }
        /// <summary>A가 Flow의 같은 프레임 직접 목격 검사 후 현재 회차·출현 번호로 한 번 호출한다.
        /// approachSeconds는 심판 이동 거리/속도로 계산한 영업 초(생략 시 호환용 2초)이며 0 이하/비유한 값은 false다.
        /// 첫 조리 도움 신고만 true. 프론트는 직접 호출하면 목격 검사/Changed 알림이 누락되므로 Flow를 사용한다.</summary>
        public bool TryReportKitchenFoul(int runId, int incidentId, double approachSeconds = Stage5KitchenFoulState.RefereeSeconds) => CanAcceptActions && runId == RunId &&
            KitchenFoul != null && KitchenFoul.TryReport(incidentId, approachSeconds);
        /// <summary>결승 HUD 담당 읽기. 사장 조리 구간의 기본 진행 목표 초. 실제 영업 소요 시간은 도움/제재에 따라 달라진다.</summary>
        public double RivalCookingSeconds { get; private set; } = 108;
        /// <summary>결승 HUD 담당 읽기. 사장 배달 구간의 기본 진행 목표 초. 두 구간의 합은 게이지 100% 기준이며 실제 영업 도달 시각은 아니다.</summary>
        public double RivalDeliverySeconds { get; private set; } = 72;

        /// <summary>A가 결승 회차 시작 전 주방/배달 소요 시간(초)을 설정한다. 준비 상태와 유한한 양수만 허용하고 실패 시 false를 반환한다.</summary>
        public bool ConfigureRivalTiming(double cookingSeconds, double deliverySeconds)
        {
            if (State != SessionState.Ready || !(cookingSeconds > 0) || !(deliverySeconds > 0) ||
                double.IsInfinity(cookingSeconds + deliverySeconds)) return false;
            RivalCookingSeconds = cookingSeconds;
            RivalDeliverySeconds = deliverySeconds;
            if (ChapterNumber == 5) StudioRace = new Stage5DeliveryRace(cookingSeconds + deliverySeconds);
            return true;
        }
        /// <summary>현재 보유금(원). 상점에서 사용하며 음수가 될 수 있다.</summary>
        public long Wallet { get; private set; }
        /// <summary>이번 챕터의 정산 수익(원). 통과 기준이며 상점 구매로 줄어들지 않는다.</summary>
        public long ChapterRevenue { get; private set; }
        /// <summary>정산이 확정된 주문 수. 시간 종료 당시 미완료 주문은 포함하지 않는다.</summary>
        public int CompletedOrders => settledOrders.Count;
        /// <summary>모든 요청을 지키고 결제/시간 페널티가 없는 완료 주문 수.</summary>
        public int AccurateOrders { get; private set; }
        /// <summary>프론트/B 읽기: 1~4번 최소 성공 건수 모드에서 남은 주문을 모두 성공해도 통과할 수 없는지 여부.
        /// 두 번째 실패 정산 뒤 Flow가 마감한다. 화면은 직접 종료·정산하지 않고 LastResult/ChapterEnded를 읽는다.</summary>
        public bool OrderSuccessTargetUnreachable => ChapterNumber>=1 && ChapterNumber<=4 &&
            CurrentRules.CompletedOrderTarget>0 && CurrentRules.RequiredAccurateOrders<CurrentRules.CompletedOrderTarget &&
            CompletedOrders-AccurateOrders>CurrentRules.CompletedOrderTarget-CurrentRules.RequiredAccurateOrders;
        /// <summary>배달 결과 담당 읽기: 1~4번에서 최소 성공 건수를 채웠고 남은 주문을 선택할 수 있는 상태다.
        /// 새 결과 창과 Changed 알림에서 읽고, 종료 요청은 GameFlowController를 사용한다.</summary>
        public bool CanChooseEarlyClear => CanAcceptActions && ChapterNumber >= 1 && ChapterNumber <= 4 &&
            CurrentRules.RequiredAccurateOrders > 0 && AccurateOrders >= CurrentRules.RequiredAccurateOrders &&
            CompletedOrders < CurrentRules.CompletedOrderTarget && !Stage4EarlyClearRequested;
        /// <summary>0~100 범위의 정확도. 소수점 표시는 프론트가 정하되 통과 여부는 LastResult.Passed를 읽는다.</summary>
        public double AccuracyPercent => CompletedOrders == 0 ? 0 : 100.0 * AccurateOrders / CompletedOrders;
        /// <summary>프론트 일시정지 패널 표시 기준. 변경은 관리자 SetPaused를 사용한다.</summary>
        public bool IsPaused { get; private set; }
        /// <summary>아직 끝나지 않은 로딩 수. 0보다 크면 영업 타이머가 멈춘다.</summary>
        public int LoadingDepth { get; private set; }
        /// <summary>모델 내부의 입력 허용 조건. 프론트/B는 씬 전환까지 확인하는 관리자 CanAcceptActions를 사용한다.</summary>
        public bool CanAcceptActions => State == SessionState.Playing && !IsPaused && LoadingDepth == 0 && (!CurrentRules.HasTimeLimit || RemainingSeconds > 0);
        /// <summary>챕터 종료 후 확정된 결과. 종료 전/다음 챕터 준비 후에는 null이므로 먼저 확인한다.</summary>
        public ChapterResult LastResult { get; private set; }
        /// <summary>회차 식별자. B는 주문 생성 시 보관하고 완료 시 OrderOutcome에 그대로 전달한다.</summary>
        public int RunId { get; private set; }
        /// <summary>B 표시 읽기: 현재 회차 조우/쟁탈 상태. 변경은 GameFlowController를 통한다.</summary>
        public NeighborhoodTugState Stage3Tug {get;private set;}
        /// <summary>B 공원 표시용 현재 회차 도주 위치·방향·점프 높이. 씬 왕복 때 읽고 도주 시작·갱신은 Flow를 호출한다.</summary>
        public NeighborhoodTugState Stage4CourierChase {get;private set;}
        /// <summary>B 공원 표시 읽기: 현재 회차의 경쟁사 직원 포박 여부. 변경은 Flow를 호출한다.</summary>
        public bool Stage4CourierBound { get; private set; }
        /// <summary>B 공원 읽기: 남은 주문을 건너뛰고 직원 포획으로 진행하기로 확정했다. 새 화면 또는 Changed에서 읽는다.</summary>
        public bool Stage4EarlyClearRequested { get; private set; }
        /// <summary>B 공원 안내 읽기: 주문 처리를 마쳤고 포획이 남아 있는지 읽는다. Changed 구독 직후와 새 화면에서 읽고 비활성화 시 해제한다.</summary>
        public bool Stage4AwaitingCourierCapture => State == SessionState.Playing && ChapterNumber == 4 &&
            (Stage4EarlyClearRequested || CompletedOrders >= 3) && (CurrentRules.CompletedOrderTarget > 0
                ? AccurateOrders >= CurrentRules.RequiredAccurateOrders : AccurateOrders == CompletedOrders) && !Stage4CourierBound;
        /// <summary>현재 챕터의 목표 수익/제한 시간/정확도 기준. 안내 텍스트에 사용한다.</summary>
        public ChapterRules CurrentRules => rules[ChapterNumber - rules[0].ChapterNumber];
        /// <summary>이번 챕터의 읽기 전용 영수증 목록. OrderSettled 시 마지막 항목을 읽어 배달 결과를 표시한다.</summary>
        public IReadOnlyList<OrderSettlement> SettledOrders => readOnlyOrders;

        /// <summary>A 저장 담당이 읽는 상품 ID별 현재 구매 단계의 읽기 전용 뷰. 변경은 GameFlowController.TryBuy를 사용한다.</summary>
        public IReadOnlyDictionary<string,int> PurchaseLevels => new ReadOnlyDictionary<string,int>(purchases);
        public GameSession(long initialWallet = 0, bool allowNegativeWallet = true, ChapterRules[] rules = null, IReadOnlyDictionary<string,int> ownedItems = null, IReadOnlyDictionary<string,int> selectedLevels = null)
        {
            if (!allowNegativeWallet && initialWallet < 0) throw new ArgumentOutOfRangeException(nameof(initialWallet));
            var sourceRules = rules ?? ChapterRules.CreateDefaults();
            if (sourceRules.Length == 0 || sourceRules[0] == null || sourceRules[0].ChapterNumber > 1) throw new ArgumentException("Rules must start at chapter 0 or 1.", nameof(rules));
            this.rules = (ChapterRules[])sourceRules.Clone();
            for (int i = 0; i < this.rules.Length; i++)
            {
                if (this.rules[i] == null || this.rules[i].ChapterNumber != i + sourceRules[0].ChapterNumber)
                    throw new ArgumentException("Chapter rules must be numbered consecutively from 0 or 1.", nameof(rules));
            }
            this.initialWallet = initialWallet;
            this.allowNegativeWallet = allowNegativeWallet;
            readOnlyOrders = settledOrders.AsReadOnly();
            ResetRun();
            if(ownedItems!=null)foreach(var item in ownedItems)if(!string.IsNullOrWhiteSpace(item.Key)&&item.Value>0)purchases[item.Key]=item.Value;
            foreach (var item in purchases)
                appliedLevels[item.Key] = selectedLevels != null && selectedLevels.TryGetValue(item.Key, out int selected)
                    ? Math.Max(1, Math.Min(item.Value, selected)) : item.Value;
        }

        /// <summary>A 관리자 전용: 새 Ready 회차에서 기존 규칙의 챕터 번호로 시작한다.
        /// 범위/상태/로딩 오류는 false, 보상이나 이전 챕터 클리어를 만들지 않는다. 화면은 GameFlowController를 사용한다.</summary>
        public bool StartSelectedChapter(int chapterNumber)
        {
            int index=chapterNumber-rules[0].ChapterNumber;
            if(State!=SessionState.Ready || LoadingDepth>0 || index<0 || index>=rules.Length)return false;
            ChapterNumber=chapterNumber;ClearChapter();return StartChapter();
        }

        /// <summary>A 내부 준비→영업 전환. 실제 시작 요청은 관리자 StartPreparedChapter를 사용한다.</summary>
        public bool StartChapter()
        {
            if (State != SessionState.Ready || LoadingDepth > 0) return false;
            IsPaused = false;
            chapterStartWallet = Wallet;
            State = SessionState.Playing;
            return true;
        }

        /// <summary>A 내부 선택 단계 준비. Ready 상태에서 등록된 챕터만 선택하며 재화/구매는 보존한다.
        /// 프론트는 GameFlowController의 스테이지 시작 요청을 사용한다.</summary>
        public bool PrepareSelectedChapter(int chapterNumber)
        {
            if (State != SessionState.Ready || LoadingDepth != 0 || chapterNumber < rules[0].ChapterNumber ||
                chapterNumber > rules[rules.Length - 1].ChapterNumber) return false;
            ChapterNumber = chapterNumber; ClearChapter(); return true;
        }

        /// <summary>A 내부 강제 실패. 발각 등 종료 사유를 확정하며 이미 정산한 재화는 보존한다.
        /// 프론트/B는 회차를 검증하는 GameFlowController.ReportSchoolDetection을 사용한다.</summary>
        public bool TryFailChapter(string reason)
        {
            if (!CanAcceptActions || string.IsNullOrWhiteSpace(reason)) return false;
            FinishChapter(reason); return true;
        }

        /// <summary>
        /// A 관리자/자동화 테스트 전용 시간 진행. 실제 게임에서는 LateUpdate에서 프레임당 한 번 호출한다.
        /// 프론트는 RemainingSeconds만 읽는다. UI에서 추가 호출하면 시간이 이중 차감된다.
        /// 정산 시간 페널티가 남은 시간을 소진했을 수 있으므로 delta가 0이어도 종료를 검사한다.
        /// </summary>
        public void AdvanceTime(double deltaSeconds)
        {
            if (double.IsNaN(deltaSeconds) || double.IsInfinity(deltaSeconds) || deltaSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            if (State != SessionState.Playing) return;
            if (StudioRace != null)
            {
                if (IsPaused || LoadingDepth > 0) return;
                double finish = RivalCookingSeconds + RivalDeliverySeconds;
                if (KitchenFoul == null)
                {
                    deltaSeconds = Math.Min(finish - RivalElapsedSeconds, deltaSeconds);
                    RivalElapsedSeconds += deltaSeconds;
                }
                else
                {
                    deltaSeconds = KitchenFoul.Advance(deltaSeconds, RivalCookingSeconds, finish);
                    RivalElapsedSeconds = KitchenFoul.RivalWorkSeconds;
                }
                ElapsedSeconds += deltaSeconds;
                StudioRace.AdvanceTo(ElapsedSeconds, RivalElapsedSeconds);
                if (StudioRace.Phase == Stage5RacePhase.RivalFinished) FinishChapter("경쟁사 사장이 먼저 배달을 마쳤어요!");
                return;
            }
            if (!CurrentRules.HasTimeLimit)
            {
                if (!IsPaused && LoadingDepth == 0) ElapsedSeconds += deltaSeconds;
                return;
            }
            if (RemainingSeconds <= 0)
            {
                FinishChapter();
                return;
            }
            if (IsPaused || LoadingDepth > 0) return;
            ElapsedSeconds += Math.Min(RemainingSeconds, deltaSeconds);
            RemainingSeconds = Math.Max(0, RemainingSeconds - deltaSeconds);
            if (RemainingSeconds <= 0) FinishChapter();
        }

        /// <summary>A 내부 정지 상태 변경. 프론트는 Time.timeScale/이벤트도 반영하는 관리자 SetPaused를 호출한다.</summary>
        public void SetPaused(bool paused)
        {
            if (State == SessionState.Playing) IsPaused = paused;
        }

        /// <summary>A 내부 중첩 로딩 시작. 프론트는 관리자의 BeginLoading으로 토큰을 받는다.</summary>
        public void BeginLoading()
        {
            LoadingDepth = checked(LoadingDepth + 1);
        }

        /// <summary>A 내부 로딩 카운트 감소. 프론트/B는 회차 보호를 위해 관리자의 EndLoading(token)을 사용한다.</summary>
        public void EndLoading()
        {
            if (LoadingDepth > 0) LoadingDepth--;
        }

        /// <summary>A 내부 정산. B는 주문 단계 검사까지 수행하는 관리자 TryCompleteOrder로 결과를 전달한다.</summary>
        public bool TrySettleOrder(OrderOutcome outcome)
        {
            return StudioRace == null && !Stage4EarlyClearRequested && TryCommitOrder(outcome);
        }

        /// <summary>A 내부. 현재 회차의 방 직전 트리거로 조우를 시작한다. 방 번호는 1~3이며 중복·이전 회차·정지 중에는 false다.</summary>
        public bool TryBeginStudioEncounter(int runId, int roomNumber) =>
            CanAcceptActions && runId == RunId && StudioRace != null && StudioRace.TryBeginEncounter(roomNumber, ElapsedSeconds);

        /// <summary>A 내부. 현재 방의 방해 성공 여부를 한 번 반영한다. 가방 탈취 실패이면 즉시 챕터를 마감한다.</summary>
        public bool TryResolveStudioEncounter(int runId, int roomNumber, bool succeeded)
        {
            if (!CanAcceptActions || runId != RunId || StudioRace == null ||
                !StudioRace.TryResolveEncounter(roomNumber, succeeded, ElapsedSeconds)) return false;
            if (StudioRace.Phase == Stage5RacePhase.BagLost) FinishChapter("배달 봉투를 빼앗겼어요!");
            return true;
        }

        /// <summary>A 내부. 선택한 방(1~3)의 주문을 검증하고 정산한다. 세 번째 방이 정확하면 즉시 마감한다.</summary>
        public bool TrySettleStudioOrder(int roomNumber, OrderOutcome outcome)
        {
            if (StudioRace == null || !TryCommitOrder(outcome, roomNumber)) return false;
            if (StudioRace.Phase == Stage5RacePhase.Won) FinishChapter();
            else if (StudioRace.Phase == Stage5RacePhase.WrongDelivery) FinishChapter("대기실 주문과 다르게 배달했어요!");
            return true;
        }

        private bool TryCommitOrder(OrderOutcome outcome, int? studioRoom = null)
        {
            if (ChapterNumber == 0 || outcome == null || !CanAcceptActions || outcome.RunId != RunId ||
                outcome.ChapterNumber != ChapterNumber || settledOrderIds.Contains(outcome.OrderId)) return false;

            var settlement = new OrderSettlement(outcome);
            long newWallet;
            long newRevenue;
            long newBase;
            long newDiscount;
            long newLoss;
            try
            {
                // Check every aggregate before mutating, so a malformed huge input cannot half-settle.
                newWallet = checked(Wallet + settlement.NetReward);
                newRevenue = checked(ChapterRevenue + settlement.NetReward);
                newBase = checked(baseRewardTotal + outcome.BaseReward);
                newDiscount = checked(discountTotal + settlement.DiscountAmount);
                newLoss = checked(changeLossTotal + outcome.ChangeLoss);
            }
            catch (OverflowException)
            {
                return false;
            }

            // 금액 검사가 끝난 뒤 대기실 판정을 한 번만 요청한다. 거절된 봉투는 보상과 장부 양쪽에 남기지 않는다.
            if (studioRoom.HasValue && !StudioRace.TryDeliver(studioRoom.Value, settlement.IsAccurate, ElapsedSeconds))
                return false;

            Wallet = allowNegativeWallet ? newWallet : Math.Max(0, newWallet);
            ChapterRevenue = newRevenue;
            baseRewardTotal = newBase;
            discountTotal = newDiscount;
            changeLossTotal = newLoss;
            settledOrderIds.Add(outcome.OrderId);
            settledOrders.Add(settlement);
            if (settlement.IsAccurate) AccurateOrders++;
            RemainingSeconds = Math.Max(0, RemainingSeconds - outcome.TimePenaltySeconds);
            return true;
        }

        /// <summary>A 내부 결과→상점/엔딩 전환. 프론트 버튼에서는 관리자 ContinueFromResult를 호출한다.</summary>
        public bool ContinueAfterResult()
        {
            if (State != SessionState.Result) return false;
            State = LastResult.Passed && ChapterNumber < rules[rules.Length - 1].ChapterNumber ? SessionState.Shop : SessionState.Ending;
            return true;
        }

        /// <summary>A 내부 다음 챕터 준비. 프론트는 씬 로딩까지 처리하는 관리자의 StartNextChapter()를 호출한다.</summary>
        public bool PrepareNextChapter()
        {
            if (State != SessionState.Shop || ChapterNumber >= rules[rules.Length - 1].ChapterNumber) return false;
            ChapterNumber++;
            ClearChapter();
            State = SessionState.Ready;
            return true;
        }

        /// <summary>A 상점 진입 담당 호출. 준비 상태·로딩 완료에서만 상점으로 전환하며 재화·구매 내역은 유지한다.</summary>
        public bool TryOpenShop()
        {
            if (State != SessionState.Ready || LoadingDepth > 0 || IsPaused) return false;
            State = SessionState.Shop;
            return true;
        }

        /// <summary>A 내부 구매 계산. 프론트는 등록 상품 검증과 알림을 수행하는 관리자 TryBuy(id)를 호출한다.</summary>
        public bool TryPurchase(ShopOffer offer)
        {
            if (offer == null || State != SessionState.Shop || LoadingDepth > 0 || Wallet < offer.Price) return false;
            int level = GetPurchaseLevel(offer.Id);
            if (level >= offer.MaxLevel) return false;
            Wallet -= offer.Price;
            purchases[offer.Id] = level + 1;
            if (level == 0) appliedLevels[offer.Id] = 1;
            return true;
        }

        /// <summary>프론트/B가 읽을 구매 단계. 미보유/없는 ID는 0, 구매 시 1씩 증가한다.</summary>
        public int GetPurchaseLevel(string id)
        {
            return id != null && purchases.TryGetValue(id, out int level) ? level : 0;
        }

        /// <summary>A 저장 담당이 읽는 적용 단계 사전. 프론트는 관리자 TrySetAppliedLevel을 사용한다.</summary>
        public IReadOnlyDictionary<string,int> AppliedLevels => new ReadOnlyDictionary<string,int>(appliedLevels);
        /// <summary>조리/표시 담당이 읽는 적용 단계. 미보유는 0, 구형 저장에서 선택이 없으면 보유 단계를 반환한다.</summary>
        public int GetAppliedLevel(string id) => id != null && appliedLevels.TryGetValue(id, out int selected) ? selected : GetPurchaseLevel(id);
        /// <summary>A 내부 적용 단계 요청. 1~보유 단계만 허용하고 동일 값은 false, 구매/재화는 변경하지 않는다.</summary>
        public bool TrySetAppliedLevel(string id, int level)
        {
            if (string.IsNullOrEmpty(id) || level < 1 || level > GetPurchaseLevel(id) || level == GetAppliedLevel(id)) return false;
            appliedLevels[id] = level; return true;
        }
        /// <summary>A 내부 전체 초기화. 재시작 버튼에서는 관리자 StartNewGame을 호출한다.</summary>
        public void ResetRun()
        {
            int token = Interlocked.Increment(ref nextRunId);
            if (token <= 0) throw new InvalidOperationException("Run identity range exhausted.");
            RunId = token;
            ChapterNumber = rules[0].ChapterNumber;
            Wallet = initialWallet;
            LoadingDepth = 0;
            purchases.Clear(); appliedLevels.Clear();
            ClearChapter();
            State = SessionState.Ready;
        }

        private void ClearChapter()
        {
            Stage3Tug=new NeighborhoodTugState();
            StudioRace = ChapterNumber == 5 ? new Stage5DeliveryRace(RivalCookingSeconds + RivalDeliverySeconds) : null;
            Stage4CourierChase=new NeighborhoodTugState();
            Stage4CourierBound = false;
            Stage4EarlyClearRequested = false;
            KitchenFoul = null; RivalElapsedSeconds = 0;
            RemainingSeconds = CurrentRules.DurationSeconds;
            ElapsedSeconds = 0;
            ChapterRevenue = 0;
            AccurateOrders = 0;
            baseRewardTotal = 0;
            discountTotal = 0;
            changeLossTotal = 0;
            IsPaused = false;
            LastResult = null;
            settledOrders.Clear();
            settledOrderIds.Clear();
        }

        /// <summary>A 내부 마감: 주문 수 목표를 처리했거나 기존 수익·정확도 조건을 충족하면 결과를 확정한다.
        /// true는 마감 수락이며 통과 여부는 LastResult.Passed로 읽는다. 최소 성공이 불가능해진 경우 남은 주문을 기다리지 않고 실패한다.
        /// 공원에서 조기 마감을 골랐다면 포획이 끝난 뒤 확정한다. 거부는 false·무변경이다.</summary>
        public bool TryFinishEarly()
        {
            if(ChapterNumber == 0 || StudioRace != null || !CanAcceptActions || Stage4AwaitingCourierCapture) return false;
            if (Stage4EarlyClearRequested)
            {
                FinishChapter(acceptedEarlyClear: true);
                return true;
            }
            if(CurrentRules.CompletedOrderTarget > 0)
            {
                if(OrderSuccessTargetUnreachable && CompletedOrders<CurrentRules.CompletedOrderTarget)
                {FinishChapter($"주문 {CompletedOrders-AccurateOrders}건을 실패해 클리어할 수 없어요.");return true;}
                if(CompletedOrders < CurrentRules.CompletedOrderTarget)return false;
            }
            else if(ChapterRevenue < CurrentRules.RevenueTarget || AccuracyPercent < CurrentRules.MinimumAccuracyPercent)return false;
            FinishChapter();return true;
        }

        /// <summary>A 내부에서 현재 회차의 선택 마감을 수락한다. 공원에서 포획이 남으면 포획만 대기한다.
        /// 인자 없음. 미달·중복·정지 중이면 false이며 결과와 정산을 유지한다.</summary>
        public bool TryChooseEarlyClear()
        {
            if (!CanChooseEarlyClear) return false;
            if (ChapterNumber == 4 && !Stage4CourierBound) Stage4EarlyClearRequested = true;
            else FinishChapter(acceptedEarlyClear: true);
            return true;
        }
        /// <summary>실패한 현재 챕터만 재준비. preserveWallet=true는 이미 정산한 재화를 유지한다. 기본 false는 종전 모델 검증용 진입 잔액 복구다.</summary>
        public bool RetryChapter(bool preserveWallet=false)
        {
            if(State!=SessionState.Result || LastResult.Passed || LoadingDepth>0) return false;
            RunId=Interlocked.Increment(ref nextRunId); if(!preserveWallet)Wallet=chapterStartWallet;
            ClearChapter(); State=SessionState.Ready; return true;
        }
        /// <summary>A 내부/자동화 검증: 도난 등 확정 실패를 결과로 기록한다. Playing 이외에는 false. 프론트/B는 관리자 TryFailStage3를 사용한다.</summary>
        public bool TryForceFailure()
        {
            if (State != SessionState.Playing) return false;
            FinishChapter("배달 가방을 빼앗겼어요."); return true;
        }
        /// <summary>A 내부: Playing 3번 최초 조우만 수락. held는 진입 순간 F 유지 여부다. B는 관리자를 사용한다.</summary>
        public bool TryBeginStage3Tug(bool held) => ChapterNumber==3 && CanAcceptActions && Stage3Tug.Begin(held);
        /// <summary>A 내부: 3번 최초 벤치 조우를 수락한다. X/경계는 월드 단위. B는 관리자 API를 사용한다.</summary>
        public bool TryBeginStage3Encounter(double benchX,double playerX,double leftEdge,double rightEdge)
            => ChapterNumber==3 && CanAcceptActions && Stage3Tug.Encounter(benchX,playerX,leftEdge,rightEdge);
        /// <summary>A 내부: B가 실제 지도에 등록한 전봇대/담벽의 접촉점 목록. 최초 조우 뒤에는 변경하지 않는다.</summary>
        public bool ConfigureStage3Climbs(ThiefClimbSpot[] spots) => ChapterNumber==3 && Stage3Tug.ConfigureClimbs(spots);
        /// <summary>A 내부: 승리한 도둑의 실제 발 X에서 가까운 끝으로 퇴장을 시작한다. 중복/승리 전은 false.</summary>
        public bool BeginStage3Exit(double x) => Stage3Tug.BeginExit(x);
        /// <summary>A 내부: 승리 퇴장 시간(초). 일반 배달 입력/타이머를 막지 않고 정지/로딩에는 멈춘다.</summary>
        public void AdvanceStage3Exit(double seconds,bool blocked=false) => Stage3Tug.AdvanceExit(seconds,blocked || IsPaused || LoadingDepth>0 || State!=SessionState.Playing);
        /// <summary>A 내부: 초 단위 delta와 플레이어 월드 X로 탈취/놀람/추격을 진행한다. 정지/로딩은 보존한다.</summary>
        public void AdvanceStage3Encounter(double seconds,double playerX,bool held,bool blocked=false)
        {
            if(State==SessionState.Playing)Stage3Tug.AdvanceEncounter(seconds,playerX,held,blocked || IsPaused || LoadingDepth>0);
        }
        /// <summary>A 내부: 접근을 수락해 현재 회차의 공원 추격을 시작한다. 좌표는 월드 X이며 중복·정지·범위 오류는 false다. B는 Flow를 호출한다.</summary>
        public bool TryBeginStage4CourierChase(double x, double playerX, double leftEdge, double rightEdge)
            => ChapterNumber == 4 && CanAcceptActions && Stage4CourierChase.BeginDeliveryChase(x, playerX, leftEdge, rightEdge);
        /// <summary>A 내부: 도주 중인 직원의 포박을 한 번 수락한다. 미조우·정지·중복은 false다.</summary>
        public bool TryBindStage4Courier()
        {
            if (ChapterNumber != 4 || !CanAcceptActions || Stage4CourierBound ||
                Stage4CourierChase.Phase != ThiefEncounterPhase.Chasing) return false;
            Stage4CourierBound = true;
            return true;
        }

        /// <summary>A 내부: 포박 해제(true) 또는 추격 이탈(false) 시 도주 상태를 비운다.
        /// 현재 도주 단계와 기대한 포박 상태가 일치할 때 true다. 실패 시 상태를 유지한다.</summary>
        public bool TryEndStage4CourierChase(bool expectedBound = true)
        {
            if (ChapterNumber != 4 || !CanAcceptActions || Stage4CourierBound != expectedBound ||
                Stage4CourierChase.Phase != ThiefEncounterPhase.Chasing) return false;
            Stage4CourierBound = false;
            Stage4CourierChase = new NeighborhoodTugState();
            return true;
        }

        /// <summary>A 내부: 초와 플레이어 월드 X로 도주만 진행한다. 충돌 제한 함수는 출발·목표 X와 보도 기준 높이에서 도달 가능한 X를 반환한다.</summary>
        public void AdvanceStage4CourierChase(double seconds, double playerX, Func<double,double,double,double> clipToTerrain)
        {
            if (ChapterNumber == 4 && CanAcceptActions && !Stage4CourierBound)
                Stage4CourierChase.AdvanceEncounter(seconds, playerX, false, false, clipToTerrain, canBeginTug: false);
        }
        /// <summary>A 내부: 초 단위 delta와 실제 F 상태. 정지/로딩에는 멈추고 패배 즉시 실패 결과를 만든다. B는 관리자를 사용한다.</summary>
        public void AdvanceStage3Tug(double seconds,bool held,bool blocked=false)
        {
            if(State!=SessionState.Playing || !Stage3Tug.Active)return;
            Stage3Tug.Tick(seconds,held,blocked || IsPaused || LoadingDepth>0);
            if(!Stage3Tug.Active && !Stage3Tug.Won)TryForceFailure();
        }
        /// <summary>A 내부 스토리 연결: Playing 3번 회차의 승리 뒤 정체 공개를 한 번 수락한다.
        /// B는 GameFlowController.TryRevealStage3Spy를 사용한다. 정지/로딩/미승리/중복은 false이며 재화·주문은 변경하지 않는다.</summary>
        public bool TryRevealStage3Spy() => State==SessionState.Playing && ChapterNumber==3 && !IsPaused && LoadingDepth==0 && Stage3Tug.RevealIdentity();
        private void FinishChapter(string failureReason = null, bool acceptedEarlyClear = false)
        {
            if (string.IsNullOrEmpty(failureReason) && Stage4AwaitingCourierCapture)
                failureReason = "제한 시간 안에 경쟁사 직원을 잡지 못했어요.";
            RemainingSeconds = 0;
            IsPaused = false;
            LastResult = new ChapterResult(RunId, CurrentRules, baseRewardTotal, discountTotal,
                changeLossTotal, ChapterRevenue, Wallet, AccurateOrders, settledOrders, failureReason,
                StudioRace == null ? (bool?)null : StudioRace.Phase == Stage5RacePhase.Won, acceptedEarlyClear);
            Wallet = LastResult.WalletAtFinish;
            State = SessionState.Result;
        }
    }
}
