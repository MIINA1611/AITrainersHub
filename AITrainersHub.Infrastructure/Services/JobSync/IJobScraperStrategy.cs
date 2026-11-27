namespace AITrainersHub.Infrastructure.Services.JobSync
{
    /// <summary>
    /// Contract implemented by every external job-board scraper. A strategy is
    /// responsible for a single provider and converts the provider payload into
    /// the provider-neutral <see cref="ScrapedJobRaw"/> shape.
    /// </summary>
    public interface IJobScraperStrategy
    {
        /// <summary>
        /// Provider key stored in <c>Platform.JobBoardProvider</c> (for example
        /// "Greenhouse", "Ashby", "Lever", "Braintrust" or "UniversalWeb").
        /// </summary>
        string ProviderName { get; }

        /// <summary>
        /// Fetches and maps the jobs advertised by a job board.
        /// </summary>
        /// <param name="identifier">
        /// Board token, company slug or full URL, depending on the provider.
        /// </param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<IReadOnlyList<ScrapedJobRaw>> ScrapeAsync(
            string identifier,
            CancellationToken cancellationToken);
    }
}
