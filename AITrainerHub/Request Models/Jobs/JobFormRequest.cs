using System.ComponentModel.DataAnnotations;

namespace AITrainerHub.Request_Models.Jobs
{
    /// <summary>
    /// Form model used by the Admin job create and edit pages.
    /// </summary>
    public class JobFormRequest
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Platform is required.")]
        public Guid? PlatformId { get; set; }

        [Required(ErrorMessage = "Category is required.")]
        public Guid? CategoryId { get; set; }

        [Required(ErrorMessage = "English title is required.")]
        [StringLength(250, ErrorMessage = "English title must not exceed 250 characters.")]
        public string TitleEn { get; set; } = string.Empty;

        [StringLength(250, ErrorMessage = "Arabic title must not exceed 250 characters.")]
        public string? TitleAr { get; set; }

        [StringLength(600, ErrorMessage = "English summary must not exceed 600 characters.")]
        public string? SummaryEn { get; set; }

        [StringLength(600, ErrorMessage = "Arabic summary must not exceed 600 characters.")]
        public string? SummaryAr { get; set; }

        [Required(ErrorMessage = "English description is required.")]
        public string DescriptionEn { get; set; } = string.Empty;

        public string? DescriptionAr { get; set; }

        [Required(ErrorMessage = "Location is required.")]
        [StringLength(150, ErrorMessage = "Location must not exceed 150 characters.")]
        public string Location { get; set; } = string.Empty;

        [Required(ErrorMessage = "Apply URL is required.")]
        [StringLength(1000, ErrorMessage = "Apply URL must not exceed 1000 characters.")]
        [Url(ErrorMessage = "Apply URL must be a valid absolute URL.")]
        public string ApplyUrl { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Pay range must not exceed 100 characters.")]
        public string? PayRange { get; set; }

        [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Maximum hourly rate must be zero or greater.")]
        public decimal? MaxHourlyRate { get; set; }

        [StringLength(500, ErrorMessage = "Required skills must not exceed 500 characters.")]
        public string? RequiredSkills { get; set; }

        [StringLength(250, ErrorMessage = "Supported languages must not exceed 250 characters.")]
        public string? SupportedLanguages { get; set; }

        public bool RequiresExperience { get; set; }

        [Display(Name = "Posted at (UTC)")]
        public DateTime? PostedAt { get; set; }

        public bool IsActive { get; set; } = true;

        [StringLength(200, ErrorMessage = "External job id must not exceed 200 characters.")]
        public string? ExternalJobId { get; set; }

        [StringLength(50, ErrorMessage = "Source provider must not exceed 50 characters.")]
        public string? SourceProvider { get; set; }
    }
}
