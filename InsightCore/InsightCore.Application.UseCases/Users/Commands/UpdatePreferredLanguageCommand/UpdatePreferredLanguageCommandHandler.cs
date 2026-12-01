using InsightCore.Application.Interface.Persistence;
using InsightCore.Transversal.Common;
using InsightCore.Transversal.Common.Localization;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace InsightCore.Application.UseCases.Users.Commands.UpdatePreferredLanguageCommand
{
    public class UpdatePreferredLanguageCommandHandler : IRequestHandler<UpdatePreferredLanguageCommand, Response<string>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public UpdatePreferredLanguageCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<Response<string>> Handle(UpdatePreferredLanguageCommand request, CancellationToken cancellationToken)
        {
            var response = new Response<string>();
            try
            {
                var user = await _unitOfWork.Users.GetByIdAsync(request.UserId);
                if (user is null)
                {
                    response.IsSuccess = false;
                    response.Message = LanguageHelper.Pick(
                        "Usuario no encontrado.",
                        "User not found.");
                    return response;
                }

                var normalized = LanguageHelper.Normalize(request.Language, LanguageHelper.GetCurrentLanguage());
                user.PreferredLanguage = normalized;

                var updated = await _unitOfWork.Users.UpdateAsync(user);
                if (!updated)
                {
                    response.IsSuccess = false;
                    response.Message = LanguageHelper.Pick(
                        "No se pudo actualizar el idioma preferido.",
                        "Could not update preferred language.",
                        normalized);
                    return response;
                }

                response.Data = normalized;
                response.IsSuccess = true;
                response.Message = LanguageHelper.Pick(
                    "Idioma preferido actualizado.",
                    "Preferred language updated.",
                    normalized);
            }
            catch (Exception ex)
            {
                response.IsSuccess = false;
                response.Message = ex.Message;
            }

            return response;
        }
    }
}

