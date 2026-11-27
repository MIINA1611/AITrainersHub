using AITrainersHub.Application.Features.Platform.Queries;

namespace AITrainersHub.Application.Features.Platform.Handlers
{
    /// <summary>
    /// Centralizes the platform cache keys invalidated when data rendered on the
    /// platform list or details pages changes.
    /// </summary>
    internal static class PlatformCacheKeys
    {
        public static void AddDetails(HashSet<string> cacheKeys, Guid platformId, string? slug)
        {
            cacheKeys.Add($"{nameof(ReadPlatformByIdQuery)}_{platformId}");

            if (!string.IsNullOrWhiteSpace(slug))
            {
                cacheKeys.Add($"{nameof(ReadPlatformBySlugQuery)}_{slug}");
            }
        }
    }
}
