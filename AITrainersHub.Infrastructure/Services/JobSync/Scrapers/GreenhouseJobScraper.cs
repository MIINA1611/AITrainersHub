using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AITrainersHub.Infrastructure.Services.JobSync.Scrapers
{
    /// <summary>
    /// Scrapes public Greenhouse job boards through the boards API.
    /// </summary>
    public sealed class GreenhouseJobScraper : IJobScraperStrategy
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<GreenhouseJobScraper> _logger;

        public GreenhouseJobScraper(
            HttpClient httpClient,
            ILogger<GreenhouseJobScraper> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public string ProviderName => "Greenhouse";

        public async Task<IReadOnlyList<ScrapedJobRaw>> ScrapeAsync(
            string identifier,
            CancellationToken cancellationToken)
        {
            try
            {
                var board = identifier?.Trim();

                if (string.IsNullOrWhiteSpace(board))
                {
                    _logger.LogWarning("Greenhouse synchronization skipped because the board identifier is empty.");
                    return Array.Empty<ScrapedJobRaw>();
                }

                var requestUrl = board.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                    ? board
                    : $"https://boards-api.greenhouse.io/v1/boards/{Uri.EscapeDataString(board)}/jobs?content=true";

                using var response = await _httpClient.GetAsync(requestUrl, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Greenhouse board {Board} returned status code {StatusCode}.",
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
                        "Greenhouse board {Board} returned an unexpected payload shape.",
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
                    "Greenhouse board {Board} yielded {JobCount} postings.",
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
                    "Greenhouse synchronization failed for identifier {Identifier}.",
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

            var title = ScraperJsonHelper.Truncate(
                ScraperJsonHelper.GetTextString(posting, "title", "name"),
                250);

            if (!ScraperJsonHelper.IsValidJobTitle(title))
            {
                return null;
            }

            var applyUrl = ScraperJsonHelper.ResolveUrl(
                ScraperJsonHelper.GetTextString(posting, "absolute_url", "url"),
                baseUri);

            if (!ScraperJsonHelper.IsValidApplyUrl(
                    applyUrl,
                    ScraperJsonHelper.GetString(posting, "id", "internal_job_id")))
            {
                return null;
            }

            var externalJobId = ScraperJsonHelper.GetString(posting, "id", "internal_job_id")
                ?? ScraperJsonHelper.StableId(title, applyUrl);

            var description = ScraperJsonHelper.GetTextString(posting, "content", "description")
                ?.Trim() ?? string.Empty;

            if (!ScraperJsonHelper.IsValidDescription(ScraperJsonHelper.StripHtml(description)))
            {
                return null;
            }

            var location = ScraperJsonHelper.GetString(posting, "location")
                ?? ScraperJsonHelper.GetString(posting, "location_name")
                ?? "Remote";

            var tags = new List<string>();

            foreach (var propertyName in new[] { "departments", "offices" })
            {
                if (!ScraperJsonHelper.TryGetProperty(posting, propertyName, out var collection) ||
                    collection.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var item in collection.EnumerateArray())
                {
                    var value = ScraperJsonHelper.GetString(item, "name", "title");

                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        tags.Add(value);
                    }
                }
            }

            if (ScraperJsonHelper.TryGetProperty(posting, "metadata", out var metadata) &&
                metadata.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in metadata.EnumerateArray())
                {
                    var name = ScraperJsonHelper.GetString(item, "name", "label");
                    var value = ScraperJsonHelper.GetString(item, "value", "text");

                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        tags.Add(string.IsNullOrWhiteSpace(name) ? value : $"{name}: {value}");
                    }
                }
            }

            var payText = ScraperJsonHelper.NormalizePayRange(
                ExtractPayText(posting) ?? ScraperJsonHelper.GetPayText(posting));
            var maxHourlyRate = ScraperJsonHelper.GetMaxHourlyRate(posting, payText);
            var postedAt = ScraperJsonHelper.GetDate(
                posting,
                "updated_at",
                "first_published",
                "created_at",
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

        private static string? ExtractPayText(JsonElement posting)
        {
            if (!ScraperJsonHelper.TryGetProperty(posting, "pay_input_ranges", out var ranges) ||
                ranges.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var range = ranges.EnumerateArray().FirstOrDefault();

            if (range.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var minimum = ScraperJsonHelper.GetDecimal(range, "min_cents", "minCents");
            var maximum = ScraperJsonHelper.GetDecimal(range, "max_cents", "maxCents");

            if (!minimum.HasValue && !maximum.HasValue)
            {
                return null;
            }

            if (minimum.HasValue)
            {
                minimum = Math.Round(minimum.Value / 100m, 2);
            }

            if (maximum.HasValue)
            {
                maximum = Math.Round(maximum.Value / 100m, 2);
            }

            var currency = ScraperJsonHelper.GetString(range, "currency_type", "currency") ?? "USD";
            var interval = ScraperJsonHelper.GetString(range, "interval", "unit") ?? string.Empty;

            var unitSuffix = interval.ToLowerInvariant() switch
            {
                "hour" or "hourly" => " / hour",
                "year" or "annual" => " / year",
                "month" or "monthly" => " / month",
                "week" or "weekly" => " / week",
                "day" or "daily" => " / day",
                _ => string.Empty
            };

            if (minimum.HasValue && maximum.HasValue)
            {
                return string.Create(
                    CultureInfo.InvariantCulture,
                    $"{currency} {minimum.Value:0.##} - {maximum.Value:0.##}{unitSuffix}");
            }

            return string.Create(
                CultureInfo.InvariantCulture,
                $"{currency} {(minimum ?? maximum)!.Value:0.##}{unitSuffix}");
        }
    }
}
