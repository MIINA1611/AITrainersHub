using AITrainersHub.Application.Interfaces;
using MediatR;

namespace AITrainersHub.Application.Features.Analytics.Commands
{
    /// <summary>
    /// Records an active job being viewed. Views are deduplicated per visitor
    /// and job for the current day.
    /// </summary>
    public class RecordJobViewCommand : IRequest<bool>, ICacheInvalidatorCommand
    {
        public Guid JobId { get; set; }
        public string VisitorHash { get; set; } = string.Empty;

        public HashSet<string> CacheKeySet { get; } = new();
        public IEnumerable<string> CacheKeys => CacheKeySet;

        public RecordJobViewCommand()
        {
        }

        public RecordJobViewCommand(Guid jobId, string visitorHash)
        {
            JobId = jobId;
            VisitorHash = visitorHash;
        }
    }
}
