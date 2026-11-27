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
    /// Handles the ToggleJobActiveStatusCommand by flipping the active state
    /// through the job domain methods.
    /// </summary>
    public class ToggleJobActiveStatusCommandHandler(IAITrainerHubDbContext context)
        : IRequestHandler<ToggleJobActiveStatusCommand, bool>
    {
        public async Task<bool> Handle(
            ToggleJobActiveStatusCommand request,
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

            job.SetActiveStatus(!job.IsActive);

            context.Jobs.Update(job);
            await context.SaveChangesAsync(cancellationToken);

            JobCacheKeys.AddPublicJobsInvalidation(request.CacheKeySet, new[] { job.Id });

            return job.IsActive;
        }
    }
}
