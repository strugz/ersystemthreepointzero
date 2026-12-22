using ERFWeb.Api.Security;
using ERFWeb.Application.Features.Approvals;
using ERFWeb.Domain.Expenses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERFWeb.Api.Controllers;

/// <summary>
/// Finance's weekly credit schedule: the credit day, the approval cutoff and holiday weeks with an earlier cutoff.
/// Finance only (the System Administrator does not set it); everyone reads it through <c>/api/lookups/credit-schedule</c>.
/// </summary>
[ApiController]
[Route("api/finance/credit-schedule")]
[Authorize(Policy = Policies.Finance)]
[Produces("application/json")]
public sealed class CreditScheduleController(ICreditScheduleService schedule) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<CreditScheduleDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CreditScheduleDto>> Get(CancellationToken ct) => Ok(await schedule.GetAsync(ct));

    [HttpPut]
    [ProducesResponseType<CreditScheduleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CreditScheduleDto>> Save([FromBody] CreditSchedule request, CancellationToken ct) =>
        Ok(await schedule.SaveAsync(request, ct));
}
