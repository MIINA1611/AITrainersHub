namespace AITrainersHub.Application.Features.Jobs.DTOs
{
    /// <summary>
    /// Job row returned by the admin jobs list, including sync metadata.
    /// </summary>
    public class AdminJobDto : JobCardDto
    {
        public string DescriptionEn { get; set; } = string.Empty;
        public string? DescriptionAr { get; set; }
        public string ApplyUrl { get; set; } = string.Empty;
        public string? ExternalJobId { get; set; }
        public string? SourceProvider { get; set; }
        public DateTime? LastSyncedAt { get; set; }
    }
}
