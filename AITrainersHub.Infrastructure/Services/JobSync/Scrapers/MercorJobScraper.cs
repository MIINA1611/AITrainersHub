using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AITrainersHub.Infrastructure.Services.JobSync.Scrapers
{
    /// <summary>
    /// Scrapes Mercor's public job board. Mercor renders most of its catalogue
    /// client-side, so this strategy only accepts genuine JobPosting JSON-LD or
    /// embedded Next.js job objects. When the page exposes only UI filter
    /// values, the scraper returns an empty list instead of fabricating jobs
    /// from numeric badges.
    /// </summary>
    public sealed class MercorJobScraper : IJobScraperStrategy
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<MercorJobScraper> _logger;

        public MercorJobScraper(
            HttpClient httpClient,
            ILogger<MercorJobScraper> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public string ProviderName => "Mercor";

        public async Task<IReadOnlyList<ScrapedJobRaw>> ScrapeAsync(
            string identifier,
            CancellationToken cancellationToken)
        {
            try
            {
                if (!Uri.TryCreate(identifier?.Trim(), UriKind.Absolute, out var boardUri) ||
                    (boardUri.Scheme != Uri.UriSchemeHttp && boardUri.Scheme != Uri.UriSchemeHttps) ||
                    !IsMercorHost(boardUri.Host))
                {
                    _logger.LogWarning(
                        "Mercor synchronization skipped because identifier {Identifier} is not a mercor.com URL.",
                        identifier);
                    return Array.Empty<ScrapedJobRaw>();
                }

                using var response = await _httpClient.GetAsync(boardUri, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Mercor board {Url} returned status code {StatusCode}.",
                        boardUri,
                        (int)response.StatusCode);
                    return Array.Empty<ScrapedJobRaw>();
                }

                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                var mediaType = response.Content.Headers.ContentType?.MediaType;
                var finalUri = response.RequestMessage?.RequestUri ?? boardUri;

                var jobs = ExtractJobs(content, mediaType, finalUri)
                    .Where(IsStrictlyValidJob)
                    .GroupBy(job => job.ExternalJobId, StringComparer.OrdinalIgnoreCase)
                    .Select(group => group.First())
                    .Take(250)
                    .ToList();

                if (jobs.Count == 0)
                {
                    _logger.LogWarning(
                        "Mercor board {Url} did not expose a public job feed with valid postings; no jobs were imported.",
                        boardUri);
                    return Array.Empty<ScrapedJobRaw>();
                }

                _logger.LogInformation(
                    "Mercor board {Url} yielded {JobCount} postings.",
                    boardUri,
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
                    "Mercor synchronization failed for identifier {Identifier}.",
                    identifier);
                return Array.Empty<ScrapedJobRaw>();
            }
        }

        private static bool IsMercorHost(string host)
            => host.Equals("mercor.com", StringComparison.OrdinalIgnoreCase)
                || host.EndsWith(".mercor.com", StringComparison.OrdinalIgnoreCase);

        private static bool IsStrictlyValidJob(ScrapedJobRaw job)
            => ScraperJsonHelper.IsValidJobTitle(job.Title)
                && ScraperJsonHelper.IsValidDescription(
                    ScraperJsonHelper.StripHtml(job.Description))
                && ScraperJsonHelper.IsValidApplyUrl(job.ApplyUrl, job.ExternalJobId);

        private static List<ScrapedJobRaw> ExtractJobs(
            string content,
            string? mediaType,
            Uri finalUri)
        {
            var jobs = new List<ScrapedJobRaw>();

            if (string.IsNullOrWhiteSpace(content))
            {
                return jobs;
            }

            if (ScraperJsonHelper.IsJsonContent(mediaType, content))
            {
                try
                {
                    using var document = JsonDocument.Parse(content);
                    jobs.AddRange(ScraperJsonHelper.ExtractJobsFromJsonRoot(document.RootElement, finalUri));
                }
                catch (JsonException)
                {
                    // Try the HTML extraction modes below.
                }
            }

            if (jobs.Count == 0)
            {
                jobs.AddRange(ScraperJsonHelper.ExtractJsonLdJobs(content, finalUri));
            }

            if (jobs.Count == 0)
            {
                jobs.AddRange(ScraperJsonHelper.ExtractNextDataJobs(content, finalUri));
            }

            return jobs;
        }
    }
}
