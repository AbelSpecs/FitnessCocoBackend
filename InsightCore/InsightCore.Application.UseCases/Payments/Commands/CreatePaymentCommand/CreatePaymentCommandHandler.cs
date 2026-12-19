using AutoMapper;
using InsightCore.Application.DTO;
using InsightCore.Application.Interface.Persistence;
using InsightCore.Domain.Entities;
using InsightCore.Domain.Enums;
using InsightCore.Transversal.Common;
using MediatR;

namespace InsightCore.Application.UseCases.Payments.Commands.CreatePaymentCommand
{
    /// <summary>
    /// Maneja el registro de un nuevo pago en el sistema.
    /// El estado inicial siempre es Pendiente; un administrador
    /// lo aprueba o rechaza posteriormente mediante UpdatePaymentCommand.
    /// Cuando el pago está asociado a un PlanId, valida que el usuario sea entrenador
    /// y que el plan exista y esté activo.
    /// </summary>
    public class CreatePaymentCommandHandler : IRequestHandler<CreatePaymentCommand, Response<PaymentDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public CreatePaymentCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<Response<PaymentDto>> Handle(CreatePaymentCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var payment = _mapper.Map<Payment>(request.Payment);
                payment.CreatedAt = DateTime.UtcNow;

                Plan? selectedPlan = null;
                if (payment.PlanId.HasValue)
                {
                    var coach = await _unitOfWork.Coaches.GetByUserIdAsync(payment.UserId);
                    if (coach == null || coach.Id <= 0)
                    {
                        return new Response<PaymentDto>
                        {
                            IsSuccess = false,
                            Message = "El pago de planes es exclusivo para cuentas de entrenador."
                        };
                    }

                    selectedPlan = await _unitOfWork.Plans.GetByIdAsync(payment.PlanId.Value);
                    if (selectedPlan == null || !selectedPlan.IsActive)
                    {
                        return new Response<PaymentDto>
                        {
                            IsSuccess = false,
                            Message = $"El plan con Id {payment.PlanId.Value} no existe o no está disponible."
                        };
                    }

                    payment.BillingCycle ??= BillingCycle.Monthly;
                }

                var created = await _unitOfWork.Payments.InsertAsync(payment);
                if (selectedPlan != null)
                    created.Plan = selectedPlan;

                var dto = _mapper.Map<PaymentDto>(created);

                return new Response<PaymentDto>
                {
                    IsSuccess = true,
                    Data = dto,
                    Message = "Pago registrado correctamente. Estado: Pendiente de verificación."
                };
            }
            catch (Exception ex)
            {
                return new Response<PaymentDto> { IsSuccess = false, Message = ex.Message };
            }
        }
    }
}
