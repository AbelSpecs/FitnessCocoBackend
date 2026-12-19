using AutoMapper;
using InsightCore.Application.DTO;
using InsightCore.Application.Interface.Persistence;
using InsightCore.Domain.Enums;
using InsightCore.Transversal.Common;
using MediatR;

namespace InsightCore.Application.UseCases.Payments.Commands.UpdatePaymentCommand
{
    /// <summary>
    /// Maneja la modificación de un pago existente.
    /// Caso de uso principal: cambiar el Status de Pendiente → Aprobado/Rechazado.
    /// Si el pago pasa a Aprobado y tiene un PlanId asociado, activa o extiende
    /// automáticamente la membresía del entrenador de forma idempotente.
    /// </summary>
    public class UpdatePaymentCommandHandler : IRequestHandler<UpdatePaymentCommand, Response<PaymentDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICoachEntitlementService _entitlementService;
        private readonly IMapper _mapper;

        public UpdatePaymentCommandHandler(
            IUnitOfWork unitOfWork,
            ICoachEntitlementService entitlementService,
            IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _entitlementService = entitlementService;
            _mapper = mapper;
        }

        public async Task<Response<PaymentDto>> Handle(UpdatePaymentCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var existing = await _unitOfWork.Payments.GetByIdAsync(request.Id);
                if (existing == null)
                {
                    return new Response<PaymentDto>
                    {
                        IsSuccess = false,
                        Message = $"No se encontró el pago con Id {request.Id}."
                    };
                }

                var previousStatus = existing.Status;
                var previousPlanId = existing.PlanId;
                var previousBillingCycle = existing.BillingCycle;
                var previousSubscriptionId = existing.CoachSubscriptionId;

                // Mapear los campos del DTO sobre la entidad existente
                _mapper.Map(request.Payment, existing);

                // Preservar asociación de plan/suscripción cuando el cliente no la reenvía en el PUT
                existing.PlanId ??= previousPlanId;
                existing.BillingCycle ??= previousBillingCycle;
                existing.CoachSubscriptionId = previousSubscriptionId;
                existing.UpdatedAt = DateTime.UtcNow;

                // Limpiar referencias de navegación antes de UpdateAsync para evitar re-escribir entidades relacionadas
                existing.Plan = null;
                existing.User = null;
                existing.CoachSubscription = null;

                var updated = await _unitOfWork.Payments.UpdateAsync(existing);
                if (!updated)
                {
                    return new Response<PaymentDto>
                    {
                        IsSuccess = false,
                        Message = "No se pudo actualizar el pago."
                    };
                }

                var membershipActivated = false;
                if (previousStatus != PaymentStatus.Aprobado
                    && existing.Status == PaymentStatus.Aprobado
                    && existing.PlanId.HasValue)
                {
                    var subscription = await _entitlementService.ActivateOrExtendFromPaymentAsync(existing, cancellationToken);
                    if (subscription != null)
                    {
                        existing.CoachSubscriptionId = subscription.Id;
                        existing.UpdatedAt = DateTime.UtcNow;
                        existing.Plan = null;
                        existing.User = null;
                        existing.CoachSubscription = null;
                        await _unitOfWork.Payments.UpdateAsync(existing);
                        membershipActivated = true;
                    }
                }

                var refreshed = await _unitOfWork.Payments.GetByIdAsync(existing.Id) ?? existing;
                var dto = _mapper.Map<PaymentDto>(refreshed);

                return new Response<PaymentDto>
                {
                    IsSuccess = true,
                    Data = dto,
                    Message = membershipActivated
                        ? "Pago aprobado y membresía del entrenador activada/extendida correctamente."
                        : "Pago actualizado correctamente."
                };
            }
            catch (Exception ex)
            {
                return new Response<PaymentDto> { IsSuccess = false, Message = ex.Message };
            }
        }
    }
}
