using InsightCore.Application.DTO;
using InsightCore.Application.Interface.Persistence;
using InsightCore.Transversal.Common;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace InsightCore.Application.UseCases.Subscriptions.Commands.GrantCoachSubscriptionCommand
{
    public class GrantCoachSubscriptionCommandHandler
        : IRequestHandler<GrantCoachSubscriptionCommand, Response<CoachEntitlementDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICoachEntitlementService _entitlementService;

        public GrantCoachSubscriptionCommandHandler(
            IUnitOfWork unitOfWork,
            ICoachEntitlementService entitlementService)
        {
            _unitOfWork = unitOfWork;
            _entitlementService = entitlementService;
        }

        public async Task<Response<CoachEntitlementDto>> Handle(
            GrantCoachSubscriptionCommand request,
            CancellationToken cancellationToken)
        {
            try
            {
                var adminUserId = request.RequesterUserId ?? request.Subscription?.AdminUserId;
                if (!adminUserId.HasValue || adminUserId.Value <= 0)
                {
                    return new Response<CoachEntitlementDto>
                    {
                        IsSuccess = false,
                        Message = "No tienes permisos para administrar membresías."
                    };
                }

                var requester = await _unitOfWork.Users.GetByIdAsync(adminUserId.Value);
                if (requester == null || !requester.IsAdmin)
                {
                    return new Response<CoachEntitlementDto>
                    {
                        IsSuccess = false,
                        Message = "No tienes permisos de administrador para modificar membresías."
                    };
                }

                var payload = request.Subscription ?? new GrantCoachSubscriptionDto();
                payload.AdminUserId = requester.Id;

                return await _entitlementService.GrantOrUpdateManualAsync(payload, cancellationToken);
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
