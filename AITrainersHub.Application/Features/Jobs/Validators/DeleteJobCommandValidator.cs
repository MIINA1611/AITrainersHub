using AITrainersHub.Application.Features.Jobs.Commands;
using FluentValidation;

namespace AITrainersHub.Application.Features.Jobs.Validators
{
    /// <summary>
    /// Validates the DeleteJobCommand.
    /// </summary>
    public class DeleteJobCommandValidator : AbstractValidator<DeleteJobCommand>
    {
        public DeleteJobCommandValidator()
        {
            RuleFor(x => x.Id)
                .NotEmpty().WithMessage("Job Id is required.");
        }
    }
}
