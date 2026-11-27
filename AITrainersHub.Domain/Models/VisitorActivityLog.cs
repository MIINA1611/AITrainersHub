using static AITrainersHub.Domain.Enums.VisitorEnums;

namespace AITrainersHub.Domain.Models
{
    public class VisitorActivityLog
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string VisitorHash { get; set; } = string.Empty;
        public VisitorEventType EventType { get; set; }

        public Guid? JobId { get; set; }
        public Job? Job { get; set; }

        public Guid? PlatformId { get; set; }
        public Platform? Platform { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Parameterless constructor used by Entity Framework Core only.
        /// </summary>
        private VisitorActivityLog()
        {
        }

        public VisitorActivityLog(
            string visitorHash,
            VisitorEventType eventType,
            Guid? jobId = null,
            Guid? platformId = null)
        {
            VisitorHash = visitorHash.Trim();
            EventType = eventType;
            JobId = jobId;
            PlatformId = platformId;
            CreatedAt = DateTime.UtcNow;
        }

        public static VisitorActivityLog CreateSiteVisit(string visitorHash)
            => new(visitorHash, VisitorEventType.SiteVisit);

        public static VisitorActivityLog CreateJobView(string visitorHash, Guid jobId)
            => new(visitorHash, VisitorEventType.JobView, jobId);

        public static VisitorActivityLog CreateJobApplyClick(string visitorHash, Guid jobId, Guid platformId)
            => new(visitorHash, VisitorEventType.JobApplyClick, jobId, platformId);
    }
}
