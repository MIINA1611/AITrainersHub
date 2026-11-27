using AITrainersHub.Application.Features.Jobs.DTOs;
using MediatR;

namespace AITrainersHub.Application.Features.Jobs.Queries
{
    /// <summary>
    /// Represents an admin query over all jobs, active or inactive.
    /// </summary>
    public class ReadAdminJobsQuery : IRequest<List<AdminJobDto>>
    {
        public Guid? PlatformId { get; set; }
        public Guid? CategoryId { get; set; }
        public bool? IsActive { get; set; }
        public string? SourceProvider { get; set; }
        public string? SearchTerm { get; set; }

        public ReadAdminJobsQuery()
        {
        }

        public ReadAdminJobsQuery(
            Guid? platformId = null,
            Guid? categoryId = null,
            bool? isActive = null,
            string? sourceProvider = null,
            string? searchTerm = null)
        {
            PlatformId = platformId;
            CategoryId = categoryId;
            IsActive = isActive;
            SourceProvider = sourceProvider;
            SearchTerm = searchTerm;
        }
    }
}
