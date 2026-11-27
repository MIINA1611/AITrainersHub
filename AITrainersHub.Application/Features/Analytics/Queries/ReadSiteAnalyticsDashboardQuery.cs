using AITrainersHub.Application.Features.Analytics.DTOs;
using AITrainersHub.Application.Features.Analytics.Handlers;
using AITrainersHub.Application.Interfaces;
using MediatR;

namespace AITrainersHub.Application.Features.Analytics.Queries
{
    /// <summary>
    /// Represents a query to read the site analytics dashboard.
    /// </summary>
    public class ReadSiteAnalyticsDashboardQuery : IRequest<SiteAnalyticsDashboardDto>, ICacheableQuery
    {
        public const int DefaultDays = 30;
        public const int MaxDays = 365;

        public int Days { get; set; } = DefaultDays;

        public string CacheKey => AnalyticsCacheKeys.Dashboard(Days);
        public TimeSpan? Expiration => TimeSpan.FromMinutes(5);

        public ReadSiteAnalyticsDashboardQuery()
        {
        }

        public ReadSiteAnalyticsDashboardQuery(int days = DefaultDays)
        {
            Days = days;
        }
    }
}
