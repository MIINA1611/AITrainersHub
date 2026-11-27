using AITrainerHub.Request_Models.Public;
using AITrainersHub.Application.Features.Jobs.DTOs;
using AITrainersHub.Application.Features.Jobs.Queries;
using AITrainersHub.Application.Features.Platform.DTOs;
using AITrainersHub.Application.Features.WorkOpportunity.DTOs;

namespace AITrainerHub.ViewModels
{
    /// <summary>
    /// Data displayed on the public platform details page.
    /// </summary>
    public class PlatformDetailsViewModel
    {
        public PlatformDetailsDto Platform { get; set; } = null!;
        public List<WorkOpportunityDto> RelatedOpportunities { get; set; } = new();
        public PublicReviewRequest ReviewForm { get; set; } = new();

        public PublicJobsResultDto Jobs { get; set; } = new();
        public string? JobSearch { get; set; }
        public Guid? JobCategoryId { get; set; }
        public bool? RequiresExperience { get; set; }
        public string? Language { get; set; }
        public decimal? MinHourlyRate { get; set; }
        public JobSortBy JobSortBy { get; set; } = JobSortBy.Newest;
        public int JobPage { get; set; } = 1;
        public int JobPageSize { get; set; } = 6;

        public bool HasJobFilters =>
            !string.IsNullOrWhiteSpace(JobSearch) ||
            JobCategoryId.HasValue ||
            RequiresExperience.HasValue ||
            !string.IsNullOrWhiteSpace(Language) ||
            MinHourlyRate.HasValue;
    }
}
