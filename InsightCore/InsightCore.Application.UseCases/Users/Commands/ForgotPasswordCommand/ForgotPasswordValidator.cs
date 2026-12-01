using FluentValidation;
using InsightCore.Transversal.Common.Localization;

namespace InsightCore.Application.UseCases.Users.Commands.ForgotPasswordCommand
{
    public class ForgotPasswordValidator : AbstractValidator<ForgotPasswordCommand>
    {
        public ForgotPasswordValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage(_ => LanguageHelper.Pick(
                    "El correo electrónico es requerido.",
                    "Email address is required."))
                .EmailAddress().WithMessage(_ => LanguageHelper.Pick(
                    "El formato del correo electrónico no es válido.",
                    "Invalid email address format."));
        }
    }
}
