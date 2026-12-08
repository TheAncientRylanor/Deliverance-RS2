using Deliverance.Model.Request;
using FluentValidation;

namespace Deliverance.Services.Validators
{
    public class OccurrenceInsertValidator : AbstractValidator<OccurrenceInsertRequest>
    {
        public OccurrenceInsertValidator()
        {
            RuleFor(x => x.Question).OccurrenceQuestion();
        }
    }
}
