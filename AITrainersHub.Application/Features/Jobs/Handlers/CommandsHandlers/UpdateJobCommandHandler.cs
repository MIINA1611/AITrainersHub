using System.Net;
using AITrainersHub.Application.Features.Jobs.Commands;
using AITrainersHub.Application.Features.Jobs.Handlers;
using AITrainersHub.Application.Interfaces;
using huzcodes.Extensions.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AITrainersHub.Application.Features.Jobs.Handlers.CommandsHandlers
{
    /// <summary>
    /// Handles the UpdateJobCommand and applies the supplied manual edits.
    /// </summary>
    public class UpdateJobCommandHandler(IAITrainerHubDbContext context)
        : IRequestHandler<UpdateJobCommand, Guid>
    {
        public async Task<Guid> Handle(
            UpdateJobCommand request,
            CancellationToken cancellationToken)
        {
            var job = await context.Jobs
                .FirstOrDefaultAsync(j => j.Id == request.Id, cancellationToken);

            if (job == null)
            {
                throw new ResultException(
                    $"Job with Id {request.Id} not found.",
                    (int)HttpStatusCode.NotFound);
            }

            job.Update(
                request.PlatformId,
                request.CategoryId,
                request.TitleEn,
                request.TitleAr,
                request.SummaryEn,
                request.SummaryAr,
                request.DescriptionEn,
                request.DescriptionAr,
                request.Location,
                request.ApplyUrl,
                request.PayRange,
                request.MaxHourlyRate,
                request.RequiredSkills,
                request.SupportedLanguages,
                request.RequiresExperience,
                request.PostedAt,
                request.ExternalJobId,
                request.SourceProvider,
                request.IsActive);

            context.Jobs.Update(job);
            await context.SaveChangesAsync(cancellationToken);

            JobCacheKeys.AddPublicJobsInvalidation(request.CacheKeySet, new[] { job.Id });

            return job.Id;
        }
    }
}
