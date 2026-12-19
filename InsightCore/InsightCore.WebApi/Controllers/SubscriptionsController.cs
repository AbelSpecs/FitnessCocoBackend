using InsightCore.Application.DTO;
using InsightCore.Application.UseCases.Subscriptions.Commands.GrantCoachSubscriptionCommand;
using InsightCore.Application.UseCases.Subscriptions.Queries.GetAdminSubscriptionsQuery;
using InsightCore.Application.UseCases.Subscriptions.Queries.GetCoachSubscriptionQuery;
using InsightCore.Transversal.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace InsightCore.WebApi.Controllers
{
    /// <summary>
    /// Consulta y administración de membresías de entrenadores.
    /// </summary>
    [Authorize]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/subscriptions")]
    [ApiController]
    [Produces("application/json")]
    public class SubscriptionsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SubscriptionsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        private int? ResolveRequesterUserId(int? fallbackUserId)
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("UserId");
            if (int.TryParse(claim, out var claimUserId) && claimUserId > 0)
                return claimUserId;

            return fallbackUserId.HasValue && fallbackUserId.Value > 0 ? fallbackUserId.Value : null;
        }

        /// <summary>
        /// Obtiene el estado efectivo de membresía, vigencia y cuotas de uso de un entrenador.
        /// </summary>
        [AllowAnonymous]
        [HttpGet("coach/{coachId:int}")]
        [ProducesResponseType(typeof(Response<CoachEntitlementDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response<CoachEntitlementDto>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetByCoachId(
            [FromRoute] int coachId,
            CancellationToken cancellationToken)
        {
            var result = await _mediator.Send(new GetCoachSubscriptionQuery { CoachId = coachId }, cancellationToken);
            if (result.IsSuccess) return Ok(result);
            if (result.Message?.Contains("No se encontró") == true) return NotFound(result);
            return BadRequest(result);
        }

        /// <summary>
        /// Listado paginado de todos los entrenadores con su plan actual, vigencia y uso de cuotas (Panel Admin).
        /// </summary>
        [AllowAnonymous]
        [HttpGet("admin")]
        [ProducesResponseType(typeof(Response<PagedResult<AdminCoachSubscriptionItemDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAdminList(
            [FromQuery] string? status,
            [FromQuery] string? planCode,
            [FromQuery] string? search,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var result = await _mediator.Send(new GetAdminSubscriptionsQuery
            {
                Status = status,
                PlanCode = planCode,
                Search = search,
                Page = page,
                PageSize = pageSize
            }, cancellationToken);

            if (result.IsSuccess) return Ok(result);
            return BadRequest(result);
        }

        /// <summary>
        /// Otorga, extiende o cancela manualmente la membresía de un entrenador (solo administradores).
        /// </summary>
        [AllowAnonymous]
        [HttpPost("admin/grant")]
        [ProducesResponseType(typeof(Response<CoachEntitlementDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Response<CoachEntitlementDto>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(Response<CoachEntitlementDto>), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> GrantManual(
            [FromBody] GrantCoachSubscriptionDto dto,
            [FromQuery] int? adminUserId = null,
            CancellationToken cancellationToken = default)
        {
            var requesterId = ResolveRequesterUserId(adminUserId ?? dto?.AdminUserId);
            var result = await _mediator.Send(new GrantCoachSubscriptionCommand
            {
                Subscription = dto ?? new GrantCoachSubscriptionDto(),
                RequesterUserId = requesterId
            }, cancellationToken);

            if (result.IsSuccess) return Ok(result);
            if (result.Message?.Contains("No tienes permisos") == true)
                return StatusCode(StatusCodes.Status403Forbidden, result);
            return BadRequest(result);
        }
    }
}
