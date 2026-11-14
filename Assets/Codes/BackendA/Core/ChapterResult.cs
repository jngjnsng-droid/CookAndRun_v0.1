using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CookAndRun.Progression
{
    /// <summary>챕터 종료 시 확정된 결과. 프론트는 ChapterEnded 또는 Session.LastResult에서 받아 표시한다. 이후 구매/재시작으로 값이 바뀌지 않는다.</summary>
    public sealed class ChapterResult
    {
        public int RunId { get; }
        public int ChapterNumber { get; }
        public long RevenueTarget { get; }
        public int MinimumAccuracyPercent { get; }
        public long BaseRewardTotal { get; }
        public long DiscountTotal { get; }
        public long ChangeLossTotal { get; }
        /// <summary>통계 표시용 이번 챕터 정산 수익. 보유금과 구분해 표시한다.</summary>
        public long NetRevenue { get; }
        /// <summary>영업 종료 시점의 보유금 기록. 상점의 현재 잔액은 Session.Wallet을 읽는다.</summary>
        public long WalletAtFinish { get; }
        public int CompletedOrders { get; }
        public int AccurateOrders { get; }
        public double AccuracyPercent { get; }
        /// <summary>A가 판정한 통과 여부. 주문 수 목표가 있으면 완료 건수로, 없으면 기존 수익·정확도로 판정한다. 강제 실패가 우선한다. UI에서 재계산하지 않는다.</summary>
        public bool Passed { get; }
        /// <summary>결과 표시 담당: 발각 등 강제 실패 사유. 일반 시간/수익 판정이면 null이다.</summary>
        public string FailureReason { get; }
        /// <summary>이번 챕터 완료 주문들의 영수증 사본. 상세 정산 화면에 사용할 수 있다.</summary>
        public IReadOnlyList<OrderSettlement> Orders { get; }

        internal ChapterResult(int runId, ChapterRules rules, long baseRewardTotal, long discountTotal,
            long changeLossTotal, long netRevenue, long wallet, int accurateOrders,
            IList<OrderSettlement> orders, string failureReason = null)
        {
            RunId = runId;
            ChapterNumber = rules.ChapterNumber;
            RevenueTarget = rules.RevenueTarget;
            MinimumAccuracyPercent = rules.MinimumAccuracyPercent;
            BaseRewardTotal = baseRewardTotal;
            DiscountTotal = discountTotal;
            ChangeLossTotal = changeLossTotal;
            NetRevenue = netRevenue;
            WalletAtFinish = wallet;
            Orders = new ReadOnlyCollection<OrderSettlement>(new List<OrderSettlement>(orders));
            CompletedOrders = orders.Count;
            AccurateOrders = accurateOrders;
            AccuracyPercent = CompletedOrders == 0 ? 0 : 100.0 * AccurateOrders / CompletedOrders;

            // Compare integer ratios, never a rounded display value such as "80%".
            bool accuracyPassed = CompletedOrders == 0
                ? rules.MinimumAccuracyPercent == 0
                : (long)AccurateOrders * 100 >= (long)CompletedOrders * rules.MinimumAccuracyPercent;
            FailureReason = failureReason;
            Passed = string.IsNullOrEmpty(failureReason) && (rules.CompletedOrderTarget > 0 ? CompletedOrders >= rules.CompletedOrderTarget : NetRevenue >= rules.RevenueTarget && accuracyPassed);
        }
    }
}
