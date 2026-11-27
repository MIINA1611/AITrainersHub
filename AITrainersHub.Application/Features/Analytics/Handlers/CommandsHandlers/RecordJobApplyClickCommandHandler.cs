using AITrainersHub.Application.Features.Analytics.Commands;
using AITrainersHub.Application.Features.Analytics.Handlers;
using AITrainersHub.Application.Features.Jobs.Handlers;
using AITrainersHub.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using DailySiteStatEntity = AITrainersHub.Domain.Models.DailySiteStat;
using VisitorActivityLogEntity = AITrainersHub.Domain.Models.VisitorActivityLog;

namespace AITrainersHub.Application.Features.Analytics.Handlers.CommandsHandlers
{
    /// <summary>
    /// Handles the RecordJobApplyClickCommand, updating the job, the daily site
    /// statistics, and the visitor activity log, then returning the apply URL.
    /// </summary>
    public class RecordJobApplyClickCommandHandler(IAITrainerHubDbContext context)
        : IRequestHandler<RecordJobApplyClickCommand, string?>
    {
        public async Task<string?> Handle(
            RecordJobApplyClickCommand request,
            CancellationToken cancellationToken)
        {
            var job = await context.Jobs
                .FirstOrDefaultAsync(
                    j => j.Id == request.JobId && j.IsActive,
                    cancellationToken);

            if (job == null)
            {
                return null;
            }

            job.IncrementApplyClicks();
            context.Jobs.Update(job);

            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var todayStat = await context.DailySiteStats
                .FirstOrDefaultAsync(s => s.Date == today, cancellationToken);

            if (todayStat == null)
            {
                todayStat = new DailySiteStatEntity(today);
                await context.DailySiteStats.AddAsync(todayStat, cancellationToken);
            }

            todayStat.RecordJobApplyClick();

            var log = VisitorActivityLogEntity.CreateJobApplyClick(
                request.VisitorHash.Trim(),
                job.Id,
                job.PlatformId);

            await context.VisitorActivityLogs.AddAsync(log, cancellationToken);

            await context.SaveChangesAsync(cancellationToken);

            JobCacheKeys.AddPublicJobsInvalidation(request.CacheKeySet, new[] { job.Id });
            AnalyticsCacheKeys.AddDashboardInvalidation(request.CacheKeySet);

            return job.ApplyUrl;
        }
    }
}
