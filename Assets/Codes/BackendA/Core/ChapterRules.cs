using System;

namespace CookAndRun.Progression
{
    /// <summary>변경되지 않는 챕터 규칙. 시간은 초, 금액은 원, 정확도는 0~100 단위다. 프론트는 목표 안내에 사용한다.</summary>
    public sealed class ChapterRules
    {
        public int ChapterNumber { get; }
        public double DurationSeconds { get; }
        /// <summary>표시 담당: 튜토리얼과 결승은 별도 제한 시간이 없다. 결승은 사장 게이지를 표시한다.</summary>
        public bool HasTimeLimit => DurationSeconds > 0;
        public long RevenueTarget { get; }
        public int MinimumAccuracyPercent { get; }
        /// <summary>표시 담당 읽기: 정산 후 마감할 주문 수(건). 전부 정확해야 통과하며, 실패 주문도 처리 수에는 포함한다. 0이면 기존 수익·정확도 규칙이다.</summary>
        public int CompletedOrderTarget { get; }

        public ChapterRules(int chapterNumber, double durationSeconds, long revenueTarget,
            int minimumAccuracyPercent = 0, int completedOrderTarget = 0)
        {
            if (chapterNumber < 0) throw new ArgumentOutOfRangeException(nameof(chapterNumber));
            if (double.IsNaN(durationSeconds) || double.IsInfinity(durationSeconds) || durationSeconds < 0 ||
                (chapterNumber > 0 && chapterNumber != 5 && durationSeconds == 0))
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            if (revenueTarget < 0) throw new ArgumentOutOfRangeException(nameof(revenueTarget));
            if (minimumAccuracyPercent < 0 || minimumAccuracyPercent > 100)
                throw new ArgumentOutOfRangeException(nameof(minimumAccuracyPercent));

            if (completedOrderTarget < 0) throw new ArgumentOutOfRangeException(nameof(completedOrderTarget));
            CompletedOrderTarget = completedOrderTarget;
            ChapterNumber = chapterNumber;
            DurationSeconds = chapterNumber == 5 ? 0 : durationSeconds;
            RevenueTarget = revenueTarget;
            MinimumAccuracyPercent = minimumAccuracyPercent;
        }

        public static ChapterRules[] CreateDefaults()
        {
            return new[]
            {
                new ChapterRules(1, 180, 20000),
                new ChapterRules(2, 180, 30000),
                new ChapterRules(3, 180, 45000),
                new ChapterRules(4, 180, 60000),
                new ChapterRules(5, 0, 80000, 80, Stage5DeliveryRace.RoomCount)
            };
        }
    }
}
