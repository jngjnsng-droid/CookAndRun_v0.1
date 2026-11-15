using System;

namespace CookAndRun.Progression
{
    /// <summary>변경되지 않는 챕터 규칙. 시간은 초, 금액은 원, 정확도는 0~100 단위다. 프론트는 목표 안내에 사용한다.</summary>
    public sealed class ChapterRules
    {
        public int ChapterNumber { get; }
        public double DurationSeconds { get; }
        /// <summary>표시 담당: false인 0번 튜토리얼은 제한 미설정이다. 남은 시간 대신 A의 경과 시간을 표시한다.</summary>
        public bool HasTimeLimit => DurationSeconds > 0;
        public long RevenueTarget { get; }
        public int MinimumAccuracyPercent { get; }
        /// <summary>결과 담당 읽기: 양수이면 이 건수 처리 후 모두 정확할 때만 통과한다. 0은 기존 수익·정확도 기준이다.</summary>
        public int CompletedOrderTarget { get; }

        public ChapterRules(int chapterNumber, double durationSeconds, long revenueTarget,
            int minimumAccuracyPercent = 0, int completedOrderTarget = 0)
        {
            if (chapterNumber < 0) throw new ArgumentOutOfRangeException(nameof(chapterNumber));
            if (double.IsNaN(durationSeconds) || double.IsInfinity(durationSeconds) || durationSeconds < 0 ||
                (chapterNumber > 0 && durationSeconds == 0))
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            if (revenueTarget < 0) throw new ArgumentOutOfRangeException(nameof(revenueTarget));
            if (minimumAccuracyPercent < 0 || minimumAccuracyPercent > 100)
                throw new ArgumentOutOfRangeException(nameof(minimumAccuracyPercent));
            if (completedOrderTarget < 0) throw new ArgumentOutOfRangeException(nameof(completedOrderTarget));

            ChapterNumber = chapterNumber;
            DurationSeconds = durationSeconds;
            RevenueTarget = revenueTarget;
            MinimumAccuracyPercent = minimumAccuracyPercent;
            CompletedOrderTarget = completedOrderTarget;
        }

        public static ChapterRules[] CreateDefaults()
        {
            return new[]
            {
                new ChapterRules(1, 180, 20000),
                new ChapterRules(2, 180, 30000),
                new ChapterRules(3, 180, 45000),
                new ChapterRules(4, 180, 60000),
                new ChapterRules(5, 180, 80000, 80)
            };
        }
    }
}
