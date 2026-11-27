using System.Globalization;
using AITrainersHub.Application.Features.Jobs.Queries;

namespace AITrainersHub.Application.Features.Jobs.Handlers
{
    /// <summary>
    /// Centralizes the cache keys used by the jobs feature. The master key is
    /// shared by the default public jobs query so commands can evict the most
    /// frequently visited page; filtered variants expire through their TTL.
    /// </summary>
    internal static class JobCacheKeys
    {
        public const string PublicJobsMaster = nameof(ReadPublicJobsQuery);
        public const string FilterFacets = nameof(ReadPublicJobsQuery) + "_facets";

        public static string PublicJobs(
            string? searchTerm,
            Guid? platformId,
            IReadOnlyCollection<Guid>? categoryIds,
            bool? requiresExperience,
            string? language,
            decimal? minHourlyRate,
            JobSortBy sortBy,
            int pageNumber,
            int pageSize)
        {
            var normalizedSearch = string.IsNullOrWhiteSpace(searchTerm)
                ? null
                : searchTerm.Trim().ToLowerInvariant();

            var normalizedLanguage = string.IsNullOrWhiteSpace(language)
                ? null
                : language.Trim().ToLowerInvariant();

            var normalizedCategories = categoryIds is null
                ? string.Empty
                : string.Join(
                    "-",
                    categoryIds.Where(id => id != Guid.Empty).Distinct().OrderBy(id => id));

            var normalizedPageNumber = pageNumber < 1
                ? ReadPublicJobsQuery.DefaultPageNumber
                : pageNumber;

            var normalizedPageSize = pageSize < 1
                ? ReadPublicJobsQuery.DefaultPageSize
                : pageSize;

            var isDefaultQuery = normalizedSearch is null
                && !platformId.HasValue
                && string.IsNullOrEmpty(normalizedCategories)
                && !requiresExperience.HasValue
                && normalizedLanguage is null
                && !minHourlyRate.HasValue
                && sortBy == JobSortBy.Newest
                && normalizedPageNumber == ReadPublicJobsQuery.DefaultPageNumber
                && normalizedPageSize == ReadPublicJobsQuery.DefaultPageSize;

            if (isDefaultQuery)
            {
                return PublicJobsMaster;
            }

            return string.Join(
                "_",
                PublicJobsMaster,
                normalizedSearch ?? "all",
                platformId?.ToString() ?? "all",
                string.IsNullOrEmpty(normalizedCategories) ? "all" : normalizedCategories,
                requiresExperience?.ToString() ?? "all",
                normalizedLanguage ?? "all",
                minHourlyRate?.ToString(CultureInfo.InvariantCulture) ?? "all",
                sortBy.ToString(),
                normalizedPageNumber.ToString(CultureInfo.InvariantCulture),
                normalizedPageSize.ToString(CultureInfo.InvariantCulture));
        }

        public static string JobDetails(Guid jobId)
            => $"{nameof(ReadJobByIdQuery)}_{jobId}";

        public static void AddPublicJobsInvalidation(HashSet<string> cacheKeys)
        {
            cacheKeys.Add(PublicJobsMaster);
            cacheKeys.Add(FilterFacets);
        }

        public static void AddPublicJobsInvalidation(HashSet<string> cacheKeys, IEnumerable<Guid> jobIds)
        {
            AddPublicJobsInvalidation(cacheKeys);

            foreach (var jobId in jobIds.Distinct())
            {
                cacheKeys.Add(JobDetails(jobId));
            }
        }
    }
}
