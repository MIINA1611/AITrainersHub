namespace AITrainersHub.Application.Features.Admin.DTOs
{
    /// <summary>
    /// Pending-item totals used by the Admin navigation badge.
    /// </summary>
    public class ModerationBadgeCountsDto
    {
        public int PendingSuggestions { get; set; }
        public int PendingVideoGuides { get; set; }
        public int PendingReviews { get; set; }
        public int PendingWorkOpportunities { get; set; }

        public int Total =>
            PendingSuggestions +
            PendingVideoGuides +
            PendingReviews +
            PendingWorkOpportunities;
    }
}
