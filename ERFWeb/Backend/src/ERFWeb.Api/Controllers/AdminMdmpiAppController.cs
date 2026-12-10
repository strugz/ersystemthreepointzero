using ERFWeb.Api.Security;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.MdmpiApp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERFWeb.Api.Controllers;

/// <summary>
/// MDMPI.App collectors for the user form: the list for the MDMPI.App username picker (from mdmpi_app_db) and one
/// collector's name, mobile and email to prefill the form (from MDMPI.App's Firebase). The server reads both; the
/// browser never does. 503 when a source cannot be read; the form still works by typing.
/// </summary>
[ApiController]
[Route("api/admin/mdmpi-app/collectors")]
[Authorize(Policy = Policies.SystemAdministrator)]
[Produces("application/json")]
public sealed class AdminMdmpiAppController(ICollectionActivityDirectory collection, IMdmpiAppUserDirectory users) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MdmpiAppCollectorDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<MdmpiAppCollectorDto>>> List(CancellationToken ct) =>
        Ok(await collection.ListCollectorsAsync(ct));

    [HttpGet("{username}/profile")]
    [ProducesResponseType<MdmpiAppUserProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<MdmpiAppUserProfileDto>> Profile(string username, CancellationToken ct) =>
        Ok(await users.GetAsync(username, ct) ?? throw new NotFoundException("MDMPI.App has no single user with that username."));
}
