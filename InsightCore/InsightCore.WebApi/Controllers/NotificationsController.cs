using System.Security.Claims;
using InsightCore.Application.Interface.Presentation;
using InsightCore.Domain.Entities;
using InsightCore.Persistence.Contexts;
using InsightCore.Transversal.Common.Localization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InsightCore.WebApi.Controllers
{
    [AllowAnonymous]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    public class NotificationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IFirebaseNotificationService _notificationService;

        public NotificationsController(
            ApplicationDbContext context,
            IFirebaseNotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        public class RegisterTokenDto
        {
            public int? UserId { get; set; }
            public string FcmToken { get; set; } = string.Empty;
            public string Platform { get; set; } = "android";
            public string? DeviceModel { get; set; }
            public string? Language { get; set; }
        }

        public class RemoveTokenDto
        {
            public string FcmToken { get; set; } = string.Empty;
        }

        public class TestPushDto
        {
            public int UserId { get; set; }
            public string? Title { get; set; }
            public string? Body { get; set; }
        }

        [HttpPost("register-token")]
        public async Task<IActionResult> RegisterToken([FromBody] RegisterTokenDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.FcmToken))
                return BadRequest(LanguageHelper.Pick("El token FCM es obligatorio.", "FCM token is required."));

            int userId = dto.UserId ?? 0;
            if (userId == 0)
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                int.TryParse(userIdClaim, out userId);
            }

            if (userId == 0)
                return BadRequest(LanguageHelper.Pick(
                    "El UserId es obligatorio para vincular el token del dispositivo.",
                    "UserId is required to link the device token."));

            var normalizedLanguage = LanguageHelper.NormalizeOrNull(dto.Language)
                ?? LanguageHelper.GetExplicitRequestLanguage();

            var existingToken = await _context.UserDeviceTokens
                .FirstOrDefaultAsync(t => t.FcmToken == dto.FcmToken, ct);

            if (existingToken != null)
            {
                existingToken.UserId = userId;
                existingToken.Platform = dto.Platform;
                existingToken.DeviceModel = dto.DeviceModel;
                if (!string.IsNullOrWhiteSpace(normalizedLanguage))
                    existingToken.Language = normalizedLanguage;
                existingToken.IsActive = true;
                existingToken.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                _context.UserDeviceTokens.Add(new UserDeviceToken
                {
                    UserId = userId,
                    FcmToken = dto.FcmToken,
                    Platform = dto.Platform,
                    DeviceModel = dto.DeviceModel,
                    Language = normalizedLanguage,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
            }

            // Sincronizar también el idioma preferido en la entidad Users cuando el dispositivo informa su idioma
            if (!string.IsNullOrWhiteSpace(normalizedLanguage))
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
                if (user != null && user.PreferredLanguage != normalizedLanguage)
                {
                    user.PreferredLanguage = normalizedLanguage;
                }
            }

            await _context.SaveChangesAsync(ct);
            return Ok(new
            {
                success = true,
                message = LanguageHelper.Pick(
                    $"Token registrado exitosamente para el usuario {userId}",
                    $"Token registered successfully for user {userId}")
            });
        }

        [HttpDelete("remove-token")]
        public async Task<IActionResult> RemoveToken([FromBody] RemoveTokenDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.FcmToken))
                return BadRequest(LanguageHelper.Pick("El token es obligatorio.", "Token is required."));

            var existingToken = await _context.UserDeviceTokens
                .FirstOrDefaultAsync(t => t.FcmToken == dto.FcmToken, ct);

            if (existingToken != null)
            {
                existingToken.IsActive = false;
                existingToken.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync(ct);
            }

            return Ok(new
            {
                success = true,
                message = LanguageHelper.Pick("Token desactivado", "Token deactivated")
            });
        }

        /// <summary>
        /// Obtiene los tokens registrados para un usuario (útil para auditoría y verificar si el móvil se registró)
        /// </summary>
        [HttpGet("user-tokens/{userId}")]
        public async Task<IActionResult> GetUserTokens(int userId, CancellationToken ct)
        {
            var tokens = await _context.UserDeviceTokens
                .AsNoTracking()
                .Where(t => t.UserId == userId)
                .ToListAsync(ct);

            return Ok(new { count = tokens.Count, tokens });
        }

        /// <summary>
        /// Endpoint para disparar un push de prueba directamente y verificar credenciales de Firebase
        /// </summary>
        [HttpPost("test-push")]
        public async Task<IActionResult> TestPush([FromBody] TestPushDto dto, CancellationToken ct)
        {
            if (dto.UserId <= 0)
                return BadRequest(LanguageHelper.Pick("Debe especificar un UserId válido.", "A valid UserId is required."));

            var userLang = await _context.Users.AsNoTracking()
                .Where(u => u.Id == dto.UserId)
                .Select(u => u.PreferredLanguage)
                .FirstOrDefaultAsync(ct);

            var recipientLang = LanguageHelper.ResolveForRecipient(userLang);
            var title = !string.IsNullOrWhiteSpace(dto.Title)
                ? dto.Title
                : LanguageHelper.Pick("Notificación de prueba 🔔", "Test notification 🔔", recipientLang);
            var body = !string.IsNullOrWhiteSpace(dto.Body)
                ? dto.Body
                : LanguageHelper.Pick(
                    "Esta es una prueba del sistema de notificaciones de PyrosFit",
                    "This is a test of the PyrosFit notification system",
                    recipientLang);

            var dispatchResult = await _notificationService.SendPushWithDiagnosticsAsync(
                dto.UserId,
                title,
                body,
                new Dictionary<string, string> { { "type", "test" } },
                ct);

            return Ok(new
            {
                success = dispatchResult.AnySucceeded,
                totalTokens = dispatchResult.TotalTokens,
                successCount = dispatchResult.SuccessCount,
                failureCount = dispatchResult.FailureCount,
                error = dispatchResult.ErrorMessage,
                details = dispatchResult.Details,
                message = dispatchResult.AnySucceeded
                    ? LanguageHelper.Pick("Push enviado exitosamente al usuario", "Push notification sent successfully")
                    : LanguageHelper.Pick(
                        "No se pudo enviar el push (verifique los detalles por dispositivo/plataforma)",
                        "Could not send push notification (check per-device/platform details)")
            });
        }

        /// <summary>
        /// Endpoint para disparar manualmente la lógica del Worker de las 20:00 (útil para pruebas y diagnósticos)
        /// </summary>
        [HttpPost("trigger-coach-reminders")]
        public async Task<IActionResult> TriggerCoachReminders(CancellationToken ct)
        {
            var tomorrow = DateTime.UtcNow.Date.AddDays(1);
            var coaches = await _context.Coaches.AsNoTracking().ToListAsync(ct);
            var coachUserIds = coaches.Select(c => c.UserId).Distinct().ToList();
            var userLanguages = await _context.Users.AsNoTracking()
                .Where(u => coachUserIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.PreferredLanguage, ct);

            var results = new List<object>();

            foreach (var coach in coaches)
            {
                var studentIds = await _context.CoachStudents.AsNoTracking()
                    .Where(cs => cs.CoachId == coach.Id && cs.Status)
                    .Select(cs => cs.StudentId)
                    .ToListAsync(ct);

                if (!studentIds.Any()) continue;

                var studentsWithRoutine = await _context.DailyStudentExercises.AsNoTracking()
                    .Where(e => e.CoachId == coach.Id && e.ScheduledDate.Date == tomorrow && e.DeletedAt == null)
                    .Select(e => e.StudentId)
                    .Distinct()
                    .ToListAsync(ct);

                var pendingCount = studentIds.Count(id => !studentsWithRoutine.Contains(id));

                if (pendingCount > 0)
                {
                    userLanguages.TryGetValue(coach.UserId, out var coachPrefLang);
                    var coachLang = LanguageHelper.ResolveForRecipient(coachPrefLang);
                    var isEn = LanguageHelper.IsEnglish(coachLang);
                    var pushTitle = isEn
                        ? "Pending routines for tomorrow 📋"
                        : "Rutinas pendientes para mañana 📋";
                    var pushBody = isEn
                        ? $"You have {pendingCount} student(s) without a routine for tomorrow. Plan them in time!"
                        : $"Tienes {pendingCount} alumno(s) sin rutina para mañana. ¡Planifícalas a tiempo!";

                    var sent = await _notificationService.SendPushToUserAsync(
                        userId: coach.UserId,
                        title: pushTitle,
                        body: pushBody,
                        data: new Dictionary<string, string>
                        {
                            { "type", "coach_pending_routines" }
                        },
                        ct: ct
                    );

                    results.Add(new
                    {
                        coachId = coach.Id,
                        userId = coach.UserId,
                        pendingStudents = pendingCount,
                        language = coachLang,
                        notificationSent = sent
                    });
                }
            }

            return Ok(new
            {
                success = true,
                targetDate = tomorrow,
                coachesEvaluated = coaches.Count,
                results
            });
        }
    }
}
