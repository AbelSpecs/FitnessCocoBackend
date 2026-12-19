using InsightCore.Application.DTO;
using InsightCore.Transversal.Common;
using MediatR;

namespace InsightCore.Application.UseCases.Subscriptions.Commands.GrantCoachSubscriptionCommand
{
    public class GrantCoachSubscriptionCommand : IRequest<Response<CoachEntitlementDto>>
    {
        public GrantCoachSubscriptionDto Subscription { get; set; } = new();
        public int? RequesterUserId { get; set; }
    }
}
