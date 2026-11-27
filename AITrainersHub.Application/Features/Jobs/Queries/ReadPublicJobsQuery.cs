using AITrainersHub.Application.Features.Jobs.DTOs;
using AITrainersHub.Application.Features.Jobs.Handlers;
using AITrainersHub.Application.Interfaces;
using MediatR;

namespace AITrainersHub.Application.Features.Jobs.Queries
{
    /// <summary>
    /// Supported orderings for the public jobs list.
    /// </summary>
    public enum JobSortBy
    {
        Newest = 0,
        Oldest = 1,
        MostPopular = 2,
        HighestPay = 3
    }

    /// <summary>
    /// Represents a query to read the paginated public list of active jobs.
    /// </summary>
    public class ReadPublicJobsQuery : IRequest<PublicJobsResultDto>, ICacheableQuery
    {
        public const int DefaultPageNumber = 1;
        public const int DefaultPageSize = 12;

        public string? SearchTerm { get; set; }
        public Guid? PlatformId { get; set; }
        public List<Guid>? CategoryIds { get; set; }
        public bool? RequiresExperience { get; set; }
        public string? Language { get; set; }
        public decimal? MinHourlyRate { get; set; }
        public JobSortBy SortBy { get; set; } = JobSortBy.Newest;
        public int PageNumber { get; set; } = DefaultPageNumber;
        public int PageSize { get; set; } = DefaultPageSize;

        public string CacheKey => JobCacheKeys.PublicJobs(
            SearchTerm,
            PlatformId,
            CategoryIds,
            RequiresExperience,
            Language,
            MinHourlyRate,
            SortBy,
            PageNumber,
            PageSize);

        public TimeSpan? Expiration => TimeSpan.FromMinutes(5);

        public ReadPublicJobsQuery()
        {
        }

        public ReadPublicJobsQuery(
            string? searchTerm = null,
            Guid? platformId = null,
            List<Guid>? categoryIds = null,
            bool? requiresExperience = null,
            string? language = null,
            decimal? minHourlyRate = null,
            JobSortBy sortBy = JobSortBy.Newest,
            int pageNumber = DefaultPageNumber,
            int pageSize = DefaultPageSize)
        {
            SearchTerm = searchTerm;
            PlatformId = platformId;
            CategoryIds = categoryIds;
            RequiresExperience = requiresExperience;
            Language = language;
            MinHourlyRate = minHourlyRate;
            SortBy = sortBy;
            PageNumber = pageNumber;
            PageSize = pageSize;
        }
    }
}
