namespace AITrainersHub.Application.Features.Jobs.DTOs
{
    /// <summary>
    /// Counts used to build the public jobs filter sidebar.
    /// </summary>
    public class JobFilterFacetsDto
    {
        public int TotalActiveJobsCount { get; set; }
        public int NoExperienceJobsCount { get; set; }
        public List<JobPlatformFacetDto> PlatformCounts { get; set; } = new();
        public List<JobCategoryFacetDto> CategoryCounts { get; set; } = new();
    }

    public class JobPlatformFacetDto
    {
        public Guid PlatformId { get; set; }
        public string PlatformName { get; set; } = string.Empty;
        public int JobsCount { get; set; }
    }

    public class JobCategoryFacetDto
    {
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int JobsCount { get; set; }
    }
}
