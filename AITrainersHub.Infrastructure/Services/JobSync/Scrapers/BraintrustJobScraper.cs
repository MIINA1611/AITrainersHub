using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace AITrainersHub.Infrastructure.Services.JobSync.Scrapers
{
    /// <summary>
    /// Scrapes Braintrust's public job feed. The identifier may be a full URL
    /// (API endpoint or rendered job board) or a plain board name, in which case
    /// the public job-posts endpoint is used. Only AI-training, annotation,
    /// evaluation, RLHF and domain-expert roles are retained.
    /// </summary>
    public sealed class BraintrustJobScraper : IJobScraperStrategy
    {
        private const string DefaultJobsUrl = "https://app.usebraintrust.com/api/job_posts/?limit=100";

        private static readonly Regex AiTokenRegex = new(
            @"\b(?:ai|a\.i\.|ml|llm|nlp)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly string[] RelevanceKeywords =
        {
            "artificial intelligence",
            "machine learning",
            "data annotation",
            "data labeling",
            "data labelling",
            "evaluation",
            "evaluator",
            "rlhf",
            "reinforcement learning",
            "human feedback",
            "training data",
            "ai trainer",
            "prompt engineering",
            "prompt writing",
            "prompt",
            "domain expert",
            "subject matter expert",
            "coding",
            "software engineer",
            "software developer",
            "mathematics",
            "physics",
            "chemistry",
            "biology",
            "medicine",
            "clinical",
            "law",
            "legal",
            "finance",
            "accounting",
            "linguist",
            "translation",
            "localization",
            "audio",
            "speech",
            "transcription",
            "red team",
            "alignment",
            "safety",
            "expert"
        };

        private readonly HttpClient _httpClient;
        private readonly ILogger<BraintrustJobScraper> _logger;

        public BraintrustJobScraper(
            HttpClient httpClient,
            ILogger<BraintrustJobScraper> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public string ProviderName => "Braintrust";

        public async Task<IReadOnlyList<ScrapedJobRaw>> ScrapeAsync(
            string identifier,
            CancellationToken cancellationToken)
        {
            var requestedUri = TryResolveIdentifier(identifier);

            try
            {
                using var response = await _httpClient.GetAsync(requestedUri, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Braintrust feed {Url} returned status code {StatusCode}.",
                        requestedUri,
                        (int)response.StatusCode);
                    return Array.Empty<ScrapedJobRaw>();
                }

                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                var mediaType = response.Content.Headers.ContentType?.MediaType;
                var finalUri = response.RequestMessage?.RequestUri ?? requestedUri;

                var jobs = ExtractJobs(content, mediaType, finalUri);

                if (jobs.Count == 0)
                {
                    _logger.LogWarning(
                        "Braintrust feed {Url} did not contain any recognizable job postings.",
                        requestedUri);
                    return Array.Empty<ScrapedJobRaw>();
                }

                var relevantJobs = jobs
                    .Where(IsRelevant)
                    .GroupBy(job => job.ExternalJobId, StringComparer.OrdinalIgnoreCase)
                    .Select(group => group.First())
                    .Take(200)
                    .ToList();

                _logger.LogInformation(
                    "Braintrust feed {Url} yielded {TotalCount} postings, {RelevantCount} relevant to AI training.",
                    requestedUri,
                    jobs.Count,
                    relevantJobs.Count);

                return relevantJobs;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "Braintrust synchronization failed for identifier {Identifier}.",
                    identifier);
                return Array.Empty<ScrapedJobRaw>();
            }
        }

        private static Uri TryResolveIdentifier(string identifier)
        {
            if (Uri.TryCreate(identifier?.Trim(), UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                return uri;
            }

            return new Uri(DefaultJobsUrl);
        }

        private static List<ScrapedJobRaw> ExtractJobs(
            string content,
            string? mediaType,
            Uri finalUri)
        {
            var jobs = new List<ScrapedJobRaw>();

            if (ScraperJsonHelper.IsJsonContent(mediaType, content))
            {
                try
                {
                    using var document = JsonDocument.Parse(content);
                    jobs.AddRange(ScraperJsonHelper.ExtractJobsFromJsonRoot(document.RootElement, finalUri));
                }
                catch (JsonException)
                {
                    // Fall through to the HTML extraction modes below.
                }
            }

            if (jobs.Count == 0 && !string.IsNullOrWhiteSpace(content))
            {
                jobs.AddRange(ScraperJsonHelper.ExtractJsonLdJobs(content, finalUri));
            }

            if (jobs.Count == 0 && !string.IsNullOrWhiteSpace(content))
            {
                jobs.AddRange(ScraperJsonHelper.ExtractNextDataJobs(content, finalUri));
            }

            return jobs
                .GroupBy(job => job.ExternalJobId, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .ToList();
        }

        private static bool IsRelevant(ScrapedJobRaw job)
        {
            var text = $"{job.Title} {job.Description} {string.Join(' ', job.RawSkillsOrTags ?? Array.Empty<string>())}";

            if (AiTokenRegex.IsMatch(text))
            {
                return true;
            }

            return RelevanceKeywords.Any(keyword =>
                text.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }
    }
}
