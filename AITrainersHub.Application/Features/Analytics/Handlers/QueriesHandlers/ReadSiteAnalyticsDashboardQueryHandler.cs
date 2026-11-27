using AITrainersHub.Application.Features.Analytics.DTOs;
using AITrainersHub.Application.Features.Analytics.Queries;
using AITrainersHub.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using static AITrainersHub.Domain.Enums.VisitorEnums;

namespace AITrainersHub.Application.Features.Analytics.Handlers.QueriesHandlers
{
    /// <summary>
    /// Handles the ReadSiteAnalyticsDashboardQuery and builds the daily trend,
    /// rolling summaries, and the top interested jobs.
    /// </summary>
    public class ReadSiteAnalyticsDashboardQueryHandler(IAITrainerHubDbContext context)
        : IRequestHandler<ReadSiteAnalyticsDashboardQuery, SiteAnalyticsDashboardDto>
    {
        public async Task<SiteAnalyticsDashboardDto> Handle(
            ReadSiteAnalyticsDashboardQuery request,
            CancellationToken cancellationToken)
        {
            var days = request.Days < 1
                ? ReadSiteAnalyticsDashboardQuery.DefaultDays
                : Math.Min(request.Days, ReadSiteAnalyticsDashboardQuery.MaxDays);

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var trendStart = today.AddDays(-(days - 1));
            var last7DaysStart = today.AddDays(-6);
            var last30DaysStart = today.AddDays(-29);
            var earliestDate = trendStart < last30DaysStart ? trendStart : last30DaysStart;

            var stats = await context.DailySiteStats
                .AsNoTracking()
                .Where(s => s.Date >= earliestDate && s.Date <= today)
                .OrderBy(s => s.Date)
                .Select(s => new DailySiteStatDto
                {
                    Date = s.Date,
                    UniqueVisitorsCount = s.UniqueVisitorsCount,
                    TotalPageViews = s.TotalPageViews,
                    TotalJobApplyClicks = s.TotalJobApplyClicks
                })
                .ToListAsync(cancellationToken);

            var statsByDate = stats.ToDictionary(s => s.Date);

            var dailyTrend = new List<DailySiteStatDto>(days);

            for (var date = trendStart; date <= today; date = date.AddDays(1))
            {
                dailyTrend.Add(statsByDate.TryGetValue(date, out var stat)
                    ? stat
                    : new DailySiteStatDto { Date = date });
            }

            var topInterestedJobs = await context.Jobs
                .AsNoTracking()
                .OrderByDescending(j => j.ApplyClicksCount)
                .ThenByDescending(j => j.ViewsCount)
                .Take(10)
                .Select(j => new TopInterestedJobDto
                {
                    JobId = j.Id,
                    TitleEn = j.TitleEn,
                    TitleAr = j.TitleAr,
                    PlatformId = j.PlatformId,
                    PlatformName = j.Platform.Name,
                    CategoryName = j.Category.Name,
                    ViewsCount = j.ViewsCount,
                    ApplyClicksCount = j.ApplyClicksCount,
                    Last30DaysApplyClicks = j.ActivityLogs.Count(a =>
                        a.EventType == VisitorEventType.JobApplyClick &&
                        a.CreatedAt >= DateTime.UtcNow.AddDays(-30)),
                    IsActive = j.IsActive
                })
                .ToListAsync(cancellationToken);

            return new SiteAnalyticsDashboardDto
            {
                Today = Summarize(stats, today),
                Last7Days = Summarize(stats, last7DaysStart),
                Last30Days = Summarize(stats, last30DaysStart),
                DailyTrend = dailyTrend,
                TopInterestedJobs = topInterestedJobs
            };
        }

        private static SiteAnalyticsSummaryDto Summarize(
            IReadOnlyCollection<DailySiteStatDto> stats,
            DateOnly fromDate)
        {
            var window = stats.Where(s => s.Date >= fromDate).ToList();

            return new SiteAnalyticsSummaryDto
            {
                UniqueVisitorsCount = window.Sum(s => s.UniqueVisitorsCount),
                TotalPageViews = window.Sum(s => s.TotalPageViews),
                TotalJobApplyClicks = window.Sum(s => s.TotalJobApplyClicks)
            };
        }
    }
}
