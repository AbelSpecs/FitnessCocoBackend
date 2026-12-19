using InsightCore.Application.DTO;
using InsightCore.Transversal.Common;
using MediatR;

namespace InsightCore.Application.UseCases.Subscriptions.Queries.GetCoachSubscriptionQuery
{
    public class GetCoachSubscriptionQuery : IRequest<Response<CoachEntitlementDto>>
    {
        public int CoachId { get; set; }
    }
}
