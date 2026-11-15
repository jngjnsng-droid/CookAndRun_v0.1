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
        /// <summary>현재 보유금(원). 상점에서 사용하며 음수가 될 수 있다.</summary>
        public long Wallet { get; private set; }
        /// <summary>이번 챕터의 정산 수익(원). 통과 기준이며 상점 구매로 줄어들지 않는다.</summary>
        public long ChapterRevenue { get; private set; }
        /// <summary>정산이 확정된 주문 수. 시간 종료 당시 미완료 주문은 포함하지 않는다.</summary>
        public int CompletedOrders => settledOrders.Count;
        /// <summary>모든 요청을 지키고 결제/시간 페널티가 없는 완료 주문 수.</summary>
        public int AccurateOrders { get; private set; }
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
        /// <summary>현재 챕터의 목표 수익/제한 시간/정확도 기준. 안내 텍스트에 사용한다.</summary>
        public ChapterRules CurrentRules => rules[ChapterNumber - rules[0].ChapterNumber];
        /// <summary>이번 챕터의 읽기 전용 영수증 목록. OrderSettled 시 마지막 항목을 읽어 배달 결과를 표시한다.</summary>
        public IReadOnlyList<OrderSettlement> SettledOrders => readOnlyOrders;

        /// <summary>A 저장 담당이 읽는 상품 ID별 현재 구매 단계의 읽기 전용 뷰. 변경은 GameFlowController.TryBuy를 사용한다.</summary>
        public IReadOnlyDictionary<string,int> PurchaseLevels => new ReadOnlyDictionary<string,int>(purchases);
        public GameSession(long initialWallet = 0, bool allowNegativeWallet = true, ChapterRules[] rules = null, IReadOnlyDictionary<string,int> ownedItems = null)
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

        /// <summary>A 내부 구매 계산. 프론트는 등록 상품 검증과 알림을 수행하는 관리자 TryBuy(id)를 호출한다.</summary>
        public bool TryPurchase(ShopOffer offer)
        {
            if (offer == null || State != SessionState.Shop || LoadingDepth > 0 || Wallet < offer.Price) return false;
            int level = GetPurchaseLevel(offer.Id);
            if (level >= offer.MaxLevel) return false;
            Wallet -= offer.Price;
            purchases[offer.Id] = level + 1;
            return true;
        }

        /// <summary>프론트/B가 읽을 구매 단계. 미보유/없는 ID는 0, 구매 시 1씩 증가한다.</summary>
        public int GetPurchaseLevel(string id)
        {
            return id != null && purchases.TryGetValue(id, out int level) ? level : 0;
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
            purchases.Clear();
            ClearChapter();
            State = SessionState.Ready;
        }

        private void ClearChapter()
        {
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

        /// <summary>A 내부 마감. 주문 수 목표를 처리했거나 기존 수익 목표를 달성하면 결과를 확정한다.
        /// true는 마감 수락이며 통과 여부는 LastResult.Passed로 읽는다. 주문 수 모드의 오배달은 실패 결과다. 미달/정지/로딩은 false·무변경이다.</summary>
        public bool TryFinishEarly()
        {
            if(ChapterNumber == 0 || !CanAcceptActions) return false;
            if(CurrentRules.CompletedOrderTarget>0 ? CompletedOrders<CurrentRules.CompletedOrderTarget : ChapterRevenue<CurrentRules.RevenueTarget)return false;
            FinishChapter();return true;
        }
        /// <summary>실패한 현재 챕터만 재준비. preserveWallet=true는 이미 정산한 재화를 유지한다. 기본 false는 종전 모델 검증용 진입 잔액 복구다.</summary>
        public bool RetryChapter(bool preserveWallet=false)
        {
            if(State!=SessionState.Result || LastResult.Passed || LoadingDepth>0) return false;
            RunId=Interlocked.Increment(ref nextRunId); if(!preserveWallet)Wallet=chapterStartWallet;
            ClearChapter(); State=SessionState.Ready; return true;
        }
        private void FinishChapter(string failureReason = null)
        {
            RemainingSeconds = 0;
            IsPaused = false;
            LastResult = new ChapterResult(RunId, CurrentRules, baseRewardTotal, discountTotal,
                changeLossTotal, ChapterRevenue, Wallet, AccurateOrders, settledOrders, failureReason);
            State = SessionState.Result;
        }
    }
}
