using InsightCore.Application.Interface.Persistence;
using InsightCore.Application.Interface.Presentation;
using InsightCore.Domain.Entities;
using InsightCore.Transversal.Common;
using InsightCore.Transversal.Common.Localization;
using MediatR;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace InsightCore.Application.UseCases.Students.Commands.SendMotivationEmailCommand
{
    public class SendMotivationEmailHandler : IRequestHandler<SendMotivationEmailCommand, Response<bool>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailService _emailService;
        private readonly ILogger<SendMotivationEmailHandler> _logger;

        public SendMotivationEmailHandler(
            IUnitOfWork unitOfWork,
            IEmailService emailService,
            ILogger<SendMotivationEmailHandler> logger)
        {
            _unitOfWork = unitOfWork;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<Response<bool>> Handle(SendMotivationEmailCommand request, CancellationToken cancellationToken)
        {
            try
            {
                string targetEmail = string.Empty;
                string? studentLanguage = null;
                string studentDisplayName = string.Empty;

                // 1. Buscar alumno por StudentId
                if (request.StudentId > 0)
                {
                    var student = await _unitOfWork.Students.GetByIdAsync(request.StudentId);
                    if (student is not null)
                    {
                        var user = await _unitOfWork.Users.GetByIdAsync(student.UserId);
                        if (user is not null)
                        {
                            targetEmail = user.Email;
                            studentLanguage = user.PreferredLanguage;
                            studentDisplayName = $"{user.FirstName} {user.LastName}".Trim();
                        }
                    }
                }

                // 2. Si no se encontró por StudentId o se envió correo directo
                if (string.IsNullOrWhiteSpace(targetEmail) && !string.IsNullOrWhiteSpace(request.StudentEmail))
                {
                    targetEmail = request.StudentEmail.Trim();
                    var user = await _unitOfWork.Users.GetByEmailAsync(targetEmail);
                    if (user is not null)
                    {
                        studentLanguage = user.PreferredLanguage;
                        studentDisplayName = $"{user.FirstName} {user.LastName}".Trim();
                    }
                }

                if (string.IsNullOrWhiteSpace(targetEmail))
                {
                    return new Response<bool>
                    {
                        IsSuccess = false,
                        Data = false,
                        Message = LanguageHelper.Pick(
                            "No se encontró la dirección de correo electrónico del alumno.",
                            "The student's email address was not found.")
                    };
                }

                var recipientLanguage = LanguageHelper.ResolveForRecipient(studentLanguage);
                if (string.IsNullOrWhiteSpace(studentDisplayName))
                {
                    studentDisplayName = LanguageHelper.Pick("Alumno", "Athlete", recipientLanguage);
                }

                // 3. Enviar correo usando el servicio integrado (Resend) en el idioma del alumno destinatario
                await _emailService.SendMotivationEmailAsync(
                    targetEmail,
                    studentDisplayName,
                    request.Message,
                    request.CoachName,
                    recipientLanguage);

                return new Response<bool>
                {
                    IsSuccess = true,
                    Data = true,
                    Message = LanguageHelper.Pick(
                        "Correo motivacional enviado exitosamente al alumno.",
                        "Motivational email sent successfully to the student.")
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al enviar correo motivacional para StudentId {StudentId}", request.StudentId);
                return new Response<bool>
                {
                    IsSuccess = false,
                    Data = false,
                    Message = LanguageHelper.Pick(
                        $"Error al enviar el correo motivacional: {ex.Message}",
                        $"Error sending motivational email: {ex.Message}")
                };
            }
        }
    }
}
