using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AITrainersHub.Infrastructure.Services.JobSync.Scrapers
{
    /// <summary>
    /// Scrapes public Lever job boards through the official postings API.
    /// The identifier is normally the Lever company slug; a full postings URL
    /// is also accepted for private or proxied boards.
    /// </summary>
    public sealed class LeverJobScraper : IJobScraperStrategy
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<LeverJobScraper> _logger;

        public LeverJobScraper(
            HttpClient httpClient,
            ILogger<LeverJobScraper> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public string ProviderName => "Lever";

        public async Task<IReadOnlyList<ScrapedJobRaw>> ScrapeAsync(
            string identifier,
            CancellationToken cancellationToken)
        {
            try
            {
                var board = identifier?.Trim();

                if (string.IsNullOrWhiteSpace(board))
                {
                    _logger.LogWarning("Lever synchronization skipped because the board identifier is empty.");
                    return Array.Empty<ScrapedJobRaw>();
                }

                var requestUrl = board.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                    ? board
                    : $"https://api.lever.co/v0/postings/{Uri.EscapeDataString(board)}?mode=json";

                using var response = await _httpClient.GetAsync(requestUrl, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Lever board {Board} returned status code {StatusCode}.",
                        board,
                        (int)response.StatusCode);
                    return Array.Empty<ScrapedJobRaw>();
                }

                var json = await response.Content.ReadAsStringAsync(cancellationToken);

                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;

                if (root.ValueKind == JsonValueKind.Object &&
                    ScraperJsonHelper.TryGetProperty(root, "data", out var data))
                {
                    root = data;
                }

                if (root.ValueKind != JsonValueKind.Array)
                {
                    _logger.LogWarning(
                        "Lever board {Board} returned an unexpected payload shape.",
                        board);
                    return Array.Empty<ScrapedJobRaw>();
                }

                var baseUri = Uri.TryCreate(requestUrl, UriKind.Absolute, out var parsedUri)
                    ? parsedUri
                    : null;

                var jobs = new List<ScrapedJobRaw>();

                foreach (var posting in root.EnumerateArray())
                {
                    var job = MapPosting(posting, baseUri);

                    if (job is not null)
                    {
                        jobs.Add(job);
                    }
                }

                _logger.LogInformation(
                    "Lever board {Board} yielded {JobCount} postings.",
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
                    "Lever synchronization failed for identifier {Identifier}.",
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
                ScraperJsonHelper.GetTextString(posting, "text", "title"),
                250);

            if (!ScraperJsonHelper.IsValidJobTitle(title))
            {
                return null;
            }

            var applyUrl = ScraperJsonHelper.ResolveUrl(
                ScraperJsonHelper.GetTextString(posting, "hostedUrl", "applyUrl"),
                baseUri);

            if (!ScraperJsonHelper.IsValidApplyUrl(
                    applyUrl,
                    ScraperJsonHelper.GetString(posting, "id", "_id")))
            {
                return null;
            }

            var externalJobId = ScraperJsonHelper.GetString(posting, "id", "_id")
                ?? ScraperJsonHelper.StableId(title, applyUrl);

            var description = ScraperJsonHelper.GetTextString(
                posting,
                "description",
                "descriptionPlain")?.Trim() ?? string.Empty;

            if (!ScraperJsonHelper.IsValidDescription(ScraperJsonHelper.StripHtml(description)))
            {
                return null;
            }

            var location = "Remote";
            var tags = new List<string>();

            if (ScraperJsonHelper.TryGetProperty(posting, "categories", out var categories) &&
                categories.ValueKind == JsonValueKind.Object)
            {
                var categoryLocation = ScraperJsonHelper.GetString(categories, "location");

                if (!string.IsNullOrWhiteSpace(categoryLocation))
                {
                    location = categoryLocation;
                }

                foreach (var propertyName in new[] { "team", "department", "commitment" })
                {
                    var value = ScraperJsonHelper.GetString(categories, propertyName);

                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        tags.Add(value);
                    }
                }
            }

            var workplaceType = ScraperJsonHelper.GetString(posting, "workplaceType");

            if (!string.IsNullOrWhiteSpace(workplaceType))
            {
                location = workplaceType;
            }

            if (ScraperJsonHelper.TryGetProperty(posting, "tags", out var tagArray))
            {
                if (tagArray.ValueKind == JsonValueKind.Array)
                {
                    tags.AddRange(tagArray.EnumerateArray()
                        .Where(item => item.ValueKind == JsonValueKind.String)
                        .Select(item => item.GetString())
                        .Where(item => !string.IsNullOrWhiteSpace(item))
                        .Select(item => item!));
                }
                else
                {
                    var value = ScraperJsonHelper.GetString(posting, "tags");

                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        tags.Add(value);
                    }
                }
            }

            if (ScraperJsonHelper.TryGetProperty(posting, "lists", out var lists) &&
                lists.ValueKind == JsonValueKind.Array)
            {
                foreach (var list in lists.EnumerateArray())
                {
                    var listTitle = ScraperJsonHelper.GetString(list, "text", "title");

                    if (!string.IsNullOrWhiteSpace(listTitle))
                    {
                        tags.Add(listTitle);
                    }
                }
            }

            var payText = ScraperJsonHelper.NormalizePayRange(
                ScraperJsonHelper.GetPayText(posting));
            var maxHourlyRate = ScraperJsonHelper.GetMaxHourlyRate(posting, payText);
            var postedAt = ScraperJsonHelper.GetDate(
                posting,
                "createdAt",
                "updatedAt",
                "publishedAt") ?? DateTime.UtcNow;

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
