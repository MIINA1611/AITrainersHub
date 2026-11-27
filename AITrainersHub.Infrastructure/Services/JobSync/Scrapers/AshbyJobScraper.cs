using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AITrainersHub.Infrastructure.Services.JobSync.Scrapers
{
    /// <summary>
    /// Scrapes public Ashby job boards through the posting API.
    /// </summary>
    public sealed class AshbyJobScraper : IJobScraperStrategy
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<AshbyJobScraper> _logger;

        public AshbyJobScraper(
            HttpClient httpClient,
            ILogger<AshbyJobScraper> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public string ProviderName => "Ashby";

        public async Task<IReadOnlyList<ScrapedJobRaw>> ScrapeAsync(
            string identifier,
            CancellationToken cancellationToken)
        {
            try
            {
                var board = identifier?.Trim();

                if (string.IsNullOrWhiteSpace(board))
                {
                    _logger.LogWarning("Ashby synchronization skipped because the board identifier is empty.");
                    return Array.Empty<ScrapedJobRaw>();
                }

                var requestUrl = board.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                    ? board
                    : $"https://api.ashbyhq.com/posting-api/job-board/{Uri.EscapeDataString(board)}?includeCompensation=true";

                using var response = await _httpClient.GetAsync(requestUrl, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Ashby board {Board} returned status code {StatusCode}.",
                        board,
                        (int)response.StatusCode);
                    return Array.Empty<ScrapedJobRaw>();
                }

                var json = await response.Content.ReadAsStringAsync(cancellationToken);

                using var document = JsonDocument.Parse(json);

                if (!ScraperJsonHelper.TryGetProperty(document.RootElement, "jobs", out var jobsElement) ||
                    jobsElement.ValueKind != JsonValueKind.Array)
                {
                    _logger.LogWarning(
                        "Ashby board {Board} returned an unexpected payload shape.",
                        board);
                    return Array.Empty<ScrapedJobRaw>();
                }

                var baseUri = Uri.TryCreate(requestUrl, UriKind.Absolute, out var parsedUri)
                    ? parsedUri
                    : null;

                var jobs = new List<ScrapedJobRaw>();

                foreach (var posting in jobsElement.EnumerateArray())
                {
                    var job = MapPosting(posting, baseUri);

                    if (job is not null)
                    {
                        jobs.Add(job);
                    }
                }

                _logger.LogInformation(
                    "Ashby board {Board} yielded {JobCount} postings.",
                    board,
                    jobs.Count);

                return jobs;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "Ashby synchronization failed for identifier {Identifier}.",
                    identifier);
                return Array.Empty<ScrapedJobRaw>();
            }
        }

        private static ScrapedJobRaw? MapPosting(JsonElement posting, Uri? baseUri)
        {
            if (posting.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (ScraperJsonHelper.TryGetProperty(posting, "isListed", out var isListed) &&
                isListed.ValueKind == JsonValueKind.False)
            {
                return null;
            }

            var title = ScraperJsonHelper.Truncate(
                ScraperJsonHelper.GetTextString(posting, "title", "name"),
                250);

            if (!ScraperJsonHelper.IsValidJobTitle(title))
            {
                return null;
            }

            var applyUrl = ScraperJsonHelper.ResolveUrl(
                ScraperJsonHelper.GetTextString(posting, "applyUrl", "jobUrl", "url", "externalLink"),
                baseUri);

            if (!ScraperJsonHelper.IsValidApplyUrl(
                    applyUrl,
                    ScraperJsonHelper.GetString(posting, "id", "jobId")))
            {
                return null;
            }

            var externalJobId = ScraperJsonHelper.GetString(posting, "id", "jobId")
                ?? ScraperJsonHelper.StableId(title, applyUrl);

            var description = ScraperJsonHelper.GetTextString(
                posting,
                "descriptionHtml",
                "descriptionPlain",
                "description")?.Trim() ?? string.Empty;

            if (!ScraperJsonHelper.IsValidDescription(ScraperJsonHelper.StripHtml(description)))
            {
                return null;
            }

            var location = ScraperJsonHelper.GetString(posting, "location", "locationName")
                ?? "Remote";

            if (ScraperJsonHelper.TryGetProperty(posting, "secondaryLocations", out var secondary) &&
                secondary.ValueKind == JsonValueKind.Array)
            {
                var secondaryNames = secondary.EnumerateArray()
                    .Select(item => ScraperJsonHelper.GetString(item, "location", "name", "locationName"))
                    .Where(item => !string.IsNullOrWhiteSpace(item))
                    .ToList();

                if (secondaryNames.Count > 0)
                {
                    location = $"{location}; {string.Join("; ", secondaryNames)}";
                }
            }

            var tags = new List<string>();

            foreach (var propertyName in new[] { "department", "team", "employmentType", "employment_type" })
            {
                var value = ScraperJsonHelper.GetString(posting, propertyName);

                if (!string.IsNullOrWhiteSpace(value))
                {
                    tags.Add(value);
                }
            }

            if (ScraperJsonHelper.TryGetProperty(posting, "secondaryLocations", out var secondaryTags) &&
                secondaryTags.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in secondaryTags.EnumerateArray())
                {
                    var value = ScraperJsonHelper.GetString(item, "location", "name", "locationName");

                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        tags.Add(value);
                    }
                }
            }

            var payText = ScraperJsonHelper.NormalizePayRange(
                ScraperJsonHelper.GetPayText(posting));
            var maxHourlyRate = ScraperJsonHelper.GetMaxHourlyRate(posting, payText);
            var postedAt = ScraperJsonHelper.GetDate(
                posting,
                "publishedAt",
                "publishedDate",
                "createdAt",
                "updatedAt") ?? DateTime.UtcNow;

            return new ScrapedJobRaw(
                ScraperJsonHelper.Truncate(externalJobId, 200),
                title,
                description,
                ScraperJsonHelper.Truncate(location, 150),
                ScraperJsonHelper.Truncate(applyUrl, 1000),
                postedAt,
                ScraperJsonHelper.Truncate(payText, 45),
                maxHourlyRate,
                tags
                    .Select(tag => ScraperJsonHelper.Truncate(tag, 60))
                    .Where(tag => !string.IsNullOrWhiteSpace(tag))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(20)
                    .ToList());
        }
    }
}
