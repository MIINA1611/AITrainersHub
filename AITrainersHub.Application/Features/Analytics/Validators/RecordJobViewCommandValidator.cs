using AITrainersHub.Application.Features.Analytics.Commands;
using FluentValidation;

namespace AITrainersHub.Application.Features.Analytics.Validators
{
    /// <summary>
    /// Validates the RecordJobViewCommand.
    /// </summary>
    public class RecordJobViewCommandValidator : AbstractValidator<RecordJobViewCommand>
    {
        public RecordJobViewCommandValidator()
        {
            RuleFor(x => x.JobId)
                .NotEmpty().WithMessage("Job Id is required.");

            RuleFor(x => x.VisitorHash)
                .NotEmpty().WithMessage("Visitor hash is required.")
                .MaximumLength(128).WithMessage("Visitor hash must not exceed 128 characters.");
        }
    }
}
