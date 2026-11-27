using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AITrainersHub.Application.Features.Categories.DTOs;
using AITrainersHub.Application.Features.Categories.Queries;
using AITrainersHub.Application.Features.Platform.Queries;
using AITrainersHub.Application.Interfaces;
using MediatR;

namespace AITrainersHub.Application.Features.Categories.Commands
{
    public class DeleteCategoryCommand : IRequest<bool>, ICacheInvalidatorCommand
    {
        public Guid Id { get; set; }

        public HashSet<string> CacheKeySet { get; } = new()
        {
            nameof(ReadCategoriesQuery),
            nameof(ReadPlatformsQuery)
        };
        public IEnumerable<string> CacheKeys => CacheKeySet;

        public DeleteCategoryCommand()
        {
        }

        public DeleteCategoryCommand(Guid id)
        {
            Id = id;
            CacheKeySet.Add($"{nameof(ReadCategoryById)}_{id}");
        }
    }
}
