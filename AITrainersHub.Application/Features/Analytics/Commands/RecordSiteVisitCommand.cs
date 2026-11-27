using AITrainersHub.Application.Interfaces;
using MediatR;

namespace AITrainersHub.Application.Features.Analytics.Commands
{
    /// <summary>
    /// Records a visitor's arrival on the site. The first visit of the day counts
    /// as a unique visitor; every visit counts as a page view.
    /// </summary>
    public class RecordSiteVisitCommand : IRequest<bool>, ICacheInvalidatorCommand
    {
        public string VisitorHash { get; set; } = string.Empty;

        public HashSet<string> CacheKeySet { get; } = new();
        public IEnumerable<string> CacheKeys => CacheKeySet;

        public RecordSiteVisitCommand()
        {
        }

        public RecordSiteVisitCommand(string visitorHash)
        {
            VisitorHash = visitorHash;
        }
    }
}
