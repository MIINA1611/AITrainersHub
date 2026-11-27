using AITrainersHub.Application.Features.Analytics.Queries;

namespace AITrainersHub.Application.Features.Analytics.Handlers
{
    /// <summary>
    /// Centralizes the analytics cache keys invalidated by tracking commands.
    /// </summary>
    internal static class AnalyticsCacheKeys
    {
        public const string DashboardMaster = nameof(ReadSiteAnalyticsDashboardQuery);

        public static string Dashboard(int days)
        {
            var normalizedDays = days < 1
                ? ReadSiteAnalyticsDashboardQuery.DefaultDays
                : days;

            return normalizedDays == ReadSiteAnalyticsDashboardQuery.DefaultDays
                ? DashboardMaster
                : $"{DashboardMaster}_{normalizedDays}";
        }

        public static void AddDashboardInvalidation(HashSet<string> cacheKeys)
        {
            cacheKeys.Add(DashboardMaster);
            cacheKeys.Add($"{DashboardMaster}_7");
        }
    }
}
