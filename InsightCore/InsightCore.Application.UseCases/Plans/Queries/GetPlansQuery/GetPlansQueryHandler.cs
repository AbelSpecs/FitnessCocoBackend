using AutoMapper;
using InsightCore.Application.DTO;
using InsightCore.Application.Interface.Persistence;
using InsightCore.Transversal.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace InsightCore.Application.UseCases.Plans.Queries.GetPlansQuery
{
    public class GetPlansQueryHandler : IRequestHandler<GetPlansQuery, Response<IEnumerable<PlanDto>>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public GetPlansQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<Response<IEnumerable<PlanDto>>> Handle(GetPlansQuery request, CancellationToken cancellationToken)
        {
            try
            {
                var plans = await _unitOfWork.Plans.GetActivePlansAsync();
                var dtos = plans.Select(p => _mapper.Map<PlanDto>(p)).ToList();

                return new Response<IEnumerable<PlanDto>>
                {
                    IsSuccess = true,
                    Data = dtos,
                    Message = "Planes obtenidos correctamente."
                };
            }
            catch (Exception ex)
            {
                return new Response<IEnumerable<PlanDto>>
                {
                    IsSuccess = false,
                    Message = ex.Message
                };
            }
        }
    }
}
