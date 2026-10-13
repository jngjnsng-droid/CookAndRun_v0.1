using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CookAndRun.Progression
{
    /// <summary>B가 판정한 위반 한 건. 감액이 0%여도 정확도 판정을 위해 위반 기록을 전달한다.</summary>
    public sealed class OrderViolation
    {
        /// <summary>B/프론트가 합의한 위반 ID. NO_BELL 등 코드를 화면용 문구와 연결하며 A는 코드별 감액률을 추측하지 않는다.</summary>
        public string Code { get; }
        /// <summary>B가 확정 규칙에 따라 전달하는 0~100 감액률. 벨 누르기 누락과 벨 금지 위반은 별도 조건이다.</summary>
        public int PenaltyPercent { get; }

        public OrderViolation(string code, int penaltyPercent)
        {
            if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("A rule code is required.", nameof(code));
            if (penaltyPercent < 0 || penaltyPercent > 100)
                throw new ArgumentOutOfRangeException(nameof(penaltyPercent));
            Code = code;
            PenaltyPercent = penaltyPercent;
        }
    }

    /// <summary>
    /// B가 전달+필요한 결제 판정을 끝낸 주문의 결과. A의 TryCompleteOrder에 한 번 전달한다.
    /// runId/chapterNumber는 주문 생성 시 값을 보관한다. 늦게 끝난 콜백에서 새 회차 값을 읽어 넣지 않는다.
    /// 프론트는 이 데이터를 임의로 정산하지 않으며 A가 만든 OrderSettlement를 표시한다.
    /// </summary>
    public sealed class OrderOutcome
    {
        /// <summary>주문 생성 당시 회차. 현재 회차와 다르면 정산이 거부된다.</summary>
        public int RunId { get; }
        /// <summary>주문 생성 당시 챕터. 이전 챕터의 결과를 새 챕터에 반영하지 않게 한다.</summary>
        public int ChapterNumber { get; }
        /// <summary>TryBeginOrder에 전달했던 동일한 주문 ID. 같은 챕터 안에서 중복 지급되지 않는다.</summary>
        public string OrderId { get; }
        /// <summary>감액 전 기본 보상(원, 음수 불가). 프론트가 별도로 지급하지 않는다.</summary>
        public long BaseReward { get; }
        /// <summary>위반한 모든 조건. 최대 감액률만 금액에 적용해도 모든 위반 기록은 보존한다.</summary>
        public IReadOnlyList<OrderViolation> Violations { get; }
        /// <summary>플레이어가 부담할 현금 차액(원, 0 이상). 부호 있는 거스름돈 오차를 그대로 넣지 않는다.</summary>
        public long ChangeLoss { get; }
        /// <summary>확정된 규칙에 따른 추가 시간 차감(초, 0 이상). 미정 규칙은 임의로 추가하지 않는다.</summary>
        public double TimePenaltySeconds { get; }

        public OrderOutcome(int runId, int chapterNumber, string orderId, long baseReward,
            IEnumerable<OrderViolation> violations = null, long changeLoss = 0,
            double timePenaltySeconds = 0)
        {
            if (runId <= 0) throw new ArgumentOutOfRangeException(nameof(runId));
            if (chapterNumber < 1) throw new ArgumentOutOfRangeException(nameof(chapterNumber));
            if (string.IsNullOrWhiteSpace(orderId)) throw new ArgumentException("An order ID is required.", nameof(orderId));
            if (baseReward < 0) throw new ArgumentOutOfRangeException(nameof(baseReward));
            if (changeLoss < 0) throw new ArgumentOutOfRangeException(nameof(changeLoss));
            if (double.IsNaN(timePenaltySeconds) || double.IsInfinity(timePenaltySeconds) || timePenaltySeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(timePenaltySeconds));

            var copy = new List<OrderViolation>();
            if (violations != null)
            {
                foreach (var violation in violations)
                {
                    if (violation == null) throw new ArgumentException("Violation entries cannot be null.", nameof(violations));
                    copy.Add(violation);
                }
            }

            RunId = runId;
            ChapterNumber = chapterNumber;
            OrderId = orderId;
            BaseReward = baseReward;
            Violations = new ReadOnlyCollection<OrderViolation>(copy);
            ChangeLoss = changeLoss;
            TimePenaltySeconds = timePenaltySeconds;
        }
    }

    /// <summary>A가 계산한 읽기 전용 영수증. 최대 감액률 하나를 적용한 뒤 현금 차액을 별도로 뺀다.</summary>
    public sealed class OrderSettlement
    {
        /// <summary>B의 원본 결과. 프론트가 주문 ID/위반 사유 목록을 표시할 때 읽는다.</summary>
        public OrderOutcome Outcome { get; }
        /// <summary>실제 적용된 최대 감액률. 위반별 비율을 합산하지 않는다.</summary>
        public int AppliedPenaltyPercent { get; }
        /// <summary>기본 보상에서 차감된 금액(원).</summary>
        public long DiscountAmount { get; }
        /// <summary>비율 감액 후 금액(원). 아직 현금 차액 부담은 빼지 않은 값이다.</summary>
        public long RewardAfterDiscount { get; }
        /// <summary>이번 주문이 보유금/챕터 수익에 실제 반영한 금액. 현금 손실로 음수가 될 수 있다.</summary>
        public long NetReward { get; }
        /// <summary>이 주문이 정확도 분자에 포함되는지 여부. 프론트는 별도로 재판정하지 않는다.</summary>
        public bool IsAccurate { get; }

        internal OrderSettlement(OrderOutcome outcome)
        {
            Outcome = outcome;
            int maximum = 0;
            foreach (var violation in outcome.Violations)
                maximum = Math.Max(maximum, violation.PenaltyPercent);

            AppliedPenaltyPercent = maximum;
            // Round the payment down to a whole won; decimal avoids floating-point currency errors.
            RewardAfterDiscount = (long)decimal.Truncate((decimal)outcome.BaseReward * (100 - maximum) / 100);
            DiscountAmount = outcome.BaseReward - RewardAfterDiscount;
            NetReward = RewardAfterDiscount - outcome.ChangeLoss;
            IsAccurate = outcome.Violations.Count == 0 && outcome.ChangeLoss == 0 && outcome.TimePenaltySeconds == 0;
        }
    }
}
