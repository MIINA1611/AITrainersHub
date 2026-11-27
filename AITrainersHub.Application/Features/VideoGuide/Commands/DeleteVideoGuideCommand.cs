using AITrainersHub.Application.Features.Admin.Queries;
using AITrainersHub.Application.Features.VideoGuide.Queries;
using AITrainersHub.Application.Interfaces;
using MediatR;

namespace AITrainersHub.Application.Features.VideoGuide.Commands
{
    /// <summary>
    /// Represents a command to delete a video guide.
    /// </summary>
    public class DeleteVideoGuideCommand : IRequest<bool>, ICacheInvalidatorCommand
    {
        public Guid Id { get; set; }

        public HashSet<string> CacheKeySet { get; } = new() { nameof(ReadModerationBadgeCountsQuery) };
        public IEnumerable<string> CacheKeys => CacheKeySet;

        public DeleteVideoGuideCommand()
        {
        }

        public DeleteVideoGuideCommand(Guid id)
        {
            Id = id;
            CacheKeySet.Add($"{nameof(ReadVideoGuideByIdQuery)}_{id}");
        }
    }
}
