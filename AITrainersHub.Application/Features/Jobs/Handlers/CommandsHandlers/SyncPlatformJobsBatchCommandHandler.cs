using System.Net;
using AITrainersHub.Application.Features.Jobs.Commands;
using AITrainersHub.Application.Features.Jobs.DTOs;
using AITrainersHub.Application.Features.Jobs.Handlers;
using AITrainersHub.Application.Features.Platform.Queries;
using AITrainersHub.Application.Interfaces;
using huzcodes.Extensions.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using JobEntity = AITrainersHub.Domain.Models.Job;

namespace AITrainersHub.Application.Features.Jobs.Handlers.CommandsHandlers
{
    /// <summary>
    /// Handles the SyncPlatformJobsBatchCommand by upserting external jobs and
    /// deactivating the ones that disappeared from the provider feed.
    /// </summary>
    public class SyncPlatformJobsBatchCommandHandler(IAITrainerHubDbContext context)
        : IRequestHandler<SyncPlatformJobsBatchCommand, SyncPlatformJobsBatchResultDto>
    {
        public async Task<SyncPlatformJobsBatchResultDto> Handle(
            SyncPlatformJobsBatchCommand request,
            CancellationToken cancellationToken)
        {
            var platform = await context.Platforms
                .FirstOrDefaultAsync(p => p.Id == request.PlatformId, cancellationToken);

            if (platform == null)
            {
                throw new ResultException(
                    $"Platform with Id {request.PlatformId} not found.",
                    (int)HttpStatusCode.NotFound);
            }

            var sourceProvider = request.SourceProvider.Trim();

            var existingJobs = await context.Jobs
                .Where(j => j.PlatformId == request.PlatformId && j.ExternalJobId != null)
                .ToListAsync(cancellationToken);

            var existingByExternalId = existingJobs
                .Where(j => !string.IsNullOrWhiteSpace(j.ExternalJobId))
                .ToDictionary(j => j.ExternalJobId!, StringComparer.OrdinalIgnoreCase);

            var incomingExternalIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var newJobs = new List<JobEntity>();
            var affectedJobIds = new List<Guid>();
            var addedCount = 0;
            var updatedCount = 0;

            foreach (var payload in request.Jobs)
            {
                var externalJobId = payload.ExternalJobId.Trim();

                if (string.IsNullOrWhiteSpace(externalJobId) ||
                    !incomingExternalIds.Add(externalJobId))
                {
                    continue;
                }

                if (existingByExternalId.TryGetValue(externalJobId, out var existingJob))
                {
                    existingJob.UpdateFromSync(
                        payload.CategoryId,
                        payload.TitleEn,
                        payload.DescriptionEn,
                        payload.Location,
                        payload.ApplyUrl,
                        payload.TitleAr,
                        payload.SummaryEn,
                        payload.SummaryAr,
                        payload.DescriptionAr,
                        payload.PayRange,
                        payload.MaxHourlyRate,
                        payload.RequiredSkills,
                        payload.SupportedLanguages,
                        payload.RequiresExperience,
                        payload.PostedAt,
                        sourceProvider);

                    affectedJobIds.Add(existingJob.Id);
                    updatedCount++;
                    continue;
                }

                var job = new JobEntity(
                    platformId: request.PlatformId,
                    categoryId: payload.CategoryId,
                    titleEn: payload.TitleEn,
                    descriptionEn: payload.DescriptionEn,
                    location: payload.Location,
                    applyUrl: payload.ApplyUrl,
                    titleAr: payload.TitleAr,
                    summaryEn: payload.SummaryEn,
                    summaryAr: payload.SummaryAr,
                    descriptionAr: payload.DescriptionAr,
                    payRange: payload.PayRange,
                    maxHourlyRate: payload.MaxHourlyRate,
                    requiredSkills: payload.RequiredSkills,
                    supportedLanguages: payload.SupportedLanguages,
                    requiresExperience: payload.RequiresExperience,
                    postedAt: payload.PostedAt,
                    externalJobId: externalJobId,
                    sourceProvider: sourceProvider,
                    lastSyncedAt: DateTime.UtcNow);

                newJobs.Add(job);
                affectedJobIds.Add(job.Id);
                addedCount++;
            }

            var deactivatedCount = 0;

            foreach (var staleJob in existingJobs)
            {
                if (string.IsNullOrWhiteSpace(staleJob.ExternalJobId) ||
                    incomingExternalIds.Contains(staleJob.ExternalJobId))
                {
                    continue;
                }

                if (staleJob.IsActive)
                {
                    staleJob.Deactivate();
                    deactivatedCount++;
                }

                affectedJobIds.Add(staleJob.Id);
            }

            if (newJobs.Count > 0)
            {
                await context.Jobs.AddRangeAsync(newJobs, cancellationToken);
            }

            platform.MarkJobsSynced(DateTime.UtcNow);

            await context.SaveChangesAsync(cancellationToken);

            JobCacheKeys.AddPublicJobsInvalidation(request.CacheKeySet, affectedJobIds);
            request.CacheKeySet.Add($"{nameof(ReadPlatformByIdQuery)}_{platform.Id}");
            request.CacheKeySet.Add($"{nameof(ReadPlatformBySlugQuery)}_{platform.Slug}");
            request.CacheKeySet.Add(nameof(ReadPlatformsQuery));

            return new SyncPlatformJobsBatchResultDto
            {
                AddedCount = addedCount,
                UpdatedCount = updatedCount,
                DeactivatedCount = deactivatedCount
            };
        }
    }
}
