using System.Net;
using AITrainersHub.Application.Features.Jobs.DTOs;
using AITrainersHub.Application.Features.Jobs.Queries;
using AITrainersHub.Application.Interfaces;
using huzcodes.Extensions.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AITrainersHub.Application.Features.Jobs.Handlers.QueriesHandlers
{
    /// <summary>
    /// Handles the ReadJobByIdQuery and returns the active job details.
    /// </summary>
    public class ReadJobByIdQueryHandler(IAITrainerHubDbContext context)
        : IRequestHandler<ReadJobByIdQuery, JobDetailsDto>
    {
        public async Task<JobDetailsDto> Handle(
            ReadJobByIdQuery request,
            CancellationToken cancellationToken)
        {
            var job = await context.Jobs
                .AsNoTracking()
                .Where(j => j.Id == request.Id && j.IsActive)
                .Select(JobProjections.Details)
                .FirstOrDefaultAsync(cancellationToken);

            if (job == null)
            {
                throw new ResultException(
                    $"Job with Id {request.Id} not found.",
                    (int)HttpStatusCode.NotFound);
            }

            return job;
        }
    }
}
