using AITrainersHub.Application.Interfaces;
using MediatR;

namespace AITrainersHub.Application.Features.Jobs.Commands
{
    /// <summary>
    /// Represents a command to manually edit an existing job. A null value
    /// leaves the corresponding field unchanged.
    /// </summary>
    public class UpdateJobCommand : IRequest<Guid>, ICacheInvalidatorCommand
    {
        public Guid Id { get; set; }
        public Guid? PlatformId { get; set; }
        public Guid? CategoryId { get; set; }
        public string? TitleEn { get; set; }
        public string? TitleAr { get; set; }
        public string? SummaryEn { get; set; }
        public string? SummaryAr { get; set; }
        public string? DescriptionEn { get; set; }
        public string? DescriptionAr { get; set; }
        public string? Location { get; set; }
        public string? ApplyUrl { get; set; }
        public string? PayRange { get; set; }
        public decimal? MaxHourlyRate { get; set; }
        public string? RequiredSkills { get; set; }
        public string? SupportedLanguages { get; set; }
        public bool? RequiresExperience { get; set; }
        public DateTime? PostedAt { get; set; }
        public string? ExternalJobId { get; set; }
        public string? SourceProvider { get; set; }
        public bool? IsActive { get; set; }

        public HashSet<string> CacheKeySet { get; } = new();
        public IEnumerable<string> CacheKeys => CacheKeySet;

        public UpdateJobCommand()
        {
        }

        public UpdateJobCommand(Guid id)
        {
            Id = id;
        }
    }
}
