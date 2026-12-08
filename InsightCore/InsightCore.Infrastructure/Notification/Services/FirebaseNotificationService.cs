using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Notify = FirebaseAdmin.Messaging.Notification;
using Google.Apis.Auth.OAuth2;
using InsightCore.Application.Interface.Presentation;
using InsightCore.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace InsightCore.Infrastructure.Notification.Services
{
    public class FirebaseNotificationService : IFirebaseNotificationService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<FirebaseNotificationService> _logger;

        public FirebaseNotificationService(
            ApplicationDbContext context,
            ILogger<FirebaseNotificationService> logger,
            IConfiguration configuration)
        {
            _context = context;
            _logger = logger;

            EnsureFirebaseInitialized(configuration);
        }

        private static void EnsureFirebaseInitialized(IConfiguration configuration)
        {
            if (FirebaseApp.DefaultInstance != null) return;

            var keyPath = configuration["Firebase:CredentialsPath"] ?? "secrets/pyrosfit-firebase-adminsdk.json";

            if (File.Exists(keyPath))
            {
                FirebaseApp.Create(new AppOptions
                {
                    Credential = GoogleCredential.FromFile(keyPath)
                });
            }
        }

        public async Task<bool> SendPushToUserAsync(int userId, string title, string body, Dictionary<string, string>? data = null, CancellationToken ct = default)
        {
            var result = await SendPushWithDiagnosticsAsync(userId, title, body, data, ct);
            return result.AnySucceeded;
        }

        public async Task<PushDispatchResult> SendPushWithDiagnosticsAsync(int userId, string title, string body, Dictionary<string, string>? data = null, CancellationToken ct = default)
        {
            var dispatchResult = new PushDispatchResult();

            if (FirebaseMessaging.DefaultInstance == null)
            {
                _logger.LogError("FirebaseMessaging.DefaultInstance es null. Verifica Firebase:CredentialsPath.");
                dispatchResult.ErrorMessage = "Firebase Admin SDK is not initialized.";
                return dispatchResult;
            }

            var deviceTokens = await _context.UserDeviceTokens
                .Where(t => t.UserId == userId && t.IsActive)
                .ToListAsync(ct);

            if (!deviceTokens.Any())
            {
                _logger.LogInformation("Usuario {UserId} no tiene tokens FCM activos registrados.", userId);
                dispatchResult.ErrorMessage = "No active device tokens found for user.";
                return dispatchResult;
            }

            var tokens = deviceTokens.Select(t => t.FcmToken).ToList();
            dispatchResult.TotalTokens = tokens.Count;

            var message = new MulticastMessage
            {
                Tokens = tokens,
                Notification = new Notify { Title = title, Body = body },
                Data = data ?? new Dictionary<string, string>(),
                Android = new AndroidConfig
                {
                    Priority = Priority.High,
                    Notification = new AndroidNotification
                    {
                        ChannelId = "pyrosfit_high_importance_channel",
                        Sound = "default"
                    }
                },
                Apns = new ApnsConfig
                {
                    Headers = new Dictionary<string, string>
                    {
                        { "apns-push-type", "alert" },
                        { "apns-priority", "10" }
                    },
                    Aps = new Aps
                    {
                        Alert = new ApsAlert
                        {
                            Title = title,
                            Body = body
                        },
                        Sound = "default",
                        Badge = 1,
                        MutableContent = true
                    }
                }
            };

            var response = await FirebaseMessaging.DefaultInstance.SendEachForMulticastAsync(message, ct);
            dispatchResult.SuccessCount = response.SuccessCount;
            dispatchResult.FailureCount = response.FailureCount;

            var deactivatedAny = false;

            for (var i = 0; i < response.Responses.Count; i++)
            {
                var itemResponse = response.Responses[i];
                var deviceToken = deviceTokens[i];
                var preview = deviceToken.FcmToken.Length > 12
                    ? $"{deviceToken.FcmToken[..8]}...{deviceToken.FcmToken[^4..]}"
                    : deviceToken.FcmToken;

                var detail = new PushTokenDeliveryResult
                {
                    Platform = deviceToken.Platform,
                    TokenPreview = preview,
                    Success = itemResponse.IsSuccess,
                    MessageId = itemResponse.MessageId
                };

                if (!itemResponse.IsSuccess && itemResponse.Exception != null)
                {
                    var ex = itemResponse.Exception;
                    detail.ErrorCode = ex.MessagingErrorCode?.ToString() ?? ex.ErrorCode.ToString();
                    detail.ErrorMessage = ex.Message;

                    _logger.LogWarning(
                        "Error enviando push FCM a UserId={UserId}, Platform={Platform}, Token={TokenPreview}, ErrorCode={ErrorCode}, Message={ErrorMessage}",
                        userId,
                        deviceToken.Platform,
                        preview,
                        detail.ErrorCode,
                        ex.Message);

                    if (ex.MessagingErrorCode == MessagingErrorCode.Unregistered)
                    {
                        deviceToken.IsActive = false;
                        deviceToken.UpdatedAt = DateTime.UtcNow;
                        detail.TokenDeactivated = true;
                        deactivatedAny = true;
                    }
                }

                dispatchResult.Details.Add(detail);
            }

            if (deactivatedAny)
            {
                await _context.SaveChangesAsync(ct);
            }

            return dispatchResult;
        }
    }
}
