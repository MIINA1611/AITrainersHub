namespace AITrainersHub.Application.Features.Analytics.DTOs
{
    /// <summary>
    /// Aggregated statistics for a single calendar day.
    /// </summary>
    public class DailySiteStatDto
    {
        public DateOnly Date { get; set; }
        public int UniqueVisitorsCount { get; set; }
        public int TotalPageViews { get; set; }
        public int TotalJobApplyClicks { get; set; }
    }
}
