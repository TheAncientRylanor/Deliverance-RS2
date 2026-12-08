using Deliverance.Model.Enums;
using Deliverance.Model.Request;
using FluentValidation;

namespace Deliverance.Services.Validators
{
    public class ReportClearValidator : AbstractValidator<ReportClearRequest>
    {
        public ReportClearValidator()
        {
            RuleFor(x => x.Comment)
                .MaximumLength(FieldRules.CommentMaxLength)
                .WithMessage($"Comment can have at most {FieldRules.CommentMaxLength} characters");

            RuleFor(x => x.Comment)
                .NotEmpty().WithMessage("Write why the report is a false alarm")
                .When(x => x.Outcome == ReportOutcomeEnum.FalseAlarm);

            RuleFor(x => x.IssueType)
                .IsInEnum().WithMessage("Issue type must be Hardware, Software or Both")
                .When(x => x.IssueType != null);

            RuleFor(x => x.Outcome)
                .IsInEnum().WithMessage("Outcome must be Resolved or False alarm");
        }
    }
}
