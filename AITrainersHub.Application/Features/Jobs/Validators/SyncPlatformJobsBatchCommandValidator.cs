using AITrainersHub.Application.Features.Jobs.Commands;
using AITrainersHub.Application.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace AITrainersHub.Application.Features.Jobs.Validators
{
    /// <summary>
    /// Validates the SyncPlatformJobsBatchCommand and each synced job payload.
    /// </summary>
    public class SyncPlatformJobsBatchCommandValidator : AbstractValidator<SyncPlatformJobsBatchCommand>
    {
        public SyncPlatformJobsBatchCommandValidator(IAITrainerHubDbContext context)
        {
            RuleFor(x => x.PlatformId)
                .NotEmpty().WithMessage("Platform is required.")
                .MustAsync(async (platformId, cancellationToken) =>
                    await context.Platforms.AnyAsync(p => p.Id == platformId, cancellationToken))
                .WithMessage("Platform does not exist.");

            RuleFor(x => x.SourceProvider)
                .NotEmpty().WithMessage("Source provider is required.")
                .MaximumLength(50).WithMessage("Source provider must not exceed 50 characters.");

            RuleFor(x => x.Jobs)
                .NotNull().WithMessage("Jobs payload is required.")
                .Must(HaveUniqueExternalJobIds)
                .WithMessage("The batch contains duplicate external job ids.");

            RuleForEach(x => x.Jobs).ChildRules(job =>
            {
                job.RuleFor(x => x.ExternalJobId)
                    .NotEmpty().WithMessage("External job id is required.")
                    .MaximumLength(200).WithMessage("External job id must not exceed 200 characters.");

                job.RuleFor(x => x.CategoryId)
                    .NotEmpty().WithMessage("Category is required.")
                    .MustAsync(async (categoryId, cancellationToken) =>
                        await context.Categories.AnyAsync(c => c.Id == categoryId, cancellationToken))
                    .WithMessage("Category does not exist.");

                job.RuleFor(x => x.TitleEn)
                    .NotEmpty().WithMessage("English title is required.")
                    .MaximumLength(250).WithMessage("English title must not exceed 250 characters.");

                job.RuleFor(x => x.TitleAr)
                    .MaximumLength(250).WithMessage("Arabic title must not exceed 250 characters.");

                job.RuleFor(x => x.SummaryEn)
                    .MaximumLength(600).WithMessage("English summary must not exceed 600 characters.");

                job.RuleFor(x => x.SummaryAr)
                    .MaximumLength(600).WithMessage("Arabic summary must not exceed 600 characters.");

                job.RuleFor(x => x.DescriptionEn)
                    .NotEmpty().WithMessage("English description is required.");

                job.RuleFor(x => x.Location)
                    .NotEmpty().WithMessage("Location is required.")
                    .MaximumLength(150).WithMessage("Location must not exceed 150 characters.");

                job.RuleFor(x => x.ApplyUrl)
                    .NotEmpty().WithMessage("Apply URL is required.")
                    .MaximumLength(1000).WithMessage("Apply URL must not exceed 1000 characters.")
                    .Must(BeAValidUrl).WithMessage("Apply URL is invalid. It must start with http or https.");

                job.RuleFor(x => x.PayRange)
                    .MaximumLength(100).WithMessage("Pay range must not exceed 100 characters.");

                job.RuleFor(x => x.MaxHourlyRate)
                    .GreaterThanOrEqualTo(0).WithMessage("Maximum hourly rate cannot be negative.")
                    .When(x => x.MaxHourlyRate.HasValue);

                job.RuleFor(x => x.RequiredSkills)
                    .MaximumLength(500).WithMessage("Required skills must not exceed 500 characters.");

                job.RuleFor(x => x.SupportedLanguages)
                    .MaximumLength(250).WithMessage("Supported languages must not exceed 250 characters.");
            });
        }

        private static bool HaveUniqueExternalJobIds(List<SyncedJobPayload>? jobs)
        {
            if (jobs is null)
            {
                return true;
            }

            var externalJobIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var job in jobs)
            {
                if (string.IsNullOrWhiteSpace(job.ExternalJobId))
                {
                    continue;
                }

                if (!externalJobIds.Add(job.ExternalJobId.Trim()))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool BeAValidUrl(string? url)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
