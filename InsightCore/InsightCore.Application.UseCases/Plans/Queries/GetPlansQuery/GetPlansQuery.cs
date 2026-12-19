using InsightCore.Application.DTO;
using InsightCore.Transversal.Common;
using MediatR;
using System.Collections.Generic;

namespace InsightCore.Application.UseCases.Plans.Queries.GetPlansQuery
{
    public class GetPlansQuery : IRequest<Response<IEnumerable<PlanDto>>>
    {
    }
}
