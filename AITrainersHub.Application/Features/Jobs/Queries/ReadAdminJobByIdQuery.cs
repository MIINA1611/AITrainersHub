using AITrainersHub.Application.Features.Jobs.DTOs;
using MediatR;

namespace AITrainersHub.Application.Features.Jobs.Queries
{
    /// <summary>
    /// Represents an admin query for a single job, including inactive records
    /// and the sync metadata required by the edit form.
    /// </summary>
    public class ReadAdminJobByIdQuery : IRequest<AdminJobDto>
    {
        public Guid Id { get; set; }

        public ReadAdminJobByIdQuery()
        {
        }

        public ReadAdminJobByIdQuery(Guid id)
        {
            Id = id;
        }
    }
}
