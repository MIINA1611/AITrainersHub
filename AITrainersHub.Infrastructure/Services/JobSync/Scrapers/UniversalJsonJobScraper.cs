using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AITrainersHub.Infrastructure.Services.JobSync.Scrapers
{
    /// <summary>
    /// Best-effort scraper for modern SSR/Next.js AI-training job boards whose
    /// jobs are published as direct JSON, schema.org JSON-LD or an embedded
    /// <c>__NEXT_DATA__</c> payload. The identifier must be a full URL.
    /// </summary>
    public sealed class UniversalJsonJobScraper : IJobScraperStrategy
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<UniversalJsonJobScraper> _logger;

        public UniversalJsonJobScraper(
            HttpClient httpClient,
            ILogger<UniversalJsonJobScraper> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public string ProviderName => "UniversalWeb";

        public async Task<IReadOnlyList<ScrapedJobRaw>> ScrapeAsync(
            string identifier,
            CancellationToken cancellationToken)
        {
            try
            {
                if (!Uri.TryCreate(identifier?.Trim(), UriKind.Absolute, out var boardUri) ||
                    (boardUri.Scheme != Uri.UriSchemeHttp && boardUri.Scheme != Uri.UriSchemeHttps))
                {
                    _logger.LogWarning(
                        "UniversalWeb synchronization skipped because identifier {Identifier} is not a full URL.",
                        identifier);
                    return Array.Empty<ScrapedJobRaw>();
                }

                using var response = await _httpClient.GetAsync(boardUri, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "UniversalWeb board {Url} returned status code {StatusCode}.",
                        boardUri,
                        (int)response.StatusCode);
                    return Array.Empty<ScrapedJobRaw>();
                }

                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                var mediaType = response.Content.Headers.ContentType?.MediaType;
                var finalUri = response.RequestMessage?.RequestUri ?? boardUri;

                var jobs = ExtractJobs(content, mediaType, finalUri)
                    .Where(IsStrictlyValidJob)
                    .ToList();

                if (jobs.Count == 0)
                {
                    _logger.LogWarning(
                        "UniversalWeb board {Url} did not expose valid JSON, JobPosting JSON-LD or __NEXT_DATA__ jobs.",
                        boardUri);
                    return Array.Empty<ScrapedJobRaw>();
                }

                var deduplicated = jobs
                    .GroupBy(job => job.ExternalJobId, StringComparer.OrdinalIgnoreCase)
                    .Select(group => group.First())
                    .Take(250)
                    .ToList();

                _logger.LogInformation(
                    "UniversalWeb board {Url} yielded {JobCount} postings.",
                    boardUri,
                    deduplicated.Count);

                return deduplicated;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "UniversalWeb synchronization failed for board {Url}.",
                    identifier);
                return Array.Empty<ScrapedJobRaw>();
            }
        }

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

            // Mode 1: the endpoint itself returned JSON (including Next.js data
            // endpoints and public job APIs).
            if (ScraperJsonHelper.IsJsonContent(mediaType, content))
            {
                try
                {
                    using var document = JsonDocument.Parse(content);
                    jobs.AddRange(ScraperJsonHelper.ExtractJobsFromJsonRoot(document.RootElement, finalUri));
                }
                catch (JsonException)
                {
                    // The response looked like JSON but was malformed. Try the
                    // HTML extraction modes instead of failing the sync.
                }
            }

            // Mode 2: schema.org JobPosting blocks embedded in HTML.
            if (jobs.Count == 0)
            {
                jobs.AddRange(ScraperJsonHelper.ExtractJsonLdJobs(content, finalUri));
            }

            // Mode 3: Next.js __NEXT_DATA__ SSR payload.
            if (jobs.Count == 0)
            {
                jobs.AddRange(ScraperJsonHelper.ExtractNextDataJobs(content, finalUri));
            }

            return jobs;
        }
    }
}
