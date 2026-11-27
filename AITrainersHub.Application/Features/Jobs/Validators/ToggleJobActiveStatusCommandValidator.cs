using AITrainersHub.Application.Features.Jobs.Commands;
using FluentValidation;

namespace AITrainersHub.Application.Features.Jobs.Validators
{
    /// <summary>
    /// Validates the ToggleJobActiveStatusCommand.
    /// </summary>
    public class ToggleJobActiveStatusCommandValidator : AbstractValidator<ToggleJobActiveStatusCommand>
    {
        public ToggleJobActiveStatusCommandValidator()
        {
            RuleFor(x => x.Id)
                .NotEmpty().WithMessage("Job Id is required.");
        }
    }
}
