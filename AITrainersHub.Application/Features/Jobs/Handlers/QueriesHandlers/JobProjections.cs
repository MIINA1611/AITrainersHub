using System.Linq.Expressions;
using AITrainersHub.Application.Features.Jobs.DTOs;
using JobEntity = AITrainersHub.Domain.Models.Job;
using static AITrainersHub.Domain.Enums.VisitorEnums;

namespace AITrainersHub.Application.Features.Jobs.Handlers.QueriesHandlers
{
    /// <summary>
    /// Explicit compile-time LINQ projections shared by the jobs queries.
    /// </summary>
    internal static class JobProjections
    {
        public static readonly Expression<Func<JobEntity, JobCardDto>> Card =
            j => new JobCardDto
            {
                Id = j.Id,
                PlatformId = j.PlatformId,
                PlatformName = j.Platform.Name,
                PlatformSlug = j.Platform.Slug,
                CategoryId = j.CategoryId,
                CategoryName = j.Category.Name,
                TitleEn = j.TitleEn,
                TitleAr = j.TitleAr,
                SummaryEn = j.SummaryEn,
                SummaryAr = j.SummaryAr,
                Location = j.Location,
                PayRange = j.PayRange,
                MaxHourlyRate = j.MaxHourlyRate,
                RequiredSkills = j.RequiredSkills,
                SupportedLanguages = j.SupportedLanguages,
                RequiresExperience = j.RequiresExperience,
                PostedAt = j.PostedAt,
                ViewsCount = j.ViewsCount,
                ApplyClicksCount = j.ApplyClicksCount,
                IsActive = j.IsActive
            };

        public static readonly Expression<Func<JobEntity, JobDetailsDto>> Details =
            j => new JobDetailsDto
            {
                Id = j.Id,
                PlatformId = j.PlatformId,
                PlatformName = j.Platform.Name,
                PlatformSlug = j.Platform.Slug,
                CategoryId = j.CategoryId,
                CategoryName = j.Category.Name,
                TitleEn = j.TitleEn,
                TitleAr = j.TitleAr,
                SummaryEn = j.SummaryEn,
                SummaryAr = j.SummaryAr,
                Location = j.Location,
                PayRange = j.PayRange,
                MaxHourlyRate = j.MaxHourlyRate,
                RequiredSkills = j.RequiredSkills,
                SupportedLanguages = j.SupportedLanguages,
                RequiresExperience = j.RequiresExperience,
                PostedAt = j.PostedAt,
                ViewsCount = j.ViewsCount,
                ApplyClicksCount = j.ApplyClicksCount,
                IsActive = j.IsActive,
                DescriptionEn = j.DescriptionEn,
                DescriptionAr = j.DescriptionAr,
                ApplyUrl = j.ApplyUrl,
                SourceProvider = j.SourceProvider,
                LastSyncedAt = j.LastSyncedAt,
                WeeklyApplyClicksCount = j.ActivityLogs.Count(a =>
                    a.EventType == VisitorEventType.JobApplyClick &&
                    a.CreatedAt >= DateTime.UtcNow.AddDays(-7)),
                SimilarJobs = j.Category.Jobs
                    .Where(other => other.Id != j.Id && other.IsActive)
                    .OrderByDescending(other => other.PostedAt)
                    .Take(3)
                    .Select(other => new JobCardDto
                    {
                        Id = other.Id,
                        PlatformId = other.PlatformId,
                        PlatformName = other.Platform.Name,
                        PlatformSlug = other.Platform.Slug,
                        CategoryId = other.CategoryId,
                        CategoryName = other.Category.Name,
                        TitleEn = other.TitleEn,
                        TitleAr = other.TitleAr,
                        SummaryEn = other.SummaryEn,
                        SummaryAr = other.SummaryAr,
                        Location = other.Location,
                        PayRange = other.PayRange,
                        MaxHourlyRate = other.MaxHourlyRate,
                        RequiredSkills = other.RequiredSkills,
                        SupportedLanguages = other.SupportedLanguages,
                        RequiresExperience = other.RequiresExperience,
                        PostedAt = other.PostedAt,
                        ViewsCount = other.ViewsCount,
                        ApplyClicksCount = other.ApplyClicksCount,
                        IsActive = other.IsActive
                    })
                    .ToList()
            };

        public static readonly Expression<Func<JobEntity, AdminJobDto>> Admin =
            j => new AdminJobDto
            {
                Id = j.Id,
                PlatformId = j.PlatformId,
                PlatformName = j.Platform.Name,
                PlatformSlug = j.Platform.Slug,
                CategoryId = j.CategoryId,
                CategoryName = j.Category.Name,
                TitleEn = j.TitleEn,
                TitleAr = j.TitleAr,
                SummaryEn = j.SummaryEn,
                SummaryAr = j.SummaryAr,
                Location = j.Location,
                PayRange = j.PayRange,
                MaxHourlyRate = j.MaxHourlyRate,
                RequiredSkills = j.RequiredSkills,
                SupportedLanguages = j.SupportedLanguages,
                RequiresExperience = j.RequiresExperience,
                PostedAt = j.PostedAt,
                ViewsCount = j.ViewsCount,
                ApplyClicksCount = j.ApplyClicksCount,
                IsActive = j.IsActive,
                DescriptionEn = j.DescriptionEn,
                DescriptionAr = j.DescriptionAr,
                ApplyUrl = j.ApplyUrl,
                ExternalJobId = j.ExternalJobId,
                SourceProvider = j.SourceProvider,
                LastSyncedAt = j.LastSyncedAt
            };
    }
}
