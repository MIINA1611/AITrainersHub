using AITrainersHub.Application.Interfaces;
using MediatR;

namespace AITrainersHub.Application.Features.Analytics.Commands
{
    /// <summary>
    /// Records a visitor clicking "apply" on a job and returns the job's apply URL.
    /// </summary>
    public class RecordJobApplyClickCommand : IRequest<string?>, ICacheInvalidatorCommand
    {
        public Guid JobId { get; set; }
        public string VisitorHash { get; set; } = string.Empty;

        public HashSet<string> CacheKeySet { get; } = new();
        public IEnumerable<string> CacheKeys => CacheKeySet;

        public RecordJobApplyClickCommand()
        {
        }

        public RecordJobApplyClickCommand(Guid jobId, string visitorHash)
        {
            JobId = jobId;
            VisitorHash = visitorHash;
        }
    }
}
