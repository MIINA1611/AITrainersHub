namespace AITrainersHub.Application.Features.Jobs.DTOs
{
    /// <summary>
    /// Outcome of an external job-board synchronization batch.
    /// </summary>
    public class SyncPlatformJobsBatchResultDto
    {
        public int AddedCount { get; set; }
        public int UpdatedCount { get; set; }
        public int DeactivatedCount { get; set; }
        public int TotalProcessed => AddedCount + UpdatedCount;
    }
}
