using AITrainersHub.Application.Features.Analytics.Commands;
using FluentValidation;

namespace AITrainersHub.Application.Features.Analytics.Validators
{
    /// <summary>
    /// Validates the RecordSiteVisitCommand.
    /// </summary>
    public class RecordSiteVisitCommandValidator : AbstractValidator<RecordSiteVisitCommand>
    {
        public RecordSiteVisitCommandValidator()
        {
            RuleFor(x => x.VisitorHash)
                .NotEmpty().WithMessage("Visitor hash is required.")
                .MaximumLength(128).WithMessage("Visitor hash must not exceed 128 characters.");
        }
    }
}
