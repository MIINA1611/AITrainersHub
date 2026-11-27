using AITrainersHub.Application.Features.Jobs.Commands;
using AITrainersHub.Application.Features.Jobs.DTOs;
using AITrainersHub.Application.Interfaces;
using AITrainersHub.Domain.Models;
using AITrainersHub.Infrastructure.Services.JobSync.Scrapers;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AITrainersHub.Infrastructure.Services.JobSync
{
    /// <summary>
    /// Resolves the configured scraper for each platform, maps the scraped
    /// postings onto the application's <see cref="SyncedJobPayload"/> contract
    /// and dispatches the existing sync command through MediatR.
    /// </summary>
    public sealed class PlatformJobSyncService : IPlatformJobSyncService
    {
        private const string GeneralCategoryName = "General Insights";

        private static readonly Dictionary<string, string> ProviderAliases = new(
            StringComparer.OrdinalIgnoreCase)
        {
            ["universal"] = "UniversalWeb",
            ["universaljson"] = "UniversalWeb",
            ["universalweb"] = "UniversalWeb",
            ["json"] = "UniversalWeb",
            ["jsonld"] = "UniversalWeb",
            ["nextjs"] = "UniversalWeb",
            ["mercor"] = "Mercor"
        };

        private readonly IAITrainerHubDbContext _context;
        private readonly IMediator _mediator;
        private readonly IReadOnlyDictionary<string, IJobScraperStrategy> _scrapers;
        private readonly JobMetadataExtractor _metadataExtractor;
        private readonly JobSyncOptions _options;
        private readonly ILogger<PlatformJobSyncService> _logger;

        public PlatformJobSyncService(
            IAITrainerHubDbContext context,
            IMediator mediator,
            IEnumerable<IJobScraperStrategy> scrapers,
            JobMetadataExtractor metadataExtractor,
            IOptions<JobSyncOptions> options,
            ILogger<PlatformJobSyncService> logger)
        {
            _context = context;
            _mediator = mediator;
            _metadataExtractor = metadataExtractor;
            _options = options.Value;
            _logger = logger;

            _scrapers = scrapers
                .GroupBy(scraper => scraper.ProviderName, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.First(),
                    StringComparer.OrdinalIgnoreCase);
        }

        public async Task SyncAllConfiguredPlatformsAsync(
            CancellationToken cancellationToken = default)
        {
            var platforms = await _context.Platforms
                .AsNoTracking()
                .Where(platform =>
                    platform.JobBoardProvider != null &&
                    platform.JobBoardProvider != string.Empty &&
                    platform.JobBoardIdentifier != null &&
                    platform.JobBoardIdentifier != string.Empty)
                .OrderBy(platform => platform.Name)
                .ToListAsync(cancellationToken);

            if (platforms.Count == 0)
            {
                _logger.LogInformation(
                    "Job synchronization skipped because no platform has a job-board provider configured.");
                return;
            }

            var categories = await LoadCategoriesAsync(cancellationToken);

            if (categories.Count == 0)
            {
                _logger.LogWarning(
                    "Job synchronization aborted because the Categories table is empty.");
                return;
            }

            var categoriesByName = IndexCategories(categories);

            foreach (var platform in platforms)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                try
                {
                    await SyncPlatformCoreAsync(
                        platform,
                        categories,
                        categoriesByName,
                        cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "Job synchronization failed for platform {PlatformName} ({PlatformId}).",
                        platform.Name,
                        platform.Id);
                }
            }
        }

        public async Task<SyncPlatformJobsBatchResultDto?> SyncPlatformAsync(
            Guid platformId,
            CancellationToken cancellationToken = default)
        {
            var platform = await _context.Platforms
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == platformId, cancellationToken);

            if (platform is null)
            {
                _logger.LogWarning(
                    "Job synchronization skipped because platform {PlatformId} was not found.",
                    platformId);
                return null;
            }

            var categories = await LoadCategoriesAsync(cancellationToken);

            if (categories.Count == 0)
            {
                _logger.LogWarning(
                    "Job synchronization aborted because the Categories table is empty.");
                return null;
            }

            return await SyncPlatformCoreAsync(
                platform,
                categories,
                IndexCategories(categories),
                cancellationToken);
        }

        private async Task<SyncPlatformJobsBatchResultDto?> SyncPlatformCoreAsync(
            Platform platform,
            IReadOnlyCollection<Category> categories,
            IReadOnlyDictionary<string, Category> categoriesByName,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(platform.JobBoardProvider) ||
                string.IsNullOrWhiteSpace(platform.JobBoardIdentifier))
            {
                _logger.LogDebug(
                    "Platform {PlatformName} has no job-board provider/identifier configured.",
                    platform.Name);
                return null;
            }

            var scraper = ResolveScraper(platform.JobBoardProvider);

            if (IsMercorIdentifier(platform.JobBoardIdentifier) &&
                _scrapers.TryGetValue("Mercor", out var mercorScraper))
            {
                // Existing installations still store the Mercor platform as
                // UniversalWeb. Route those rows to the dedicated Mercor
                // strategy so UI filter numbers can never become jobs.
                scraper = mercorScraper;
            }

            if (scraper is null)
            {
                _logger.LogWarning(
                    "No scraper strategy is registered for provider {Provider} (platform {PlatformName}).",
                    platform.JobBoardProvider,
                    platform.Name);
                return null;
            }

            IReadOnlyList<ScrapedJobRaw> scrapedJobs;

            try
            {
                scrapedJobs = await scraper.ScrapeAsync(
                    platform.JobBoardIdentifier.Trim(),
                    cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Scraper {Provider} failed for platform {PlatformName}.",
                    scraper.ProviderName,
                    platform.Name);
                return null;
            }

            if (scrapedJobs.Count == 0)
            {
                // An empty payload is treated as a transient provider failure.
                // Skipping the batch prevents the sync handler from deactivating
                // every previously synchronized job for this platform.
                _logger.LogWarning(
                    "Scraper {Provider} returned no jobs for platform {PlatformName}; the existing jobs were left unchanged.",
                    scraper.ProviderName,
                    platform.Name);
                return null;
            }

            var maximumJobs = Math.Max(1, _options.MaxJobsPerPlatform);
            var payloads = new List<SyncedJobPayload>();
            var seenExternalIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var scrapedJob in scrapedJobs)
            {
                if (payloads.Count >= maximumJobs)
                {
                    _logger.LogWarning(
                        "Platform {PlatformName} returned more than {MaximumJobs} jobs; the extra postings were ignored.",
                        platform.Name,
                        maximumJobs);
                    break;
                }

                var payload = BuildPayload(
                    scrapedJob,
                    categories,
                    categoriesByName);

                if (payload is null)
                {
                    continue;
                }

                if (!seenExternalIds.Add(payload.ExternalJobId))
                {
                    continue;
                }

                payloads.Add(payload);
            }

            if (payloads.Count == 0)
            {
                _logger.LogWarning(
                    "Scraper {Provider} returned {JobCount} jobs for platform {PlatformName}, but none had a usable apply URL and category.",
                    scraper.ProviderName,
                    scrapedJobs.Count,
                    platform.Name);
                return null;
            }

            var command = new SyncPlatformJobsBatchCommand(
                platform.Id,
                scraper.ProviderName,
                payloads);

            var result = await _mediator.Send(command, cancellationToken);

            _logger.LogInformation(
                "Platform {PlatformName} synchronized through {Provider}: {Added} added, {Updated} updated, {Deactivated} deactivated.",
                platform.Name,
                scraper.ProviderName,
                result.AddedCount,
                result.UpdatedCount,
                result.DeactivatedCount);

            return result;
        }

        private SyncedJobPayload? BuildPayload(
            ScrapedJobRaw scrapedJob,
            IReadOnlyCollection<Category> categories,
            IReadOnlyDictionary<string, Category> categoriesByName)
        {
            var title = ScraperJsonHelper.Truncate(scrapedJob.Title, 250);

            if (!ScraperJsonHelper.IsValidJobTitle(title))
            {
                _logger.LogDebug(
                    "Scraped job {Title} was skipped because its title is not a valid posting title.",
                    scrapedJob.Title);
                return null;
            }

            if (!Uri.TryCreate(scrapedJob.ApplyUrl?.Trim(), UriKind.Absolute, out var applyUri) ||
                !ScraperJsonHelper.IsValidApplyUrl(
                    applyUri.ToString(),
                    scrapedJob.ExternalJobId))
            {
                _logger.LogDebug(
                    "Scraped job {Title} was skipped because its apply URL is invalid.",
                    title);
                return null;
            }

            var description = _metadataExtractor.CleanDescription(scrapedJob.Description);

            if (!ScraperJsonHelper.IsValidDescription(description))
            {
                _logger.LogDebug(
                    "Scraped job {Title} was skipped because its description is missing or too short.",
                    title);
                return null;
            }

            var externalJobId = string.IsNullOrWhiteSpace(scrapedJob.ExternalJobId)
                ? ScraperJsonHelper.StableId(title, applyUri.ToString())
                : scrapedJob.ExternalJobId.Trim();

            var metadata = _metadataExtractor.Extract(scrapedJob);
            var category = ResolveCategory(metadata.CategoryName, categories, categoriesByName);

            if (category is null)
            {
                return null;
            }

            return new SyncedJobPayload
            {
                ExternalJobId = ScraperJsonHelper.Truncate(externalJobId, 200),
                CategoryId = category.Id,
                TitleEn = title,
                TitleAr = null,
                SummaryEn = ScraperJsonHelper.Truncate(metadata.SummaryEn, 600),
                SummaryAr = null,
                DescriptionEn = description,
                DescriptionAr = null,
                Location = ScraperJsonHelper.Truncate(
                    string.IsNullOrWhiteSpace(scrapedJob.Location) ? "Remote" : scrapedJob.Location,
                    150),
                ApplyUrl = ScraperJsonHelper.Truncate(applyUri.ToString(), 1000),
                PayRange = ScraperJsonHelper.NormalizePayRange(metadata.PayRange),
                MaxHourlyRate = ScraperJsonHelper.IsValidHourlyRate(metadata.MaxHourlyRate)
                    ? metadata.MaxHourlyRate
                    : null,
                RequiredSkills = ScraperJsonHelper.Truncate(metadata.RequiredSkills, 500),
                SupportedLanguages = ScraperJsonHelper.Truncate(metadata.SupportedLanguages, 250),
                RequiresExperience = metadata.RequiresExperience,
                PostedAt = NormalizePostedAt(scrapedJob.PostedAt)
            };
        }

        private static bool IsMercorIdentifier(string? identifier)
            => Uri.TryCreate(identifier?.Trim(), UriKind.Absolute, out var uri) &&
                (uri.Host.Equals("mercor.com", StringComparison.OrdinalIgnoreCase) ||
                 uri.Host.EndsWith(".mercor.com", StringComparison.OrdinalIgnoreCase));

        private IJobScraperStrategy? ResolveScraper(string provider)
        {
            var normalized = provider.Trim();

            if (_scrapers.TryGetValue(normalized, out var scraper))
            {
                return scraper;
            }

            var compact = new string(normalized
                .Where(char.IsLetterOrDigit)
                .ToArray());

            if (ProviderAliases.TryGetValue(compact, out var canonical) &&
                _scrapers.TryGetValue(canonical, out scraper))
            {
                return scraper;
            }

            return _scrapers.Values.FirstOrDefault(item =>
                string.Equals(
                    new string(item.ProviderName.Where(char.IsLetterOrDigit).ToArray()),
                    compact,
                    StringComparison.OrdinalIgnoreCase));
        }

        private Category? ResolveCategory(
            string? categoryName,
            IReadOnlyCollection<Category> categories,
            IReadOnlyDictionary<string, Category> categoriesByName)
        {
            if (!string.IsNullOrWhiteSpace(categoryName) &&
                categoriesByName.TryGetValue(categoryName.Trim(), out var category))
            {
                return category;
            }

            if (categoriesByName.TryGetValue(GeneralCategoryName, out var generalCategory))
            {
                return generalCategory;
            }

            var fallback = categories
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();

            if (fallback is null)
            {
                _logger.LogWarning(
                    "Scraped job {Category} could not be mapped because no categories exist.",
                    categoryName);
            }

            return fallback;
        }

        private async Task<List<Category>> LoadCategoriesAsync(CancellationToken cancellationToken)
            => await _context.Categories
                .AsNoTracking()
                .OrderBy(category => category.Name)
                .ToListAsync(cancellationToken);

        private static Dictionary<string, Category> IndexCategories(
            IEnumerable<Category> categories)
            => categories
                .Where(category => !string.IsNullOrWhiteSpace(category.Name))
                .GroupBy(category => category.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.First(),
                    StringComparer.OrdinalIgnoreCase);

        private static DateTime NormalizePostedAt(DateTime postedAt)
        {
            var normalized = postedAt.Kind switch
            {
                DateTimeKind.Local => postedAt.ToUniversalTime(),
                DateTimeKind.Unspecified => DateTime.SpecifyKind(postedAt, DateTimeKind.Utc),
                _ => postedAt
            };

            var now = DateTime.UtcNow;

            if (normalized.Year < 2000 || normalized > now.AddDays(1))
            {
                return now;
            }

            return normalized;
        }
    }
}
