using InsightCore.Application.DTO;
using InsightCore.Application.Interface.Persistence;
using InsightCore.Transversal.Common;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace InsightCore.Application.UseCases.Subscriptions.Queries.GetAdminSubscriptionsQuery
{
    public class GetAdminSubscriptionsQueryHandler
        : IRequestHandler<GetAdminSubscriptionsQuery, Response<PagedResult<AdminCoachSubscriptionItemDto>>>
    {
        private readonly ICoachEntitlementService _entitlementService;

        public GetAdminSubscriptionsQueryHandler(ICoachEntitlementService entitlementService)
        {
            _entitlementService = entitlementService;
        }

        public async Task<Response<PagedResult<AdminCoachSubscriptionItemDto>>> Handle(
            GetAdminSubscriptionsQuery request,
            CancellationToken cancellationToken)
        {
            try
            {
                var paged = await _entitlementService.GetAdminSubscriptionsAsync(
                    status: request.Status,
                    planCode: request.PlanCode,
                    search: request.Search,
                    page: request.Page,
                    pageSize: request.PageSize,
                    cancellationToken: cancellationToken);

                return new Response<PagedResult<AdminCoachSubscriptionItemDto>>
                {
                    IsSuccess = true,
                    Data = paged,
                    Message = "Membresías obtenidas correctamente."
                };
            }
            catch (Exception ex)
            {
                return new Response<PagedResult<AdminCoachSubscriptionItemDto>>
                {
                    IsSuccess = false,
                    Message = ex.Message
                };
            }
        }
    }
}
