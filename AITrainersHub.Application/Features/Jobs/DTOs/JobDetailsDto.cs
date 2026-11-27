namespace AITrainersHub.Application.Features.Jobs.DTOs
{
    /// <summary>
    /// Full job details rendered on the public job details page.
    /// </summary>
    public class JobDetailsDto : JobCardDto
    {
        public string DescriptionEn { get; set; } = string.Empty;
        public string? DescriptionAr { get; set; }
        public string ApplyUrl { get; set; } = string.Empty;
        public string? SourceProvider { get; set; }
        public DateTime? LastSyncedAt { get; set; }
        public int WeeklyApplyClicksCount { get; set; }
        public IReadOnlyList<JobCardDto> SimilarJobs { get; set; } = new List<JobCardDto>();
    }
}
