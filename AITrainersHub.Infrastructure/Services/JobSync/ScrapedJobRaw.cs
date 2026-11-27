namespace AITrainersHub.Infrastructure.Services.JobSync
{
    public record ScrapedJobRaw(string ExternalJobId,
    string Title,
    string Description,
    string Location,
    string ApplyUrl,
    DateTime PostedAt,
    string? RawPayText = null,
    decimal? MaxHourlyRate = null,
    IReadOnlyList<string>? RawSkillsOrTags = null);
}
