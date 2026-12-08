using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace InsightCore.Application.Interface.Presentation
{
    public class PushTokenDeliveryResult
    {
        public string Platform { get; set; } = string.Empty;
        public string TokenPreview { get; set; } = string.Empty;
        public bool Success { get; set; }
        public string? MessageId { get; set; }
        public string? ErrorCode { get; set; }
        public string? ErrorMessage { get; set; }
        public bool TokenDeactivated { get; set; }
    }

    public class PushDispatchResult
    {
        public int TotalTokens { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public string? ErrorMessage { get; set; }
        public List<PushTokenDeliveryResult> Details { get; set; } = new();
        public bool AnySucceeded => SuccessCount > 0;
    }

    public interface IFirebaseNotificationService
    {
        Task<bool> SendPushToUserAsync(int userId, string title, string body, Dictionary<string, string>? data = null, CancellationToken ct = default);
        Task<PushDispatchResult> SendPushWithDiagnosticsAsync(int userId, string title, string body, Dictionary<string, string>? data = null, CancellationToken ct = default);
    }
}