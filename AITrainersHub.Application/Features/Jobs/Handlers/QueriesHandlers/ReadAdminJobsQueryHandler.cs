using AITrainersHub.Application.Features.Jobs.DTOs;
using AITrainersHub.Application.Features.Jobs.Queries;
using AITrainersHub.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using JobEntity = AITrainersHub.Domain.Models.Job;

namespace AITrainersHub.Application.Features.Jobs.Handlers.QueriesHandlers
{
    /// <summary>
    /// Handles the ReadAdminJobsQuery and returns jobs with their sync metadata.
    /// </summary>
    public class ReadAdminJobsQueryHandler(IAITrainerHubDbContext context)
        : IRequestHandler<ReadAdminJobsQuery, List<AdminJobDto>>
    {
        public async Task<List<AdminJobDto>> Handle(
            ReadAdminJobsQuery request,
            CancellationToken cancellationToken)
        {
            IQueryable<JobEntity> query = context.Jobs
                .AsNoTracking();

            if (request.PlatformId.HasValue)
            {
                var platformId = request.PlatformId.Value;
                query = query.Where(j => j.PlatformId == platformId);
            }

            if (request.CategoryId.HasValue)
            {
                var categoryId = request.CategoryId.Value;
                query = query.Where(j => j.CategoryId == categoryId);
            }

            if (request.IsActive.HasValue)
            {
                var isActive = request.IsActive.Value;
                query = query.Where(j => j.IsActive == isActive);
            }

            if (!string.IsNullOrWhiteSpace(request.SourceProvider))
            {
                var sourceProvider = request.SourceProvider.Trim();
                query = query.Where(j => j.SourceProvider == sourceProvider);
            }

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var searchTerm = request.SearchTerm.Trim();
                query = query.Where(j =>
                    j.TitleEn.Contains(searchTerm) ||
                    (j.TitleAr != null && j.TitleAr.Contains(searchTerm)) ||
                    (j.RequiredSkills != null && j.RequiredSkills.Contains(searchTerm)) ||
                    (j.SupportedLanguages != null && j.SupportedLanguages.Contains(searchTerm)) ||
                    (j.ExternalJobId != null && j.ExternalJobId.Contains(searchTerm)));
            }

            return await query
                .OrderByDescending(j => j.PostedAt)
                .ThenBy(j => j.TitleEn)
                .Select(JobProjections.Admin)
                .ToListAsync(cancellationToken);
        }
    }
}
