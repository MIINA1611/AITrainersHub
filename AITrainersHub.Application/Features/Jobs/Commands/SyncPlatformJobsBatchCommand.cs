using AITrainersHub.Application.Features.Jobs.DTOs;
using AITrainersHub.Application.Interfaces;
using MediatR;

namespace AITrainersHub.Application.Features.Jobs.Commands
{
    /// <summary>
    /// Represents a batch of jobs received from an external job board. Existing
    /// jobs are upserted by (PlatformId, ExternalJobId); jobs missing from the
    /// batch are deactivated.
    /// </summary>
    public class SyncPlatformJobsBatchCommand : IRequest<SyncPlatformJobsBatchResultDto>, ICacheInvalidatorCommand
    {
        public Guid PlatformId { get; set; }
        public string SourceProvider { get; set; } = string.Empty;
        public List<SyncedJobPayload> Jobs { get; set; } = new();

        public HashSet<string> CacheKeySet { get; } = new();
        public IEnumerable<string> CacheKeys => CacheKeySet;

        public SyncPlatformJobsBatchCommand()
        {
        }

        public SyncPlatformJobsBatchCommand(
            Guid platformId,
            string sourceProvider,
            List<SyncedJobPayload> jobs)
        {
            PlatformId = platformId;
            SourceProvider = sourceProvider;
            Jobs = jobs;
        }
    }

    /// <summary>
    /// Job payload supplied by an external job-board synchronization.
    /// </summary>
    public class SyncedJobPayload
    {
        public string ExternalJobId { get; set; } = string.Empty;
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
    }
}
