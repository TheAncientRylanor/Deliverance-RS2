using Deliverance.Model.Request;
using FluentValidation;

namespace Deliverance.Services.Validators
{
    public class ResetPasswordValidator : AbstractValidator<ResetPasswordRequest>
    {
        public ResetPasswordValidator()
        {
            RuleFor(x => x.Email).Email();

            RuleFor(x => x.Code)
                .NotEmpty().WithMessage("Code is required")
                .Matches(@"^\d{6}$").WithMessage("The code has 6 digits");

            RuleFor(x => x.NewPassword).Password("New password");
        }
    }
}
