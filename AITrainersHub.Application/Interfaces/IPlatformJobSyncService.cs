using AITrainersHub.Application.Features.Jobs.DTOs;

namespace AITrainersHub.Application.Interfaces
{
    /// <summary>
    /// Orchestrates scraping and persistence of external job-board postings.
    /// </summary>
    public interface IPlatformJobSyncService
    {
        /// <summary>
        /// Synchronizes every platform that has a configured job-board provider
        /// and identifier. Failures on one platform do not stop the remaining
        /// platforms.
        /// </summary>
        Task SyncAllConfiguredPlatformsAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Synchronizes a single platform. Returns null when the platform is not
        /// found, is not configured, or the provider returned no usable jobs.
        /// </summary>
        Task<SyncPlatformJobsBatchResultDto?> SyncPlatformAsync(
            Guid platformId,
            CancellationToken cancellationToken = default);
    }
}
