using AITrainersHub.Application.Features.Jobs.Commands;
using AITrainersHub.Application.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace AITrainersHub.Application.Features.Jobs.Validators
{
    /// <summary>
    /// Validates the UpdateJobCommand before a job is edited.
    /// </summary>
    public class UpdateJobCommandValidator : AbstractValidator<UpdateJobCommand>
    {
        public UpdateJobCommandValidator(IAITrainerHubDbContext context)
        {
            RuleFor(x => x.Id)
                .NotEmpty().WithMessage("Job Id is required.");

            RuleFor(x => x.PlatformId)
                .MustAsync(async (platformId, cancellationToken) =>
                    !platformId.HasValue ||
                    await context.Platforms.AnyAsync(p => p.Id == platformId.Value, cancellationToken))
                .WithMessage("Platform does not exist.");

            RuleFor(x => x.CategoryId)
                .MustAsync(async (categoryId, cancellationToken) =>
                    !categoryId.HasValue ||
                    await context.Categories.AnyAsync(c => c.Id == categoryId.Value, cancellationToken))
                .WithMessage("Category does not exist.");

            RuleFor(x => x.TitleEn)
                .NotEmpty().WithMessage("English title cannot be empty.")
                .MaximumLength(250).WithMessage("English title must not exceed 250 characters.")
                .When(x => x.TitleEn is not null);

            RuleFor(x => x.TitleAr)
                .MaximumLength(250).WithMessage("Arabic title must not exceed 250 characters.")
                .When(x => x.TitleAr is not null);

            RuleFor(x => x.SummaryEn)
                .MaximumLength(600).WithMessage("English summary must not exceed 600 characters.")
                .When(x => x.SummaryEn is not null);

            RuleFor(x => x.SummaryAr)
                .MaximumLength(600).WithMessage("Arabic summary must not exceed 600 characters.")
                .When(x => x.SummaryAr is not null);

            RuleFor(x => x.DescriptionEn)
                .NotEmpty().WithMessage("English description cannot be empty.")
                .When(x => x.DescriptionEn is not null);

            RuleFor(x => x.Location)
                .NotEmpty().WithMessage("Location cannot be empty.")
                .MaximumLength(150).WithMessage("Location must not exceed 150 characters.")
                .When(x => x.Location is not null);

            RuleFor(x => x.ApplyUrl)
                .NotEmpty().WithMessage("Apply URL cannot be empty.")
                .MaximumLength(1000).WithMessage("Apply URL must not exceed 1000 characters.")
                .Must(BeAValidUrl).WithMessage("Apply URL is invalid. It must start with http or https.")
                .When(x => x.ApplyUrl is not null);

            RuleFor(x => x.PayRange)
                .MaximumLength(100).WithMessage("Pay range must not exceed 100 characters.")
                .When(x => x.PayRange is not null);

            RuleFor(x => x.MaxHourlyRate)
                .GreaterThanOrEqualTo(0).WithMessage("Maximum hourly rate cannot be negative.")
                .When(x => x.MaxHourlyRate.HasValue);

            RuleFor(x => x.RequiredSkills)
                .MaximumLength(500).WithMessage("Required skills must not exceed 500 characters.")
                .When(x => x.RequiredSkills is not null);

            RuleFor(x => x.SupportedLanguages)
                .MaximumLength(250).WithMessage("Supported languages must not exceed 250 characters.")
                .When(x => x.SupportedLanguages is not null);

            RuleFor(x => x.ExternalJobId)
                .MaximumLength(200).WithMessage("External job id must not exceed 200 characters.")
                .MustAsync(async (command, externalJobId, cancellationToken) =>
                {
                    if (string.IsNullOrWhiteSpace(externalJobId))
                    {
                        return true;
                    }

                    var platformId = command.PlatformId;

                    if (!platformId.HasValue)
                    {
                        platformId = await context.Jobs
                            .Where(j => j.Id == command.Id)
                            .Select(j => (Guid?)j.PlatformId)
                            .FirstOrDefaultAsync(cancellationToken);
                    }

                    if (!platformId.HasValue)
                    {
                        return true;
                    }

                    var normalizedExternalJobId = externalJobId.Trim();
                    return !await context.Jobs.AnyAsync(
                        j => j.Id != command.Id &&
                             j.PlatformId == platformId.Value &&
                             j.ExternalJobId == normalizedExternalJobId,
                        cancellationToken);
                })
                .WithMessage("A job with the same external id already exists for this platform.")
                .When(x => x.ExternalJobId is not null);

            RuleFor(x => x.SourceProvider)
                .MaximumLength(50).WithMessage("Source provider must not exceed 50 characters.")
                .When(x => x.SourceProvider is not null);
        }

        private static bool BeAValidUrl(string? url)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
