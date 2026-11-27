using AITrainersHub.Application.Features.Jobs.DTOs;
using AITrainersHub.Application.Features.Jobs.Queries;
using AITrainersHub.Application.Features.Categories.DTOs;
using AITrainersHub.Application.Features.Platform.DTOs;
using AITrainerHub.Presentation;
using AITrainerHub.Request_Models.Jobs;

namespace AITrainerHub.ViewModels
{
    /// <summary>
    /// Data displayed on the public jobs board.
    /// </summary>
    public class PublicJobsIndexViewModel
    {
        public PublicJobsResultDto Results { get; set; } = new();

        public string? SearchTerm { get; set; }
        public Guid? PlatformId { get; set; }
        public List<Guid> CategoryIds { get; set; } = new();
        public bool? RequiresExperience { get; set; }
        public string? Language { get; set; }
        public decimal? MinHourlyRate { get; set; }
        public JobSortBy SortBy { get; set; } = JobSortBy.Newest;
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = ReadPublicJobsQuery.DefaultPageSize;

        public bool HasFilters =>
            !string.IsNullOrWhiteSpace(SearchTerm) ||
            PlatformId.HasValue ||
            CategoryIds.Count > 0 ||
            RequiresExperience.HasValue ||
            !string.IsNullOrWhiteSpace(Language) ||
            MinHourlyRate.HasValue;
    }

    /// <summary>
    /// Data displayed on the Admin jobs list.
    /// </summary>
    public class AdminJobsIndexViewModel
    {
        public List<AdminJobDto> Jobs { get; set; } = new();

        public Guid? PlatformId { get; set; }
        public Guid? CategoryId { get; set; }
        public bool? IsActive { get; set; }
        public string? SourceProvider { get; set; }
        public string? SearchTerm { get; set; }

        public List<PlatformListResponse> Platforms { get; set; } = new();
        public List<CategoryListResponse> Categories { get; set; } = new();
        public IReadOnlyList<string> SourceProviders { get; set; } = JobFilterOptions.SourceProviders;

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalCount { get; set; }

        public int TotalPages => TotalCount == 0
            ? 1
            : (int)Math.Ceiling(TotalCount / (double)PageSize);

        public bool HasPrevious => Page > 1;
        public bool HasNext => Page < TotalPages;

        public int FirstItem => TotalCount == 0 ? 0 : ((Page - 1) * PageSize) + 1;
        public int LastItem => Math.Min(Page * PageSize, TotalCount);

        public bool HasFilters =>
            PlatformId.HasValue ||
            CategoryId.HasValue ||
            IsActive.HasValue ||
            !string.IsNullOrWhiteSpace(SourceProvider) ||
            !string.IsNullOrWhiteSpace(SearchTerm);
    }

    /// <summary>
    /// Data required by the Admin job create and edit forms.
    /// </summary>
    public class AdminJobFormViewModel
    {
        public JobFormRequest Form { get; set; } = new();
        public List<PlatformListResponse> Platforms { get; set; } = new();
        public List<CategoryListResponse> Categories { get; set; } = new();
        public IReadOnlyList<string> SourceProviders { get; set; } = JobFilterOptions.SourceProviders;

        public string? ExistingPlatformName { get; set; }
        public DateTime? LastSyncedAt { get; set; }
        public bool IsEdit => Form.Id != Guid.Empty;
    }
}
