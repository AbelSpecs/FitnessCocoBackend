using InsightCore.Application.DTO;
using InsightCore.Domain.Entities;
using InsightCore.Transversal.Common;
using System.Threading;
using System.Threading.Tasks;

namespace InsightCore.Application.Interface.Persistence
{
    /// <summary>
    /// Servicio centralizado de membresías y derechos (entitlements) para entrenadores.
    /// Evalúa vigencia en tiempo real (incluyendo período de gracia y ventana Beta),
    /// activa/extiende suscripciones al aprobar pagos y expone vistas administrativas.
    /// </summary>
    public interface ICoachEntitlementService
    {
        Task<CoachEntitlementDto> GetByCoachIdAsync(int coachId, CancellationToken cancellationToken = default);
        Task<CoachEntitlementDto?> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default);
        Task<CoachSubscription?> ActivateOrExtendFromPaymentAsync(Payment payment, CancellationToken cancellationToken = default);
        Task<Response<CoachEntitlementDto>> GrantOrUpdateManualAsync(GrantCoachSubscriptionDto dto, CancellationToken cancellationToken = default);
        Task<PagedResult<AdminCoachSubscriptionItemDto>> GetAdminSubscriptionsAsync(
            string? status,
            string? planCode,
            string? search,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default);
    }
}
