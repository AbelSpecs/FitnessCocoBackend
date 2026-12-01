using FluentValidation;
using InsightCore.Transversal.Common.Localization;

namespace InsightCore.Application.UseCases.Users.Commands.ResetPasswordCommand
{
    public class ResetPasswordValidator : AbstractValidator<ResetPasswordCommand>
    {
        public ResetPasswordValidator()
        {
            RuleFor(x => x.Code)
                .NotEmpty().WithMessage(_ => LanguageHelper.Pick(
                    "El código o token de recuperación es requerido.",
                    "The recovery code or token is required."));

            RuleFor(x => x.NewPassword)
                .NotEmpty().WithMessage(_ => LanguageHelper.Pick(
                    "La nueva contraseña es requerida.",
                    "The new password is required."))
                .MinimumLength(6).WithMessage(_ => LanguageHelper.Pick(
                    "La contraseña debe tener al menos 6 caracteres.",
                    "Password must be at least 6 characters long."));

            RuleFor(x => x.ConfirmPassword)
                .Equal(x => x.NewPassword).WithMessage(_ => LanguageHelper.Pick(
                    "Las contraseñas no coinciden.",
                    "Passwords do not match."))
                .When(x => !string.IsNullOrEmpty(x.ConfirmPassword));
        }
    }
}
