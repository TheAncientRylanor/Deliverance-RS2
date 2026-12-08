using Deliverance.Model.Request;
using FluentValidation;

namespace Deliverance.Services.Validators
{
    public class OccurrenceUpdateValidator : AbstractValidator<OccurrenceUpdateRequest>
    {
        public OccurrenceUpdateValidator()
        {
            RuleFor(x => x.Question).OccurrenceQuestion();
        }
    }
}
