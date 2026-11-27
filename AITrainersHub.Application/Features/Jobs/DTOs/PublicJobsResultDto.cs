namespace AITrainersHub.Application.Features.Jobs.DTOs
{
    /// <summary>
    /// Paginated public jobs result including the filter facets.
    /// </summary>
    public class PublicJobsResultDto
    {
        public List<JobCardDto> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => PageSize <= 0
            ? 0
            : (int)Math.Ceiling(TotalCount / (double)PageSize);
        public JobFilterFacetsDto Facets { get; set; } = new();
    }
}
