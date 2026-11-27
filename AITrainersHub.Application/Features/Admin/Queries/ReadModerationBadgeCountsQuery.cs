using AITrainersHub.Application.Features.Admin.DTOs;
using AITrainersHub.Application.Interfaces;
using MediatR;

namespace AITrainersHub.Application.Features.Admin.Queries
{
    /// <summary>
    /// Reads the pending totals for every moderation queue in one cached query
    /// so the Admin layout does not load four full lists on each page request.
    /// </summary>
    public class ReadModerationBadgeCountsQuery
        : IRequest<ModerationBadgeCountsDto>, ICacheableQuery
    {
        public string CacheKey => nameof(ReadModerationBadgeCountsQuery);
        public TimeSpan? Expiration => TimeSpan.FromMinutes(5);
    }
}
