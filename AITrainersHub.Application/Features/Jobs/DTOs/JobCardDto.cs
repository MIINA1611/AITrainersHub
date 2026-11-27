namespace AITrainersHub.Application.Features.Jobs.DTOs
{
    /// <summary>
    /// Lightweight job row rendered in public and admin job lists.
    /// </summary>
    public class JobCardDto
    {
        public Guid Id { get; set; }
        public Guid PlatformId { get; set; }
        public string PlatformName { get; set; } = string.Empty;
        public string PlatformSlug { get; set; } = string.Empty;
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string TitleEn { get; set; } = string.Empty;
        public string? TitleAr { get; set; }
        public string? SummaryEn { get; set; }
        public string? SummaryAr { get; set; }
        public string Location { get; set; } = string.Empty;
        public string? PayRange { get; set; }
        public decimal? MaxHourlyRate { get; set; }
        public string? RequiredSkills { get; set; }
        public string? SupportedLanguages { get; set; }
        public bool RequiresExperience { get; set; }
        public DateTime PostedAt { get; set; }
        public int ViewsCount { get; set; }
        public int ApplyClicksCount { get; set; }
        public bool IsActive { get; set; }
    }
}
