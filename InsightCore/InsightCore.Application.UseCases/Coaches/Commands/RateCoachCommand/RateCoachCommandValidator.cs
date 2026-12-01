using FluentValidation;
using InsightCore.Transversal.Common.Localization;

namespace InsightCore.Application.UseCases.Coaches.Commands.RateCoachCommand
{
    public class RateCoachCommandValidator : AbstractValidator<RateCoachCommand>
    {
        public RateCoachCommandValidator()
        {
            RuleFor(x => x.CoachId).GreaterThan(0);
            RuleFor(x => x.StudentId).GreaterThan(0);
            RuleFor(x => x.Rating).InclusiveBetween(1, 5).WithMessage(_ => LanguageHelper.Pick(
                "La valoración debe estar entre 1 y 5.",
                "Rating must be between 1 and 5."));
            RuleFor(x => x.Comment).MaximumLength(1000);
        }
    }
}
