using AITrainersHub.Application.Features.Jobs.DTOs;
using AITrainersHub.Application.Features.Jobs.Queries;
using AITrainersHub.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using JobEntity = AITrainersHub.Domain.Models.Job;

namespace AITrainersHub.Application.Features.Jobs.Handlers.QueriesHandlers
{
    /// <summary>
    /// Handles the ReadPublicJobsQuery, applies its filters, and returns the
    /// paginated active jobs together with the filter facets.
    /// </summary>
    public class ReadPublicJobsQueryHandler(IAITrainerHubDbContext context)
        : IRequestHandler<ReadPublicJobsQuery, PublicJobsResultDto>
    {
        private const int MaxPageSize = 100;

        public async Task<PublicJobsResultDto> Handle(
            ReadPublicJobsQuery request,
            CancellationToken cancellationToken)
        {
            IQueryable<JobEntity> query = context.Jobs
                .AsNoTracking()
                .Where(j => j.IsActive);

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var searchTerm = request.SearchTerm.Trim();
                query = query.Where(j =>
                    j.TitleEn.Contains(searchTerm) ||
                    (j.TitleAr != null && j.TitleAr.Contains(searchTerm)) ||
                    (j.RequiredSkills != null && j.RequiredSkills.Contains(searchTerm)) ||
                    (j.SupportedLanguages != null && j.SupportedLanguages.Contains(searchTerm)));
            }

            if (request.PlatformId.HasValue)
            {
                var platformId = request.PlatformId.Value;
                query = query.Where(j => j.PlatformId == platformId);
            }

            if (request.CategoryIds is { Count: > 0 })
            {
                var categoryIds = request.CategoryIds;
                query = query.Where(j => categoryIds.Contains(j.CategoryId));
            }

            if (request.RequiresExperience.HasValue)
            {
                var requiresExperience = request.RequiresExperience.Value;
                query = query.Where(j => j.RequiresExperience == requiresExperience);
            }

            if (!string.IsNullOrWhiteSpace(request.Language))
            {
                var language = request.Language.Trim();
                query = query.Where(j =>
                    j.SupportedLanguages != null && j.SupportedLanguages.Contains(language));
            }

            if (request.MinHourlyRate.HasValue)
            {
                var minHourlyRate = request.MinHourlyRate.Value;
                query = query.Where(j =>
                    j.MaxHourlyRate.HasValue && j.MaxHourlyRate.Value >= minHourlyRate);
            }

            var pageNumber = request.PageNumber < 1
                ? ReadPublicJobsQuery.DefaultPageNumber
                : request.PageNumber;

            var pageSize = request.PageSize < 1
                ? ReadPublicJobsQuery.DefaultPageSize
                : Math.Min(request.PageSize, MaxPageSize);

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await ApplySorting(query, request.SortBy)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(JobProjections.Card)
                .ToListAsync(cancellationToken);

            return new PublicJobsResultDto
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize,
                Facets = await ReadFacetsAsync(cancellationToken)
            };
        }

        private static IOrderedQueryable<JobEntity> ApplySorting(
            IQueryable<JobEntity> query,
            JobSortBy sortBy)
        {
            return sortBy switch
            {
                JobSortBy.Oldest => query
                    .OrderBy(j => j.PostedAt)
                    .ThenBy(j => j.Id),
                JobSortBy.MostPopular => query
                    .OrderByDescending(j => j.ApplyClicksCount)
                    .ThenByDescending(j => j.ViewsCount)
                    .ThenByDescending(j => j.PostedAt),
                JobSortBy.HighestPay => query
                    .OrderByDescending(j => j.MaxHourlyRate ?? 0m)
                    .ThenByDescending(j => j.PostedAt),
                _ => query
                    .OrderByDescending(j => j.PostedAt)
                    .ThenByDescending(j => j.Id)
            };
        }

        private async Task<JobFilterFacetsDto> ReadFacetsAsync(CancellationToken cancellationToken)
        {
            var activeJobs = context.Jobs
                .AsNoTracking()
                .Where(j => j.IsActive);

            var totalActiveJobsCount = await activeJobs.CountAsync(cancellationToken);

            var noExperienceJobsCount = await activeJobs
                .CountAsync(j => !j.RequiresExperience, cancellationToken);

            var platformCounts = await (
                    from j in activeJobs
                    join p in context.Platforms.AsNoTracking() on j.PlatformId equals p.Id
                    group j by new { p.Id, p.Name } into g
                    select new JobPlatformFacetDto
                    {
                        PlatformId = g.Key.Id,
                        PlatformName = g.Key.Name,
                        JobsCount = g.Count()
                    })
                .OrderByDescending(f => f.JobsCount)
                .ThenBy(f => f.PlatformName)
                .ToListAsync(cancellationToken);

            var categoryCounts = await (
                    from j in activeJobs
                    join c in context.Categories.AsNoTracking() on j.CategoryId equals c.Id
                    group j by new { c.Id, c.Name } into g
                    select new JobCategoryFacetDto
                    {
                        CategoryId = g.Key.Id,
                        CategoryName = g.Key.Name,
                        JobsCount = g.Count()
                    })
                .OrderByDescending(f => f.JobsCount)
                .ThenBy(f => f.CategoryName)
                .ToListAsync(cancellationToken);

            return new JobFilterFacetsDto
            {
                TotalActiveJobsCount = totalActiveJobsCount,
                NoExperienceJobsCount = noExperienceJobsCount,
                PlatformCounts = platformCounts,
                CategoryCounts = categoryCounts
            };
        }
    }
}
