using ERFWeb.Api.Security;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Administration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERFWeb.Api.Controllers;

/// <summary>The System Administrator's delete for Scope, Rates and Master data entries, in any App:Mode.</summary>
[ApiController]
[Route("api/admin/entries")]
[Authorize(Policy = Policies.SystemAdministrator)]
[Produces("application/json")]
public sealed class AdminEntriesController(IAdminEntryService entries) : ControllerBase
{
    /// <summary>The URL segment for each kind, as the SPA sends it.</summary>
    private static readonly Dictionary<string, AdminEntryKind> Kinds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["scope-assignments"] = AdminEntryKind.ScopeAssignment,
        ["rate-profiles"] = AdminEntryKind.RateProfile,
        ["rate-profile-lines"] = AdminEntryKind.RateProfileLine,
        ["rate-assignments"] = AdminEntryKind.RateAssignment,
        ["departments"] = AdminEntryKind.Department,
        ["cost-centers"] = AdminEntryKind.CostCenter,
        ["currencies"] = AdminEntryKind.Currency,
        ["sites"] = AdminEntryKind.Site,
        ["fare-modes"] = AdminEntryKind.FareMode,
        ["job-grades"] = AdminEntryKind.JobGrade,
        ["document-types"] = AdminEntryKind.DocumentType,
        ["toll-gates"] = AdminEntryKind.TollGate,
        ["toll-rates"] = AdminEntryKind.TollRate,
    };

    [HttpDelete("{kind}/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(string kind, string id, CancellationToken ct)
    {
        if (!Kinds.TryGetValue(kind, out var entryKind))
        {
            throw new NotFoundException();
        }

        await entries.DeleteAsync(entryKind, id, ct);
        return NoContent();
    }
}
