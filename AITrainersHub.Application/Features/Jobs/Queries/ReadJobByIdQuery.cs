using AITrainersHub.Application.Features.Jobs.DTOs;
using AITrainersHub.Application.Features.Jobs.Handlers;
using AITrainersHub.Application.Interfaces;
using MediatR;

namespace AITrainersHub.Application.Features.Jobs.Queries
{
    /// <summary>
    /// Represents a query to read the details of a single active job.
    /// </summary>
    public class ReadJobByIdQuery : IRequest<JobDetailsDto>, ICacheableQuery
    {
        public Guid Id { get; set; }

        public string CacheKey => JobCacheKeys.JobDetails(Id);
        public TimeSpan? Expiration => TimeSpan.FromMinutes(5);

        public ReadJobByIdQuery()
        {
        }

        public ReadJobByIdQuery(Guid id)
        {
            Id = id;
        }
    }
}
