using System.Threading.Tasks;

namespace InsightCore.Application.Interface.Presentation
{
    public interface IEmailService
    {
        Task SendConfirmationEmailAsync(string toEmail, string confirmationLink, string? language = null);
        Task SendPasswordResetEmailAsync(string toEmail, string resetLink, string? userName = null, string? language = null);
        Task SendPasswordChangedNotificationEmailAsync(string toEmail, string? userName = null, string? language = null);
        Task SendMotivationEmailAsync(string toEmail, string studentName, string message, string? coachName = null, string? language = null);
    }
}
