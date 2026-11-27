using AITrainersHub.Application.Features.Categories.DTOs;
using AITrainersHub.Application.Features.Categories.Queries;
using AITrainersHub.Application.Features.Platform.Queries;
using AITrainersHub.Application.Interfaces;
using MediatR;
namespace AITrainersHub.Application.Features.Categories.Commands
{
    public class AddCategoryCommands : IRequest<CategoryDto> , ICacheInvalidatorCommand
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public HashSet<string> CacheKeySet { get; } = new()
        {
            nameof(ReadCategoriesQuery),
            nameof(ReadPlatformsQuery)
        };
        public IEnumerable<string> CacheKeys => CacheKeySet;

        public AddCategoryCommands()
        {
        }

        public AddCategoryCommands(string name, string description)
        {
            Name = name;
            Description = description;
        }

    }
}
