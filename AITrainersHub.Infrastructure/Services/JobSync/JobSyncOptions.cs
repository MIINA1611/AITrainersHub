namespace AITrainersHub.Infrastructure.Services.JobSync
{
    /// <summary>
    /// Configuration for the automated job-board synchronization hosted service.
    /// Safe defaults are used when the "JobSync" configuration section is absent.
    /// </summary>
    public sealed class JobSyncOptions
    {
        public const string SectionName = "JobSync";

        /// <summary>
        /// When false the background service starts but performs no work.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Delay before the first synchronization run. This gives the
        /// application time to finish startup and database seeding.
        /// </summary>
        public int StartupDelaySeconds { get; set; } = 45;

        /// <summary>
        /// How often the full synchronization runs, in hours. Minimum one hour.
        /// </summary>
        public int SyncIntervalHours { get; set; } = 6;

        /// <summary>
        /// Safety cap on the number of jobs accepted from a single platform in
        /// one synchronization run.
        /// </summary>
        public int MaxJobsPerPlatform { get; set; } = 150;
    }
}
