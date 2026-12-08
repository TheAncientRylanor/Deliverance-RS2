using Deliverance.Model.Enums;
using Deliverance.Model.Request;
using FluentValidation;

namespace Deliverance.Services.Validators
{
    public class DeviceOutcomeValidator : AbstractValidator<DeviceOutcomeRequest>
    {
        public DeviceOutcomeValidator()
        {
            RuleFor(x => x.Outcome)
                .IsInEnum().WithMessage("Outcome must be Resolved or False alarm");

            RuleFor(x => x.Reason)
                .MaximumLength(FieldRules.CommentMaxLength)
                .WithMessage($"Reason can have at most {FieldRules.CommentMaxLength} characters");

            RuleFor(x => x.Reason)
                .NotEmpty().WithMessage("Write why this device is a false alarm")
                .When(x => x.Outcome == ReportOutcomeEnum.FalseAlarm);
        }
    }
}
