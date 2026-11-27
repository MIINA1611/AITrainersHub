using AITrainersHub.Application.Features.Jobs.Commands;
using AITrainersHub.Application.Features.Jobs.Handlers;
using AITrainersHub.Application.Interfaces;
using MediatR;
using JobEntity = AITrainersHub.Domain.Models.Job;

namespace AITrainersHub.Application.Features.Jobs.Handlers.CommandsHandlers
{
    /// <summary>
    /// Handles the AddJobCommand and persists a new active job.
    /// </summary>
    public class AddJobCommandHandler(IAITrainerHubDbContext context)
        : IRequestHandler<AddJobCommand, Guid>
    {
        public async Task<Guid> Handle(
            AddJobCommand request,
            CancellationToken cancellationToken)
        {
            var job = new JobEntity(
                request.PlatformId,
                request.CategoryId,
                request.TitleEn,
                request.DescriptionEn,
                request.Location,
                request.ApplyUrl,
                request.TitleAr,
                request.SummaryEn,
                request.SummaryAr,
                request.DescriptionAr,
                request.PayRange,
                request.MaxHourlyRate,
                request.RequiredSkills,
                request.SupportedLanguages,
                request.RequiresExperience,
                request.PostedAt,
                request.ExternalJobId,
                request.SourceProvider);

            await context.Jobs.AddAsync(job, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            JobCacheKeys.AddPublicJobsInvalidation(request.CacheKeySet, new[] { job.Id });

            return job.Id;
        }
    }
}
