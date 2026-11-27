using AITrainersHub.Application.Interfaces;
using MediatR;

namespace AITrainersHub.Application.Features.Jobs.Commands
{
    /// <summary>
    /// Represents a command to create a new job manually.
    /// </summary>
    public class AddJobCommand : IRequest<Guid>, ICacheInvalidatorCommand
    {
        public Guid PlatformId { get; set; }
        public Guid CategoryId { get; set; }
        public string TitleEn { get; set; } = string.Empty;
        public string? TitleAr { get; set; }
        public string? SummaryEn { get; set; }
        public string? SummaryAr { get; set; }
        public string DescriptionEn { get; set; } = string.Empty;
        public string? DescriptionAr { get; set; }
        public string Location { get; set; } = string.Empty;
        public string ApplyUrl { get; set; } = string.Empty;
        public string? PayRange { get; set; }
        public decimal? MaxHourlyRate { get; set; }
        public string? RequiredSkills { get; set; }
        public string? SupportedLanguages { get; set; }
        public bool RequiresExperience { get; set; }
        public DateTime? PostedAt { get; set; }
        public string? ExternalJobId { get; set; }
        public string? SourceProvider { get; set; }

        public HashSet<string> CacheKeySet { get; } = new();
        public IEnumerable<string> CacheKeys => CacheKeySet;

        public AddJobCommand()
        {
        }

        public AddJobCommand(
            Guid platformId,
            Guid categoryId,
            string titleEn,
            string descriptionEn,
            string location,
            string applyUrl,
            string? titleAr = null,
            string? summaryEn = null,
            string? summaryAr = null,
            string? descriptionAr = null,
            string? payRange = null,
            decimal? maxHourlyRate = null,
            string? requiredSkills = null,
            string? supportedLanguages = null,
            bool requiresExperience = false,
            DateTime? postedAt = null,
            string? externalJobId = null,
            string? sourceProvider = null)
        {
            PlatformId = platformId;
            CategoryId = categoryId;
            TitleEn = titleEn;
            TitleAr = titleAr;
            SummaryEn = summaryEn;
            SummaryAr = summaryAr;
            DescriptionEn = descriptionEn;
            DescriptionAr = descriptionAr;
            Location = location;
            ApplyUrl = applyUrl;
            PayRange = payRange;
            MaxHourlyRate = maxHourlyRate;
            RequiredSkills = requiredSkills;
            SupportedLanguages = supportedLanguages;
            RequiresExperience = requiresExperience;
            PostedAt = postedAt;
            ExternalJobId = externalJobId;
            SourceProvider = sourceProvider;
        }
    }
}
