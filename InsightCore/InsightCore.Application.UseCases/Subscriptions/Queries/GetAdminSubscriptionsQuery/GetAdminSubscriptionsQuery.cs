using InsightCore.Application.DTO;
using InsightCore.Transversal.Common;
using MediatR;

namespace InsightCore.Application.UseCases.Subscriptions.Queries.GetAdminSubscriptionsQuery
{
    public class GetAdminSubscriptionsQuery : IRequest<Response<PagedResult<AdminCoachSubscriptionItemDto>>>
    {
        public string? Status { get; set; }
        public string? PlanCode { get; set; }
        public string? Search { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
