using InsightCore.Application.DTO;
using InsightCore.Application.Interface.Persistence;
using InsightCore.Transversal.Common;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace InsightCore.Application.UseCases.Subscriptions.Queries.GetCoachSubscriptionQuery
{
    public class GetCoachSubscriptionQueryHandler : IRequestHandler<GetCoachSubscriptionQuery, Response<CoachEntitlementDto>>
    {
        private readonly ICoachesRepository _coachesRepository;
        private readonly ICoachEntitlementService _entitlementService;

        public GetCoachSubscriptionQueryHandler(
            ICoachesRepository coachesRepository,
            ICoachEntitlementService entitlementService)
        {
            _coachesRepository = coachesRepository;
            _entitlementService = entitlementService;
        }

        public async Task<Response<CoachEntitlementDto>> Handle(GetCoachSubscriptionQuery request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.CoachId <= 0)
                {
                    return new Response<CoachEntitlementDto>
                    {
                        IsSuccess = false,
                        Message = "CoachId inválido."
                    };
                }

                var coach = await _coachesRepository.GetByIdAsync(request.CoachId);
                if (coach == null)
                {
                    return new Response<CoachEntitlementDto>
                    {
                        IsSuccess = false,
                        Message = $"No se encontró un entrenador con Id {request.CoachId}."
                    };
                }

                var entitlement = await _entitlementService.GetByCoachIdAsync(request.CoachId, cancellationToken);
                return new Response<CoachEntitlementDto>
                {
                    IsSuccess = true,
                    Data = entitlement,
                    Message = "Membresía del entrenador obtenida correctamente."
                };
            }
            catch (Exception ex)
            {
                return new Response<CoachEntitlementDto>
                {
                    IsSuccess = false,
                    Message = ex.Message
                };
            }
        }
    }
}
