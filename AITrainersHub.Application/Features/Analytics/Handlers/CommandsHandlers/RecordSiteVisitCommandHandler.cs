using AITrainersHub.Application.Features.Analytics.Commands;
using AITrainersHub.Application.Features.Analytics.Handlers;
using AITrainersHub.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using DailySiteStatEntity = AITrainersHub.Domain.Models.DailySiteStat;
using VisitorActivityLogEntity = AITrainersHub.Domain.Models.VisitorActivityLog;
using static AITrainersHub.Domain.Enums.VisitorEnums;

namespace AITrainersHub.Application.Features.Analytics.Handlers.CommandsHandlers
{
    /// <summary>
    /// Handles the RecordSiteVisitCommand, creating today's statistics row on
    /// demand and deduplicating unique visitors per day.
    /// </summary>
    public class RecordSiteVisitCommandHandler(IAITrainerHubDbContext context)
        : IRequestHandler<RecordSiteVisitCommand, bool>
    {
        public async Task<bool> Handle(
            RecordSiteVisitCommand request,
            CancellationToken cancellationToken)
        {
            var visitorHash = request.VisitorHash.Trim();
            var nowUtc = DateTime.UtcNow;
            var today = DateOnly.FromDateTime(nowUtc);
            var dayStartUtc = nowUtc.Date;
            var dayEndUtc = dayStartUtc.AddDays(1);

            var todayStat = await context.DailySiteStats
                .FirstOrDefaultAsync(s => s.Date == today, cancellationToken);

            if (todayStat == null)
            {
                todayStat = new DailySiteStatEntity(today);
                await context.DailySiteStats.AddAsync(todayStat, cancellationToken);
            }

            var hasVisitedToday = await context.VisitorActivityLogs
                .AnyAsync(l =>
                    l.VisitorHash == visitorHash &&
                    l.EventType == VisitorEventType.SiteVisit &&
                    l.CreatedAt >= dayStartUtc &&
                    l.CreatedAt < dayEndUtc,
                    cancellationToken);

            if (hasVisitedToday)
            {
                todayStat.RecordPageView();
            }
            else
            {
                var log = VisitorActivityLogEntity.CreateSiteVisit(visitorHash);
                await context.VisitorActivityLogs.AddAsync(log, cancellationToken);
                todayStat.RecordUniqueVisit();
            }

            await context.SaveChangesAsync(cancellationToken);

            AnalyticsCacheKeys.AddDashboardInvalidation(request.CacheKeySet);

            return !hasVisitedToday;
        }
    }
}
