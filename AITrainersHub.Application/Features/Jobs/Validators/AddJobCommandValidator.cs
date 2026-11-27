using AITrainersHub.Application.Features.Jobs.Commands;
using AITrainersHub.Application.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace AITrainersHub.Application.Features.Jobs.Validators
{
    /// <summary>
    /// Validates the AddJobCommand before a job is created.
    /// </summary>
    public class AddJobCommandValidator : AbstractValidator<AddJobCommand>
    {
        public AddJobCommandValidator(IAITrainerHubDbContext context)
        {
            RuleFor(x => x.PlatformId)
                .NotEmpty().WithMessage("Platform is required.")
                .MustAsync(async (platformId, cancellationToken) =>
                    await context.Platforms.AnyAsync(p => p.Id == platformId, cancellationToken))
                .WithMessage("Platform does not exist.");

            RuleFor(x => x.CategoryId)
                .NotEmpty().WithMessage("Category is required.")
                .MustAsync(async (categoryId, cancellationToken) =>
                    await context.Categories.AnyAsync(c => c.Id == categoryId, cancellationToken))
                .WithMessage("Category does not exist.");

            RuleFor(x => x.TitleEn)
                .NotEmpty().WithMessage("English title is required.")
                .MaximumLength(250).WithMessage("English title must not exceed 250 characters.");

            RuleFor(x => x.TitleAr)
                .MaximumLength(250).WithMessage("Arabic title must not exceed 250 characters.");

            RuleFor(x => x.SummaryEn)
                .MaximumLength(600).WithMessage("English summary must not exceed 600 characters.");

            RuleFor(x => x.SummaryAr)
                .MaximumLength(600).WithMessage("Arabic summary must not exceed 600 characters.");

            RuleFor(x => x.DescriptionEn)
                .NotEmpty().WithMessage("English description is required.");

            RuleFor(x => x.Location)
                .NotEmpty().WithMessage("Location is required.")
                .MaximumLength(150).WithMessage("Location must not exceed 150 characters.");

            RuleFor(x => x.ApplyUrl)
                .NotEmpty().WithMessage("Apply URL is required.")
                .MaximumLength(1000).WithMessage("Apply URL must not exceed 1000 characters.")
                .Must(BeAValidUrl).WithMessage("Apply URL is invalid. It must start with http or https.");

            RuleFor(x => x.PayRange)
                .MaximumLength(100).WithMessage("Pay range must not exceed 100 characters.");

            RuleFor(x => x.MaxHourlyRate)
                .GreaterThanOrEqualTo(0).WithMessage("Maximum hourly rate cannot be negative.")
                .When(x => x.MaxHourlyRate.HasValue);

            RuleFor(x => x.RequiredSkills)
                .MaximumLength(500).WithMessage("Required skills must not exceed 500 characters.");

            RuleFor(x => x.SupportedLanguages)
                .MaximumLength(250).WithMessage("Supported languages must not exceed 250 characters.");

            RuleFor(x => x.ExternalJobId)
                .MaximumLength(200).WithMessage("External job id must not exceed 200 characters.")
                .MustAsync(async (command, externalJobId, cancellationToken) =>
                {
                    if (string.IsNullOrWhiteSpace(externalJobId))
                    {
                        return true;
                    }

                    var normalizedExternalJobId = externalJobId.Trim();
                    return !await context.Jobs.AnyAsync(
                        j => j.PlatformId == command.PlatformId &&
                             j.ExternalJobId == normalizedExternalJobId,
                        cancellationToken);
                })
                .WithMessage("A job with the same external id already exists for this platform.");

            RuleFor(x => x.SourceProvider)
                .MaximumLength(50).WithMessage("Source provider must not exceed 50 characters.");
        }

        private static bool BeAValidUrl(string? url)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
