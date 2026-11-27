namespace AITrainersHub.Application.Features.Analytics.DTOs
{
    /// <summary>
    /// Aggregated analytics dashboard returned to administrators.
    /// </summary>
    public class SiteAnalyticsDashboardDto
    {
        public SiteAnalyticsSummaryDto Today { get; set; } = new();
        public SiteAnalyticsSummaryDto Last7Days { get; set; } = new();
        public SiteAnalyticsSummaryDto Last30Days { get; set; } = new();
        public List<DailySiteStatDto> DailyTrend { get; set; } = new();
        public List<TopInterestedJobDto> TopInterestedJobs { get; set; } = new();
    }

    public class SiteAnalyticsSummaryDto
    {
        public int UniqueVisitorsCount { get; set; }
        public int TotalPageViews { get; set; }
        public int TotalJobApplyClicks { get; set; }
    }

    public class TopInterestedJobDto
    {
        public Guid JobId { get; set; }
        public string TitleEn { get; set; } = string.Empty;
        public string? TitleAr { get; set; }
        public Guid PlatformId { get; set; }
        public string PlatformName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public int ViewsCount { get; set; }
        public int ApplyClicksCount { get; set; }
        public int Last30DaysApplyClicks { get; set; }
        public bool IsActive { get; set; }
    }
}
