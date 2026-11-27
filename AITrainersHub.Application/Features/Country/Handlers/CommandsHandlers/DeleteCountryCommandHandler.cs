using System.Net;
using AITrainersHub.Application.Features.Country.Commands;
using AITrainersHub.Application.Features.Country.Queries;
using AITrainersHub.Application.Features.Platform.Handlers;
using AITrainersHub.Application.Interfaces;
using huzcodes.Extensions.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AITrainersHub.Application.Features.Country.Handlers.CommandsHandlers
{
    /// <summary>
    /// Handles the DeleteCountryCommand.
    /// </summary>
    public class DeleteCountryCommandHandler(IAITrainerHubDbContext context)
        : IRequestHandler<DeleteCountryCommand, bool>
    {
        public async Task<bool> Handle(
            DeleteCountryCommand request,
            CancellationToken cancellationToken)
        {
            var country = await context.Countries
                .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

            if (country == null)
            {
                throw new ResultException($"Country with Id {request.Id} not found.", (int)HttpStatusCode.NotFound);
            }

            var affectedPlatforms = await context.PlatformCountries
                .AsNoTracking()
                .Where(pc => pc.CountryId == request.Id)
                .Select(pc => new { pc.PlatformId, pc.Platform.Slug })
                .ToListAsync(cancellationToken);

            context.Countries.Remove(country);
            await context.SaveChangesAsync(cancellationToken);

            request.CacheKeySet.Add($"{nameof(ReadCountryByIdQuery)}_{country.Id}");

            foreach (var platform in affectedPlatforms)
            {
                PlatformCacheKeys.AddDetails(request.CacheKeySet, platform.PlatformId, platform.Slug);
            }

            return true;
        }
    }
}
