using AITrainersHub.Application.Interfaces;
using MediatR;

namespace AITrainersHub.Application.Features.Jobs.Commands
{
    /// <summary>
    /// Represents a command to toggle the active status of a job.
    /// </summary>
    public class ToggleJobActiveStatusCommand : IRequest<bool>, ICacheInvalidatorCommand
    {
        public Guid Id { get; set; }

        public HashSet<string> CacheKeySet { get; } = new();
        public IEnumerable<string> CacheKeys => CacheKeySet;

        public ToggleJobActiveStatusCommand()
        {
        }

        public ToggleJobActiveStatusCommand(Guid id)
        {
            Id = id;
        }
    }
}
