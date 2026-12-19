using InsightCore.Application.DTO;
using InsightCore.Application.UseCases.Plans.Queries.GetPlansQuery;
using InsightCore.Transversal.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsightCore.WebApi.Controllers
{
    /// <summary>
    /// Catálogo público de planes de membresía exclusivos para entrenadores.
    /// </summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/plans")]
    [ApiController]
    [Produces("application/json")]
    public class PlansController : ControllerBase
    {
        private readonly IMediator _mediator;

        public PlansController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// Devuelve todos los planes activos del catálogo (Gratis, Founder, etc.)
        /// con sus precios y cuotas de alumnos/videos.
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        [ProducesResponseType(typeof(Response<IEnumerable<PlanDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetPlansQuery(), cancellationToken);
            if (result.IsSuccess) return Ok(result);
            return BadRequest(result);
        }
    }
}
