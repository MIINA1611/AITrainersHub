using AITrainersHub.Application.Interfaces;
using MediatR;

namespace AITrainersHub.Application.Features.Jobs.Commands
{
    /// <summary>
    /// Represents a command to delete a job.
    /// </summary>
    public class DeleteJobCommand : IRequest<bool>, ICacheInvalidatorCommand
    {
        public Guid Id { get; set; }

        public HashSet<string> CacheKeySet { get; } = new();
        public IEnumerable<string> CacheKeys => CacheKeySet;

        public DeleteJobCommand()
        {
        }

        public DeleteJobCommand(Guid id)
        {
            Id = id;
        }
    }
}
