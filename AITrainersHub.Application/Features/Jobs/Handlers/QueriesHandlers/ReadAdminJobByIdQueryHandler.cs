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
    /// Handles the ReadAdminJobByIdQuery. Unlike the public details query, this
    /// returns inactive jobs so administrators can edit or reactivate them.
    /// </summary>
    public class ReadAdminJobByIdQueryHandler(IAITrainerHubDbContext context)
        : IRequestHandler<ReadAdminJobByIdQuery, AdminJobDto>
    {
        public async Task<AdminJobDto> Handle(
            ReadAdminJobByIdQuery request,
            CancellationToken cancellationToken)
        {
            var job = await context.Jobs
                .AsNoTracking()
                .Where(j => j.Id == request.Id)
                .Select(JobProjections.Admin)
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
