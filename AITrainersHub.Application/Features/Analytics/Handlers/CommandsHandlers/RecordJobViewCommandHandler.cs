using System.Net;
using AITrainersHub.Application.Features.Analytics.Commands;
using AITrainersHub.Application.Features.Analytics.Handlers;
using AITrainersHub.Application.Features.Jobs.Handlers;
using AITrainersHub.Application.Interfaces;
using huzcodes.Extensions.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VisitorActivityLogEntity = AITrainersHub.Domain.Models.VisitorActivityLog;
using static AITrainersHub.Domain.Enums.VisitorEnums;

namespace AITrainersHub.Application.Features.Analytics.Handlers.CommandsHandlers
{
    /// <summary>
    /// Handles the RecordJobViewCommand, incrementing the job view counter at
    /// most once per visitor and job per day.
    /// </summary>
    public class RecordJobViewCommandHandler(IAITrainerHubDbContext context)
        : IRequestHandler<RecordJobViewCommand, bool>
    {
        public async Task<bool> Handle(
            RecordJobViewCommand request,
            CancellationToken cancellationToken)
        {
            var job = await context.Jobs
                .FirstOrDefaultAsync(
                    j => j.Id == request.JobId && j.IsActive,
                    cancellationToken);

            if (job == null)
            {
                throw new ResultException(
                    $"Job with Id {request.JobId} not found.",
                    (int)HttpStatusCode.NotFound);
            }

            var visitorHash = request.VisitorHash.Trim();
            var nowUtc = DateTime.UtcNow;
            var dayStartUtc = nowUtc.Date;
            var dayEndUtc = dayStartUtc.AddDays(1);

            var hasViewedToday = await context.VisitorActivityLogs
                .AnyAsync(l =>
                    l.JobId == job.Id &&
                    l.VisitorHash == visitorHash &&
                    l.EventType == VisitorEventType.JobView &&
                    l.CreatedAt >= dayStartUtc &&
                    l.CreatedAt < dayEndUtc,
                    cancellationToken);

            if (hasViewedToday)
            {
                return false;
            }

            job.IncrementViews();
            context.Jobs.Update(job);

            var log = VisitorActivityLogEntity.CreateJobView(visitorHash, job.Id);
            await context.VisitorActivityLogs.AddAsync(log, cancellationToken);

            await context.SaveChangesAsync(cancellationToken);

            JobCacheKeys.AddPublicJobsInvalidation(request.CacheKeySet, new[] { job.Id });
            AnalyticsCacheKeys.AddDashboardInvalidation(request.CacheKeySet);

            return true;
        }
    }
}
