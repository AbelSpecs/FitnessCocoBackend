using InsightCore.Application.Interface.Presentation;
using InsightCore.Transversal.Common.Localization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace InsightCore.Infrastructure.Notification
{
    public class EmailService : IEmailService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly string _fromEmail;
        private readonly ILogger<EmailService> _logger;
        private readonly string _resendApiKey;

        public EmailService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<EmailService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _fromEmail = configuration["AppSettings:FromEmail"] ?? "no-reply@pyrosfit.com";
            _resendApiKey = configuration["Resend:ApiKey"] ?? string.Empty;
            _logger = logger;
        }

        public async Task SendConfirmationEmailAsync(string toEmail, string confirmationLink, string? language = null)
        {
            var lang = LanguageHelper.Normalize(language, LanguageHelper.GetCurrentLanguage());
            var isEn = LanguageHelper.IsEnglish(lang);
            var subject = isEn
                ? "Confirm your email - PyrosFit"
                : "Confirma tu correo - PyrosFit";
            var html = BuildConfirmationHtml(confirmationLink, isEn);
            await SendEmailAsync(toEmail, subject, html);
        }

        public async Task SendPasswordResetEmailAsync(string toEmail, string resetLink, string? userName = null, string? language = null)
        {
            var lang = LanguageHelper.Normalize(language, LanguageHelper.GetCurrentLanguage());
            var isEn = LanguageHelper.IsEnglish(lang);
            var subject = isEn
                ? "Reset your password - PyrosFit"
                : "Restablece tu contraseña - PyrosFit";
            var html = BuildPasswordResetHtml(resetLink, userName, isEn);
            await SendEmailAsync(toEmail, subject, html);
        }

        public async Task SendPasswordChangedNotificationEmailAsync(string toEmail, string? userName = null, string? language = null)
        {
            var lang = LanguageHelper.Normalize(language, LanguageHelper.GetCurrentLanguage());
            var isEn = LanguageHelper.IsEnglish(lang);
            var frontendUrl = _configuration["AppSettings:FrontendUrl"]?.TrimEnd('/') ?? "https://pyrosfit.com";
            var loginLink = $"{frontendUrl}/login";
            var subject = isEn
                ? "Your password has been updated 🔒 - PyrosFit"
                : "Tu contraseña ha sido actualizada con éxito 🔒 - PyrosFit";
            var html = BuildPasswordChangedHtml(loginLink, userName, isEn);
            await SendEmailAsync(toEmail, subject, html);
        }

        public async Task SendMotivationEmailAsync(string toEmail, string studentName, string message, string? coachName = null, string? language = null)
        {
            var lang = LanguageHelper.Normalize(language, LanguageHelper.GetCurrentLanguage());
            var isEn = LanguageHelper.IsEnglish(lang);
            var subject = isEn
                ? "Your coach sent you a message! 🔥 - PyrosFit"
                : "¡Tu entrenador te ha enviado un mensaje! 🔥 - PyrosFit";
            var html = BuildMotivationHtml(studentName, message, coachName, isEn);
            await SendEmailAsync(toEmail, subject, html);
        }

        private async Task SendEmailAsync(string toEmail, string subject, string html)
        {
            var client = _httpClientFactory.CreateClient();
            var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails")
            {
                Content = JsonContent.Create(new
                {
                    from = _fromEmail,
                    to = new[] { toEmail },
                    subject = subject,
                    html = html
                }, options: new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
            };

            if (!string.IsNullOrWhiteSpace(_resendApiKey))
            {
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _resendApiKey);
            }

            try
            {
                var resp = await client.SendAsync(request);
                if (resp.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Email '{Subject}' enviado con éxito a {Email}", subject, toEmail);
                }
                else
                {
                    var body = await resp.Content.ReadAsStringAsync();
                    _logger.LogError("Fallo al enviar email a {Email}. Status: {Status}. Body: {Body}", toEmail, resp.StatusCode, body);
                    resp.EnsureSuccessStatusCode();
                }
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Error enviando email '{Subject}' a {Email}", subject, toEmail);
                throw;
            }
        }

        private string BuildConfirmationHtml(string link, bool isEn)
        {
            var htmlLang = isEn ? "en" : "es";
            var docTitle = isEn ? "Confirm your email - PyrosFit" : "Confirma tu correo - PyrosFit";
            var badge = isEn ? "Activate your account" : "Activa tu cuenta";
            var heading = isEn ? "You're one step away from getting started! 🔥" : "¡Estás a un paso de empezar! 🔥";
            var body = isEn
                ? @"Thanks for joining <strong style=""color: #ffffff;"">PyrosFit</strong>. To activate your profile and access the platform, please confirm your email address by clicking the button below."
                : @"Gracias por unirte a <strong style=""color: #ffffff;"">PyrosFit</strong>. Para activar tu perfil y acceder a la plataforma, confirma tu dirección de correo presionando el botón de abajo.";
            var cta = isEn ? "ACTIVATE MY ACCOUNT &rarr;" : "ACTIVAR MI CUENTA &rarr;";
            var note = isEn
                ? @"⏱️ This link is personal and will expire in <strong style=""color: #cccccc;"">24 hours</strong>. If you didn't create this account, you can safely ignore this message."
                : @"⏱️ Este enlace es personal y expirará en <strong style=""color: #cccccc;"">24 horas</strong>. Si no creaste esta cuenta, puedes ignorar este mensaje.";
            var footer = isEn ? "&copy; PyrosFit. All rights reserved." : "&copy; PyrosFit. Todos los derechos reservados.";

            return $@"<!doctype html>
<html lang=""{htmlLang}"">
  <head>
    <meta charset=""utf-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>{docTitle}</title>
  </head>
  <body style=""margin: 0; padding: 0; background-color: #080808; font-family: 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; -webkit-font-smoothing: antialiased;"">
    <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""background-color: #080808; padding: 40px 10px;"">
      <tr>
        <td align=""center"">
          <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""max-width: 540px; background-color: #121212; border: 1px solid #222222; border-top: 4px solid #ff5500; border-radius: 16px; overflow: hidden; box-shadow: 0 10px 30px rgba(255, 85, 0, 0.08);"">
            <tr>
              <td style=""padding: 36px 36px 20px 36px;"">
                <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"">
                  <tr>
                    <td>
                      <span style=""font-size: 24px; font-weight: 900; color: #ffffff; letter-spacing: -0.5px; text-transform: uppercase;"">
                        PYROS<span style=""color: #ff5500;"">FIT</span>
                      </span>
                      <div style=""font-size: 11px; color: #ff5500; font-weight: 700; text-transform: uppercase; letter-spacing: 1.5px; margin-top: 2px;"">
                        {badge}
                      </div>
                    </td>
                  </tr>
                </table>
              </td>
            </tr>
            <tr>
              <td style=""padding: 0 36px;"">
                <div style=""border-bottom: 1px solid #1f1f1f; width: 100%;""></div>
              </td>
            </tr>
            <tr>
              <td style=""padding: 28px 36px 36px 36px;"">
                <h1 style=""font-size: 22px; font-weight: 700; color: #ffffff; margin: 0 0 12px 0; letter-spacing: -0.3px;"">
                  {heading}
                </h1>
                <p style=""color: #a0a0a0; font-size: 15px; line-height: 1.6; margin: 0 0 28px 0;"">
                  {body}
                </p>
                <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"">
                  <tr>
                    <td align=""center"" style=""padding: 8px 0 24px 0;"">
                      <a href=""{link}"" target=""_blank"" style=""display: inline-block; background: linear-gradient(135deg, #ff6b00 0%, #e64a00 100%); color: #ffffff; font-size: 15px; font-weight: 800; text-decoration: none; padding: 16px 36px; border-radius: 10px; text-transform: uppercase; letter-spacing: 1px; box-shadow: 0 6px 20px rgba(255, 107, 0, 0.35);"">
                        {cta}
                      </a>
                    </td>
                  </tr>
                </table>
                <div style=""background-color: #171717; border-left: 3px solid #ff5500; border-radius: 4px; padding: 12px 16px; margin-top: 12px;"">
                  <p style=""color: #888888; font-size: 12px; line-height: 1.5; margin: 0;"">
                    {note}
                  </p>
                </div>
              </td>
            </tr>
            <tr>
              <td style=""background-color: #0d0d0d; padding: 20px 36px; text-align: center; border-top: 1px solid #1a1a1a;"">
                <p style=""color: #555555; font-size: 11px; margin: 0;"">
                  {footer}
                </p>
              </td>
            </tr>
          </table>
        </td>
      </tr>
    </table>
  </body>
</html>";
        }

        private string BuildPasswordResetHtml(string resetLink, string? userName, bool isEn)
        {
            var htmlLang = isEn ? "en" : "es";
            var greeting = isEn
                ? (string.IsNullOrWhiteSpace(userName) ? "Hello" : $"Hello, {userName}")
                : (string.IsNullOrWhiteSpace(userName) ? "Hola" : $"Hola, {userName}");
            var docTitle = isEn ? "Reset password - PyrosFit" : "Restablecer contraseña - PyrosFit";
            var badge = isEn ? "Password Recovery" : "Recuperación de Contraseña";
            var body = isEn
                ? @"We received a request to reset the password for your <strong style=""color: #ffffff;"">PyrosFit</strong> account. Click the button below to set a new secure password."
                : @"Recibimos una solicitud para restablecer la contraseña de tu cuenta en <strong style=""color: #ffffff;"">PyrosFit</strong>. Presiona el botón de abajo para establecer una nueva clave segura.";
            var cta = isEn ? "RESET PASSWORD &rarr;" : "RESTABLECER CONTRASEÑA &rarr;";
            var note = isEn
                ? @"⏱️ This link will expire in <strong style=""color: #cccccc;"">2 hours</strong> for security reasons. If you did not request this change, you can ignore this email; your current password will remain unchanged."
                : @"⏱️ Este enlace expirará en <strong style=""color: #cccccc;"">2 horas</strong> por motivos de seguridad. Si no solicitaste este cambio, puedes ignorar este correo; tu contraseña actual permanecerá intacta.";
            var footer = isEn ? "&copy; PyrosFit. All rights reserved." : "&copy; PyrosFit. Todos los derechos reservados.";

            return $@"<!doctype html>
<html lang=""{htmlLang}"">
  <head>
    <meta charset=""utf-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>{docTitle}</title>
  </head>
  <body style=""margin: 0; padding: 0; background-color: #080808; font-family: 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; -webkit-font-smoothing: antialiased;"">
    <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""background-color: #080808; padding: 40px 10px;"">
      <tr>
        <td align=""center"">
          <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""max-width: 540px; background-color: #121212; border: 1px solid #222222; border-top: 4px solid #ff5500; border-radius: 16px; overflow: hidden; box-shadow: 0 10px 30px rgba(255, 85, 0, 0.08);"">
            <tr>
              <td style=""padding: 36px 36px 20px 36px;"">
                <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"">
                  <tr>
                    <td>
                      <span style=""font-size: 24px; font-weight: 900; color: #ffffff; letter-spacing: -0.5px; text-transform: uppercase;"">
                        PYROS<span style=""color: #ff5500;"">FIT</span>
                      </span>
                      <div style=""font-size: 11px; color: #ff5500; font-weight: 700; text-transform: uppercase; letter-spacing: 1.5px; margin-top: 2px;"">
                        {badge}
                      </div>
                    </td>
                  </tr>
                </table>
              </td>
            </tr>
            <tr>
              <td style=""padding: 0 36px;"">
                <div style=""border-bottom: 1px solid #1f1f1f; width: 100%;""></div>
              </td>
            </tr>
            <tr>
              <td style=""padding: 28px 36px 36px 36px;"">
                <h1 style=""font-size: 22px; font-weight: 700; color: #ffffff; margin: 0 0 12px 0; letter-spacing: -0.3px;"">
                  {greeting} 🔐
                </h1>
                <p style=""color: #a0a0a0; font-size: 15px; line-height: 1.6; margin: 0 0 28px 0;"">
                  {body}
                </p>
                <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"">
                  <tr>
                    <td align=""center"" style=""padding: 8px 0 24px 0;"">
                      <a href=""{resetLink}"" target=""_blank"" style=""display: inline-block; background: linear-gradient(135deg, #ff6b00 0%, #e64a00 100%); color: #ffffff; font-size: 15px; font-weight: 800; text-decoration: none; padding: 16px 36px; border-radius: 10px; text-transform: uppercase; letter-spacing: 1px; box-shadow: 0 6px 20px rgba(255, 107, 0, 0.35);"">
                        {cta}
                      </a>
                    </td>
                  </tr>
                </table>
                <div style=""background-color: #171717; border-left: 3px solid #ff5500; border-radius: 4px; padding: 12px 16px; margin-top: 12px;"">
                  <p style=""color: #888888; font-size: 12px; line-height: 1.5; margin: 0;"">
                    {note}
                  </p>
                </div>
              </td>
            </tr>
            <tr>
              <td style=""background-color: #0d0d0d; padding: 20px 36px; text-align: center; border-top: 1px solid #1a1a1a;"">
                <p style=""color: #555555; font-size: 11px; margin: 0;"">
                  {footer}
                </p>
              </td>
            </tr>
          </table>
        </td>
      </tr>
    </table>
  </body>
</html>";
        }

        private string BuildPasswordChangedHtml(string loginLink, string? userName, bool isEn)
        {
            var htmlLang = isEn ? "en" : "es";
            var greeting = isEn
                ? (string.IsNullOrWhiteSpace(userName) ? "Hello" : $"Hello, {userName}")
                : (string.IsNullOrWhiteSpace(userName) ? "Hola" : $"Hola, {userName}");
            var timestamp = isEn
                ? DateTime.UtcNow.ToString("MMM dd, yyyy HH:mm", CultureInfo.InvariantCulture) + " UTC"
                : DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) + " UTC";
            var docTitle = isEn ? "Password updated - PyrosFit" : "Contraseña actualizada - PyrosFit";
            var badge = isEn ? "Account Security" : "Seguridad de tu Cuenta";
            var body = isEn
                ? $@"This is a confirmation that the password for your <strong style=""color: #ffffff;"">PyrosFit</strong> account was successfully changed on <strong style=""color: #cccccc;"">{timestamp}</strong>."
                : $@"Te informamos que la contraseña de tu cuenta en <strong style=""color: #ffffff;"">PyrosFit</strong> ha sido cambiada exitosamente el <strong style=""color: #cccccc;"">{timestamp}</strong>.";
            var boxTitle = isEn ? "✓ Change confirmed" : "✓ Cambio confirmado";
            var boxBody = isEn
                ? "You can now sign in at any time using your new password."
                : "Ya puedes iniciar sesión en cualquier momento utilizando tu nueva clave de acceso.";
            var cta = isEn ? "SIGN IN &rarr;" : "INICIAR SESIÓN &rarr;";
            var warning = isEn
                ? @"⚠️ <strong>Wasn't you?</strong> If you didn't make this change, reset your password immediately from the sign-in screen or contact the PyrosFit support team to protect your account."
                : @"⚠️ <strong>¿No fuiste tú?</strong> Si no realizaste este cambio, restablece tu contraseña de inmediato desde la pantalla de inicio o contacta al equipo de soporte de PyrosFit para proteger tu cuenta.";
            var footer = isEn ? "&copy; PyrosFit. All rights reserved." : "&copy; PyrosFit. Todos los derechos reservados.";

            return $@"<!doctype html>
<html lang=""{htmlLang}"">
  <head>
    <meta charset=""utf-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>{docTitle}</title>
  </head>
  <body style=""margin: 0; padding: 0; background-color: #080808; font-family: 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; -webkit-font-smoothing: antialiased;"">
    <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""background-color: #080808; padding: 40px 10px;"">
      <tr>
        <td align=""center"">
          <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""max-width: 540px; background-color: #121212; border: 1px solid #222222; border-top: 4px solid #ff5500; border-radius: 16px; overflow: hidden; box-shadow: 0 10px 30px rgba(255, 85, 0, 0.08);"">
            <tr>
              <td style=""padding: 36px 36px 20px 36px;"">
                <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"">
                  <tr>
                    <td>
                      <span style=""font-size: 24px; font-weight: 900; color: #ffffff; letter-spacing: -0.5px; text-transform: uppercase;"">
                        PYROS<span style=""color: #ff5500;"">FIT</span>
                      </span>
                      <div style=""font-size: 11px; color: #ff5500; font-weight: 700; text-transform: uppercase; letter-spacing: 1.5px; margin-top: 2px;"">
                        {badge}
                      </div>
                    </td>
                  </tr>
                </table>
              </td>
            </tr>
            <tr>
              <td style=""padding: 0 36px;"">
                <div style=""border-bottom: 1px solid #1f1f1f; width: 100%;""></div>
              </td>
            </tr>
            <tr>
              <td style=""padding: 28px 36px 36px 36px;"">
                <h1 style=""font-size: 22px; font-weight: 700; color: #ffffff; margin: 0 0 12px 0; letter-spacing: -0.3px;"">
                  {greeting} 🔒
                </h1>
                <p style=""color: #a0a0a0; font-size: 15px; line-height: 1.6; margin: 0 0 20px 0;"">
                  {body}
                </p>
                
                <div style=""background-color: #171717; border-left: 3px solid #00d26a; border-radius: 4px; padding: 14px 18px; margin-bottom: 24px;"">
                  <p style=""color: #00d26a; font-size: 14px; font-weight: 700; margin: 0 0 4px 0;"">
                    {boxTitle}
                  </p>
                  <p style=""color: #cccccc; font-size: 13px; line-height: 1.5; margin: 0;"">
                    {boxBody}
                  </p>
                </div>

                <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"">
                  <tr>
                    <td align=""center"" style=""padding: 8px 0 24px 0;"">
                      <a href=""{loginLink}"" target=""_blank"" style=""display: inline-block; background: linear-gradient(135deg, #ff6b00 0%, #e64a00 100%); color: #ffffff; font-size: 15px; font-weight: 800; text-decoration: none; padding: 16px 36px; border-radius: 10px; text-transform: uppercase; letter-spacing: 1px; box-shadow: 0 6px 20px rgba(255, 107, 0, 0.35);"">
                        {cta}
                      </a>
                    </td>
                  </tr>
                </table>

                <div style=""background-color: #1a1515; border-left: 3px solid #ff4444; border-radius: 4px; padding: 12px 16px; margin-top: 12px;"">
                  <p style=""color: #ff8888; font-size: 12px; line-height: 1.5; margin: 0;"">
                    {warning}
                  </p>
                </div>
              </td>
            </tr>
            <tr>
              <td style=""background-color: #0d0d0d; padding: 20px 36px; text-align: center; border-top: 1px solid #1a1a1a;"">
                <p style=""color: #555555; font-size: 11px; margin: 0;"">
                  {footer}
                </p>
              </td>
            </tr>
          </table>
        </td>
      </tr>
    </table>
  </body>
</html>";
        }

        private string BuildMotivationHtml(string studentName, string message, string? coachName, bool isEn)
        {
            var htmlLang = isEn ? "en" : "es";
            var coachLabel = string.IsNullOrWhiteSpace(coachName)
                ? (isEn ? "Your Coach" : "Tu Entrenador")
                : coachName;
            var docTitle = isEn ? "Message from your coach - PyrosFit" : "Mensaje de tu entrenador - PyrosFit";
            var badge = isEn ? "Progress Radar &amp; Motivation" : "Radar de Progreso &amp; Motivación";
            var heading = isEn ? $"Hi, {studentName}! 💪🔥" : $"¡Hola, {studentName}! 💪🔥";
            var intro = isEn
                ? $@"<strong style=""color: #ff5500;"">{coachLabel}</strong> left you a special message to keep your momentum going and reach your goals:"
                : $@"<strong style=""color: #ff5500;"">{coachLabel}</strong> te ha dejado un mensaje especial para mantener el ritmo y alcanzar tus metas:";
            var streakTip = isEn
                ? @"⚡ <strong>Don't let your streak break!</strong> Every workout counts toward building the best version of yourself."
                : @"⚡ <strong>¡No dejes que tu racha caiga!</strong> Cada entrenamiento cuenta para construir la mejor versión de ti mismo.";
            var footer = isEn ? "&copy; PyrosFit. All rights reserved." : "&copy; PyrosFit. Todos los derechos reservados.";

            return $@"<!doctype html>
<html lang=""{htmlLang}"">
  <head>
    <meta charset=""utf-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>{docTitle}</title>
  </head>
  <body style=""margin: 0; padding: 0; background-color: #080808; font-family: 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; -webkit-font-smoothing: antialiased;"">
    <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""background-color: #080808; padding: 40px 10px;"">
      <tr>
        <td align=""center"">
          <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""max-width: 540px; background-color: #121212; border: 1px solid #222222; border-top: 4px solid #ff5500; border-radius: 16px; overflow: hidden; box-shadow: 0 10px 30px rgba(255, 85, 0, 0.08);"">
            <tr>
              <td style=""padding: 36px 36px 20px 36px;"">
                <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"">
                  <tr>
                    <td>
                      <span style=""font-size: 24px; font-weight: 900; color: #ffffff; letter-spacing: -0.5px; text-transform: uppercase;"">
                        PYROS<span style=""color: #ff5500;"">FIT</span>
                      </span>
                      <div style=""font-size: 11px; color: #ff5500; font-weight: 700; text-transform: uppercase; letter-spacing: 1.5px; margin-top: 2px;"">
                        {badge}
                      </div>
                    </td>
                  </tr>
                </table>
              </td>
            </tr>
            <tr>
              <td style=""padding: 0 36px;"">
                <div style=""border-bottom: 1px solid #1f1f1f; width: 100%;""></div>
              </td>
            </tr>
            <tr>
              <td style=""padding: 28px 36px 36px 36px;"">
                <h1 style=""font-size: 22px; font-weight: 700; color: #ffffff; margin: 0 0 12px 0; letter-spacing: -0.3px;"">
                  {heading}
                </h1>
                <p style=""color: #a0a0a0; font-size: 15px; line-height: 1.6; margin: 0 0 20px 0;"">
                  {intro}
                </p>
                
                <!-- Tarjeta de Mensaje del Coach -->
                <div style=""background-color: #181818; border-left: 4px solid #ff6b00; border-radius: 8px; padding: 20px; margin: 0 0 28px 0; box-shadow: inset 0 2px 4px rgba(0,0,0,0.4);"">
                  <p style=""color: #ffffff; font-size: 16px; font-style: italic; line-height: 1.7; margin: 0; white-space: pre-line;"">
                    &ldquo;{message}&rdquo;
                  </p>
                </div>

                <div style=""background-color: #171717; border-radius: 8px; padding: 14px 18px; margin-bottom: 24px;"">
                  <p style=""color: #cccccc; font-size: 13px; line-height: 1.5; margin: 0;"">
                    {streakTip}
                  </p>
                </div>
              </td>
            </tr>
            <tr>
              <td style=""background-color: #0d0d0d; padding: 20px 36px; text-align: center; border-top: 1px solid #1a1a1a;"">
                <p style=""color: #555555; font-size: 11px; margin: 0;"">
                  {footer}
                </p>
              </td>
            </tr>
          </table>
        </td>
      </tr>
    </table>
  </body>
</html>";
        }
    }
}
