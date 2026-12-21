namespace ERFWeb.Application.Features.Administration;

/// <summary>A Signatory structure or Master data entry the System Administrator can delete.</summary>
public enum AdminEntryKind
{
    ScopeAssignment,
    RateProfile,
    RateProfileLine,
    RateAssignment,
    Department,
    CostCenter,
    Currency,
    Site,
    FareMode,
    JobGrade,
    DocumentType,
    TollGate,
    TollRate,
}

/// <summary>
/// Hard-deletes a setup entry in any <c>App:Mode</c>. The entry goes with the setup rows that point at it
/// (scope members, rate lines and assignments, department signatories, budgets; users lose the link).
/// Refused (409) while expense reports, expense lines, receipts or rate lines use it, and for the default
/// currency and built-in document types: deactivate those instead.
/// </summary>
public interface IAdminEntryService
{
    /// <param name="id">The entry's id, or the currency code.</param>
    Task DeleteAsync(AdminEntryKind kind, string id, CancellationToken ct = default);
}
