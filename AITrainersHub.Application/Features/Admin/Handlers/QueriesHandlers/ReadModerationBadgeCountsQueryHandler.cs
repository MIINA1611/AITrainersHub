using AITrainersHub.Application.Features.Admin.DTOs;
using AITrainersHub.Application.Features.Admin.Queries;
using AITrainersHub.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AITrainersHub.Application.Features.Admin.Handlers.QueriesHandlers
{
    /// <summary>
    /// Handles the ReadModerationBadgeCountsQuery with a single SQL round-trip
    /// when platforms exist, falling back to individual counts only when the
    /// root table is empty.
    /// </summary>
    public class ReadModerationBadgeCountsQueryHandler(IAITrainerHubDbContext context)
        : IRequestHandler<ReadModerationBadgeCountsQuery, ModerationBadgeCountsDto>
    {
        public async Task<ModerationBadgeCountsDto> Handle(
            ReadModerationBadgeCountsQuery request,
            CancellationToken cancellationToken)
        {
            var counts = await context.Platforms
                .AsNoTracking()
                .OrderBy(p => p.Id)
                .Take(1)
                .Select(_ => new ModerationBadgeCountsDto
                {
                    PendingSuggestions = context.PlatformSuggestions.Count(s => !s.IsReviewed),
                    PendingVideoGuides = context.VideoGuides.Count(v => !v.IsApproved),
                    PendingReviews = context.Reviews.Count(r => !r.IsApproved),
                    PendingWorkOpportunities = context.WorkOpportunities.Count(o => !o.IsApproved)
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (counts is not null)
            {
                return counts;
            }

            return new ModerationBadgeCountsDto
            {
                PendingSuggestions = await context.PlatformSuggestions
                    .CountAsync(s => !s.IsReviewed, cancellationToken),
                PendingVideoGuides = await context.VideoGuides
                    .CountAsync(v => !v.IsApproved, cancellationToken),
                PendingReviews = await context.Reviews
                    .CountAsync(r => !r.IsApproved, cancellationToken),
                PendingWorkOpportunities = await context.WorkOpportunities
                    .CountAsync(o => !o.IsApproved, cancellationToken)
            };
        }
    }
}
