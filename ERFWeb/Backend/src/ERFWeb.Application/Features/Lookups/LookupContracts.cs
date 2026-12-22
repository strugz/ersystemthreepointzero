using ERFWeb.Domain;
using ERFWeb.Domain.Expenses;

namespace ERFWeb.Application.Features.Lookups;

/// <summary>A colleague selectable in the "Work With" picker.</summary>
public sealed record WorkWithOptionDto(long UserId, string FullName, string? Position, string? Department);

/// <summary>An active account the employee may pick to get the VISMIN copy of a report.</summary>
public sealed record CopyRecipientOptionDto(long UserId, string FullName, string? Position, string? Department);

/// <summary>
/// The signed-in employee's configured per-diem / transport rates. <see cref="LodgingRate"/>: per night, from the
/// rate profile or the Finance rules' flat amount (0 when none is set).
/// </summary>
public sealed record EmployeeRatesDto(
    decimal TransportRate,
    decimal BreakfastRate,
    decimal LunchRate,
    decimal DinnerRate,
    decimal OtMealRate,
    decimal LodgingRate = 0m);

/// <summary>
/// Whether the signed-in employee can file (signature on record, approvers configured, cooling period over).
/// <see cref="CrmActivitiesAvailable"/>: the account is linked to the CRM and the server can call it, so the
/// line editor offers CRM activities. <see cref="NextCredit"/>: the nearest Finance credit week whose approval cutoff
/// is still ahead (null when the credit schedule is off). A notice only; it never blocks filing.
/// <see cref="FleetCardGasReasons"/>: the employee has a fleet card and the rule is on, so a Gas line's Reason is one
/// of these (null otherwise); <see cref="FleetCardOtherReasonAllowed"/>: they may type another one.
/// <see cref="CanSendVisminCopy"/>: the VISMIN copy is on and lists this employee, so Report details offers it.
/// </summary>
public sealed record MyFilingReadinessDto(
    bool HasSignature,
    int ApproverCount,
    IReadOnlyList<string> ApproverNames,
    bool CoolingPeriodElapsed,
    DateTimeOffset? CoolingPeriodEndsAt,
    string? RoutingProblem,
    bool CrmActivitiesAvailable = false,
    CreditWeek? NextCredit = null,
    IReadOnlyList<ExpenseCategory>? UnavailableCategories = null,
    IReadOnlyList<RequiredDocumentDto>? RequiredDocuments = null,
    string? WorkWithNotice = null,
    IReadOnlyList<string>? FleetCardGasReasons = null,
    bool FleetCardOtherReasonAllowed = false,
    IReadOnlyList<DepartmentOptionDto>? Departments = null,
    bool CanSendVisminCopy = false);

/// <summary>A category whose lines need a document of <see cref="DocumentType"/> attached before filing (Finance rules).</summary>
public sealed record RequiredDocumentDto(ExpenseCategory Category, AttachmentDocumentType DocumentType, string Label);

/// <summary>An active department, for pickers.</summary>
public sealed record DepartmentOptionDto(long Id, string? Code, string Name);

/// <summary>An active fare mode for the fare-leg picker, in display order.</summary>
public sealed record FareModeOptionDto(long Id, string Code, string Name, bool RequiresDetail, bool ReceiptExpected);

/// <summary>An active toll gate, suggested as Entry or Exit on Toll legs, in display order.</summary>
public sealed record TollGateOptionDto(string Expressway, string Name);

/// <summary>An active Class 1 toll matrix fare; the SPA fills it in on a Toll leg with that route (either direction) on or after EffectiveFrom.</summary>
public sealed record TollRateOptionDto(string Expressway, string EntryGate, string ExitGate, decimal Amount, DateOnly EffectiveFrom);

/// <summary>An active "This file is a" upload type, in display order.</summary>
public sealed record DocumentTypeOptionDto(string Code, string Name, string? Hint);

public interface ILookupService
{
    Task<IReadOnlyList<FareModeOptionDto>> FareModesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<DocumentTypeOptionDto>> DocumentTypesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TollGateOptionDto>> TollGatesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TollRateOptionDto>> TollRatesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<DepartmentOptionDto>> DepartmentsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<WorkWithOptionDto>> WorkWithAsync(string? search, CancellationToken ct = default);
    /// <summary>Empty for an employee who may not send the VISMIN copy.</summary>
    Task<IReadOnlyList<CopyRecipientOptionDto>> CopyRecipientsAsync(string? search, CancellationToken ct = default);
    /// <summary><paramref name="departmentId"/> is the report's department; one the employee may not charge to is ignored.</summary>
    Task<EmployeeRatesDto> MyRatesAsync(DateOnly? date = null, long? departmentId = null, CancellationToken ct = default);

    /// <summary><paramref name="departmentId"/> is the report's department (null: the main one); the route is previewed for it.</summary>
    Task<MyFilingReadinessDto> MyFilingReadinessAsync(long? departmentId = null, CancellationToken ct = default);
    Task<MyVehicleDto> MyVehicleAsync(CancellationToken ct = default);
    Task<MyVehicleDto> UpdateMyVehicleAsync(UpdateMyVehicleRequest request, CancellationToken ct = default);
}

/// <summary>The signed-in employee's issued vehicle, filled into new Gas and Vehicle emergency purchase lines; nulls when none is saved.</summary>
public sealed record MyVehicleDto(string? Model, string? PlateNo);

/// <summary>Saves (or, with both empty, clears) the signed-in employee's vehicle.</summary>
public sealed record UpdateMyVehicleRequest(string? Model, string? PlateNo);

/// <summary>Audit events for changes employees make to their own account.</summary>
public static class AccountAuditEvents
{
    public const string VehicleChanged = "Account.VehicleChanged";
}
