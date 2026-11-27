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
    /// Handles the DeleteJobCommand and removes the job.
    /// </summary>
    public class DeleteJobCommandHandler(IAITrainerHubDbContext context)
        : IRequestHandler<DeleteJobCommand, bool>
    {
        public async Task<bool> Handle(
            DeleteJobCommand request,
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

            context.Jobs.Remove(job);
            await context.SaveChangesAsync(cancellationToken);

            JobCacheKeys.AddPublicJobsInvalidation(request.CacheKeySet, new[] { job.Id });

            return true;
        }
    }
}
