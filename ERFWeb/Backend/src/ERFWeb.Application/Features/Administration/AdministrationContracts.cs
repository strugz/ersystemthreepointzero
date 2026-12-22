using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Reporting;
using ERFWeb.Domain;
using ERFWeb.Domain.Administration;
using ERFWeb.Domain.Authentication;
using ERFWeb.Domain.Expenses;
using ERFWeb.Domain.Notifications;
using ERFWeb.Domain.Reporting;
using ERFWeb.Domain.Scope;
using ERFWeb.Domain.Support;

namespace ERFWeb.Application.Features.Administration;

// ---------- Users and role grants ----------

/// <summary>A row in the System Administrator's user list.</summary>
public sealed record UserListItemDto(
    long Id,
    string Username,
    string FullName,
    string? Position,
    string? JobGrade,
    string? Email,
    string? MobileNo,
    long? DepartmentId,
    string? DepartmentName,
    bool IsActive,
    bool HasSignature,
    bool WorkWithEnabled,
    DateTimeOffset CreatedAt,
    IReadOnlyList<UserRole> ActiveRoles);

/// <summary>
/// One role grant on an account. The countersign and bootstrap fields are history from grants
/// made while dual approval applied; new grants leave them empty.
/// </summary>
public sealed record RoleGrantDto(
    UserRole Role,
    RoleGrantStatus Status,
    long? GrantedByUserId,
    string? GrantedByName,
    DateTimeOffset GrantedAt,
    long? CountersignedByUserId,
    string? CountersignedByName,
    DateTimeOffset? CountersignedAt,
    long? RevokedByUserId,
    string? RevokedByName,
    DateTimeOffset? RevokedAt,
    bool IsBootstrap,
    string? Note,
    uint RowVersion);

/// <summary>Full account view for the administration console.</summary>
public sealed record UserDetailDto(
    long Id,
    string Username,
    string FullName,
    string? Position,
    string? JobGrade,
    string? Email,
    string? MobileNo,
    long? DepartmentId,
    string? DepartmentName,
    long? CostCenterId,
    bool IsActive,
    bool HasSignature,
    bool WorkWithEnabled,
    DateTimeOffset CreatedAt,
    bool CoolingPeriodElapsed,
    IReadOnlyList<RoleGrantDto> RoleGrants,
    uint RowVersion,
    string? CrmEmployeeId = null,
    string? R47ReviewedBy = null,
    SignatureStatus SignatureStatus = SignatureStatus.None,
    DateTimeOffset? SignatureApprovedAt = null,
    string? SignatureApprovedByName = null,
    bool HasFleetCard = false,
    bool MultiDepartmentEnabled = false,
    IReadOnlyList<DepartmentRefDto>? OtherDepartments = null,
    string? MdmpiAppUsername = null);

/// <summary>A department named on an account (the other departments a report may be charged to).</summary>
public sealed record DepartmentRefDto(long Id, string Name);

public sealed record UserListQuery : PagedRequest
{
    public string? Search { get; init; }
    public long? DepartmentId { get; init; }
    public UserRole? Role { get; init; }
    public bool? IsActive { get; init; }
}

public sealed record CreateUserRequest(
    string Username,
    string Password,
    string FullName,
    string? Position,
    string? JobGrade,
    string? Email,
    string? MobileNo,
    long? DepartmentId,
    long? CostCenterId,
    bool WorkWithEnabled,
    string? CrmEmployeeId = null,
    string? R47ReviewedBy = null,
    bool HasFleetCard = false,
    bool MultiDepartmentEnabled = false,
    IReadOnlyList<long>? OtherDepartmentIds = null,
    string? MdmpiAppUsername = null);

public sealed record UpdateUserRequest(
    string FullName,
    string? Position,
    string? JobGrade,
    string? Email,
    string? MobileNo,
    long? DepartmentId,
    long? CostCenterId,
    bool WorkWithEnabled,
    uint RowVersion,
    string? CrmEmployeeId = null,
    string? R47ReviewedBy = null,
    bool? HasFleetCard = null,
    bool? MultiDepartmentEnabled = null,
    IReadOnlyList<long>? OtherDepartmentIds = null,
    string? MdmpiAppUsername = null);

public sealed record SetUserActiveRequest(bool IsActive, uint RowVersion);

public sealed record ResetPasswordRequest(string NewPassword);

public sealed record SetSignatureRequest(string FileName, string ContentType, Stream Content);

/// <summary>A user's signature image on file, for the administrator's preview.</summary>
public sealed record SignatureImageDto(string ContentType, byte[] Content);

public sealed record GrantRoleRequest(UserRole Role, string? Note);

public sealed record RoleGrantActionRequest(string? Note, uint RowVersion);

/// <summary>System Administrator account management (spec section 10, flows 1 and 2).</summary>
public interface IUserAdminService
{
    Task<PagedResult<UserListItemDto>> ListAsync(UserListQuery query, CancellationToken ct = default);
    Task<UserDetailDto> GetAsync(long userId, CancellationToken ct = default);
    Task<UserDetailDto> CreateAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<UserDetailDto> UpdateAsync(long userId, UpdateUserRequest request, CancellationToken ct = default);
    Task<UserDetailDto> SetActiveAsync(long userId, SetUserActiveRequest request, CancellationToken ct = default);
    Task ResetPasswordAsync(long userId, ResetPasswordRequest request, CancellationToken ct = default);
    Task<UserDetailDto> SetSignatureAsync(long userId, SetSignatureRequest request, CancellationToken ct = default);

    /// <summary>Removes the signature on file; throws <c>ConflictException</c> when there is none.</summary>
    Task<UserDetailDto> DeleteSignatureAsync(long userId, CancellationToken ct = default);

    /// <summary>The signature image on file; throws <c>NotFoundException</c> when there is none.</summary>
    Task<SignatureImageDto> GetSignatureAsync(long userId, CancellationToken ct = default);
}

/// <summary>Role grants: grant and revoke (spec 9.7 and the stacking rules).</summary>
public interface IRoleGrantService
{
    Task<UserDetailDto> GrantAsync(long userId, GrantRoleRequest request, CancellationToken ct = default);
    Task<UserDetailDto> RevokeAsync(long userId, UserRole role, RoleGrantActionRequest request, CancellationToken ct = default);
}

// ---------- Master data ----------

/// <param name="ReviewedBy">The department's own R47 REVIEWED BY; null prints the Rules default.</param>
public sealed record DepartmentDto(long Id, string? Code, string Name, bool IsActive, uint RowVersion, string? ReviewedBy = null);

/// <param name="ReviewedBy">Blank clears it (back to the Rules default); null leaves it as it is.</param>
public sealed record SaveDepartmentRequest(string? Code, string Name, bool IsActive, uint? RowVersion, string? ReviewedBy = null);

/// <summary>A cost center's overall budget for one calendar year.</summary>
public sealed record CostCenterBudgetDto(int Year, decimal Amount);

/// <param name="Budgets">The yearly budgets, newest year first.</param>
public sealed record CostCenterDto(
    long Id, string Code, string Name, long? DepartmentId, string? DepartmentName, bool IsActive, uint RowVersion,
    IReadOnlyList<CostCenterBudgetDto> Budgets);

/// <param name="Amount">Null removes that year's budget.</param>
public sealed record CostCenterBudgetInput(int Year, decimal? Amount);

/// <param name="DepartmentId">Required: a cost center is one department's, and a department has one active cost center.</param>
/// <param name="Budgets">The years to set or clear; years left out keep their budget. Null changes no budget.</param>
public sealed record SaveCostCenterRequest(
    string Code, string Name, long? DepartmentId, bool IsActive, uint? RowVersion,
    IReadOnlyList<CostCenterBudgetInput>? Budgets = null);

public sealed record CurrencyDto(string Code, string Name, bool IsDefault, bool IsActive, uint RowVersion);

public sealed record SaveCurrencyRequest(string Code, string Name, bool IsDefault, bool IsActive, uint? RowVersion);

public sealed record SiteDto(long Id, string Code, string Name, bool IsActive, uint RowVersion);

public sealed record SaveSiteRequest(string Code, string Name, bool IsActive, uint? RowVersion);

public sealed record JobGradeDto(long Id, string Code, string Name, bool IsActive, uint RowVersion);

public sealed record SaveJobGradeRequest(string Code, string Name, bool IsActive, uint? RowVersion);

/// <summary>A "This file is a" upload type. Built-in types are the ones the Finance rules check: code fixed, always active.</summary>
public sealed record DocumentTypeDto(long Id, string Code, string Name, string? Hint, int SortOrder, bool IsBuiltIn, bool IsActive, uint RowVersion);

public sealed record SaveDocumentTypeRequest(string Code, string Name, string? Hint, int SortOrder, bool IsActive, uint? RowVersion);

/// <summary>A toll gate suggested as Entry or Exit on Toll legs; one row per gate per expressway.</summary>
public sealed record TollGateDto(long Id, string Expressway, string Name, int SortOrder, bool IsActive, uint RowVersion);

public sealed record SaveTollGateRequest(string Expressway, string Name, int SortOrder, bool IsActive, uint? RowVersion);

/// <summary>A Class 1 toll matrix fare, filled in on Toll legs whose expressway, entry and exit match (either direction).</summary>
public sealed record TollRateDto(long Id, string Expressway, string EntryGate, string ExitGate, decimal Amount, DateOnly EffectiveFrom, bool IsActive, uint RowVersion);

public sealed record SaveTollRateRequest(string Expressway, string EntryGate, string ExitGate, decimal Amount, DateOnly? EffectiveFrom, bool IsActive, uint? RowVersion);

/// <summary>The fixed expense categories (R47 columns) exposed read-only for the console.</summary>
public sealed record ExpenseCategoryDto(ExpenseCategory Category, string Label, string R47Column);

/// <summary>Master data maintained by the System Administrator (flow 1, step 2).</summary>
public interface IMasterDataService
{
    Task<IReadOnlyList<DepartmentDto>> ListDepartmentsAsync(bool includeInactive, CancellationToken ct = default);
    Task<DepartmentDto> CreateDepartmentAsync(SaveDepartmentRequest request, CancellationToken ct = default);
    Task<DepartmentDto> UpdateDepartmentAsync(long id, SaveDepartmentRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<CostCenterDto>> ListCostCentersAsync(bool includeInactive, CancellationToken ct = default);
    Task<CostCenterDto> CreateCostCenterAsync(SaveCostCenterRequest request, CancellationToken ct = default);
    Task<CostCenterDto> UpdateCostCenterAsync(long id, SaveCostCenterRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<CurrencyDto>> ListCurrenciesAsync(bool includeInactive, CancellationToken ct = default);
    Task<CurrencyDto> CreateCurrencyAsync(SaveCurrencyRequest request, CancellationToken ct = default);
    Task<CurrencyDto> UpdateCurrencyAsync(string code, SaveCurrencyRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<SiteDto>> ListSitesAsync(bool includeInactive, CancellationToken ct = default);
    Task<SiteDto> CreateSiteAsync(SaveSiteRequest request, CancellationToken ct = default);
    Task<SiteDto> UpdateSiteAsync(long id, SaveSiteRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<JobGradeDto>> ListJobGradesAsync(bool includeInactive, CancellationToken ct = default);
    Task<JobGradeDto> CreateJobGradeAsync(SaveJobGradeRequest request, CancellationToken ct = default);
    Task<JobGradeDto> UpdateJobGradeAsync(long id, SaveJobGradeRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<DocumentTypeDto>> ListDocumentTypesAsync(bool includeInactive, CancellationToken ct = default);
    Task<DocumentTypeDto> CreateDocumentTypeAsync(SaveDocumentTypeRequest request, CancellationToken ct = default);
    Task<DocumentTypeDto> UpdateDocumentTypeAsync(long id, SaveDocumentTypeRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<TollGateDto>> ListTollGatesAsync(bool includeInactive, CancellationToken ct = default);
    Task<TollGateDto> CreateTollGateAsync(SaveTollGateRequest request, CancellationToken ct = default);
    Task<TollGateDto> UpdateTollGateAsync(long id, SaveTollGateRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<TollRateDto>> ListTollRatesAsync(bool includeInactive, CancellationToken ct = default);
    Task<TollRateDto> CreateTollRateAsync(SaveTollRateRequest request, CancellationToken ct = default);
    Task<TollRateDto> UpdateTollRateAsync(long id, SaveTollRateRequest request, CancellationToken ct = default);

    IReadOnlyList<ExpenseCategoryDto> ListExpenseCategories();
}

// ---------- Workflow, business, and notification rules ----------

/// <summary>
/// System-wide rules kept in the database so the System Administrator can change them without
/// a deployment. Every value has a default; see <c>SystemSettingKeys</c>.
/// </summary>
public sealed record SystemSettingsDto(
    decimal Level2ThresholdAmount,
    bool Level2AlwaysRequired,
    int SlaDaysLevel1,
    int SlaDaysLevel2,
    int EscalationAfterDays,
    int FilingCutoffDays,
    decimal ReceiptRequiredAboveAmount,
    int CoolingPeriodDays,
    bool EmailNotificationsEnabled,
    bool SmsNotificationsEnabled,
    string? NotificationFromAddress,
    DateTimeOffset? UpdatedAt,
    string? UpdatedByName,
    IReadOnlyList<string> EmailDomains,
    string R47ReviewedBy,
    R47SignatureMode R47SignatureMode,
    R47Format R47Format,
    int LoginMaxFailedAttempts,
    int LoginLockoutMinutes,
    FinanceRuleSet FinanceRules,
    MultiDepartmentSettings MultiDepartment,
    SupportConcernRouting SupportConcerns,
    VisminCopy VisminCopy);

public sealed record UpdateSystemSettingsRequest(
    decimal Level2ThresholdAmount,
    bool Level2AlwaysRequired,
    int SlaDaysLevel1,
    int SlaDaysLevel2,
    int EscalationAfterDays,
    int FilingCutoffDays,
    decimal ReceiptRequiredAboveAmount,
    int CoolingPeriodDays,
    bool EmailNotificationsEnabled,
    bool SmsNotificationsEnabled,
    string? NotificationFromAddress,
    IReadOnlyList<string>? EmailDomains = null,
    string? R47ReviewedBy = null,
    R47SignatureMode? R47SignatureMode = null,
    R47Format? R47Format = null,
    int? LoginMaxFailedAttempts = null,
    int? LoginLockoutMinutes = null,
    FinanceRuleSet? FinanceRules = null,
    MultiDepartmentSettings? MultiDepartment = null,
    SupportConcernRouting? SupportConcerns = null,
    VisminCopy? VisminCopy = null);

public interface ISystemSettingsService
{
    Task<SystemSettingsDto> GetAsync(CancellationToken ct = default);
    Task<SystemSettingsDto> UpdateAsync(UpdateSystemSettingsRequest request, CancellationToken ct = default);

    /// <summary>Cheap read of the one rule the filing path needs.</summary>
    Task<int> GetCoolingPeriodDaysAsync(CancellationToken ct = default);

    /// <summary>Cheap read of the R47 signature rule the R47 loader needs.</summary>
    Task<R47SignatureMode> GetR47SignatureModeAsync(CancellationToken ct = default);

    /// <summary>The R47 format (PDF engine and header details): saved values, else the server's R47Report settings.</summary>
    Task<R47Format> GetR47FormatAsync(CancellationToken ct = default);

    /// <summary>The sign-in lockout (attempts and minutes): saved values, else five and fifteen.</summary>
    Task<LoginLockoutPolicy> GetLoginLockoutPolicyAsync(CancellationToken ct = default);

    /// <summary>The Finance rules (weekly processing cutoff and later rules): saved values, else the defaults.</summary>
    Task<FinanceRuleSet> GetFinanceRulesAsync(CancellationToken ct = default);

    /// <summary>The rules for reports charged to another department: saved values, else the defaults.</summary>
    Task<MultiDepartmentSettings> GetMultiDepartmentSettingsAsync(CancellationToken ct = default);

    /// <summary>Contact IMS (on/off, recipients, limits, office line): saved values, else the defaults (off).</summary>
    Task<SupportConcernRouting> GetSupportConcernRoutingAsync(CancellationToken ct = default);

    /// <summary>Who may send a copy of a fully approved VISMIN report: saved values, else the default (off).</summary>
    Task<VisminCopy> GetVisminCopyAsync(CancellationToken ct = default);
}

// ---------- R47 designer ----------

/// <summary>
/// The R47 layout the designer edits: the one printing now (<see cref="Design"/>), the standard form that
/// "Reset to standard" brings back, and whether a layout was saved (false: the standard form prints).
/// </summary>
public sealed record R47DesignDto(
    R47Design Design,
    R47Design Standard,
    bool IsSaved,
    DateTimeOffset? UpdatedAt,
    string? UpdatedByName);

/// <summary>
/// Preview of an unsaved layout, optionally with the other PDF engine, on: the built-in sample report
/// (<see cref="Sample"/>), a report picked in the designer (<see cref="ReportId"/>, drafts included), or a
/// filed report by its ER reference (<see cref="ReferenceNo"/>), in that order of precedence.
/// </summary>
public sealed record R47DesignPreviewRequest(
    string? ReferenceNo,
    R47Design? Design,
    R47PdfEngine? Engine = null,
    Guid? ReportId = null,
    bool Sample = false);

/// <summary>A report the designer can preview on; <see cref="ReferenceNo"/> is null until the report is filed.</summary>
public sealed record R47PreviewReportDto(
    Guid Id,
    string? ReferenceNo,
    string EmployeeName,
    string? Purpose,
    ReportStatus Status,
    DateTimeOffset UpdatedAt);

public interface IR47DesignService
{
    Task<R47DesignDto> GetAsync(CancellationToken ct = default);

    /// <summary>Validates and saves the layout; the next R47 printed uses it. Audited as <see cref="AdminAuditEvents.SettingsChanged"/>.</summary>
    Task<R47DesignDto> SaveAsync(R47Design design, CancellationToken ct = default);

    /// <summary>
    /// The R47 document to preview (the sample, or a report the caller may view), carrying the unsaved layout
    /// (and engine). Nothing is saved.
    /// </summary>
    Task<ExpenseReportDocumentDto> PreviewDocumentAsync(R47DesignPreviewRequest request, CancellationToken ct = default);

    /// <summary>Up to 20 reports matching an employee name, purpose or ER reference, newest first, drafts included; only reports the caller may view.</summary>
    Task<IReadOnlyList<R47PreviewReportDto>> SearchReportsAsync(string? search, CancellationToken ct = default);
}

// ---------- Audit trail (read-only, spec 9.10) ----------

public sealed record AdminAuditEntryDto(
    long Id,
    string Event,
    long? ActorUserId,
    string? ActorName,
    Guid? ReportId,
    DateTimeOffset OccurredAt,
    string? Detail,
    Guid? CorrelationId);

public sealed record AdminAuditQuery : PagedRequest
{
    public string? Event { get; init; }
    public long? ActorUserId { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }

    /// <summary>When true, only administration events (accounts, roles, master data, rules) are returned.</summary>
    public bool AdministrationOnly { get; init; } = true;
}

public interface IAdminAuditService
{
    Task<PagedResult<AdminAuditEntryDto>> ListAsync(AdminAuditQuery query, CancellationToken ct = default);
}

/// <summary>Audit event names written by the administration services. Prefix identifies the area.</summary>
public static class AdminAuditEvents
{
    public const string Prefix = "Admin.";

    public const string UserCreated = "Admin.UserCreated";
    public const string UserUpdated = "Admin.UserUpdated";
    public const string UserActivated = "Admin.UserActivated";
    public const string UserDeactivated = "Admin.UserDeactivated";
    public const string PasswordReset = "Admin.PasswordReset";
    public const string SignatureSet = "Admin.SignatureSet";
    public const string SignatureDeleted = "Admin.SignatureDeleted";
    public const string SignatureApproved = "Admin.SignatureApproved";
    public const string SignatureRejected = "Admin.SignatureRejected";
    public const string RoleGranted = "Admin.RoleGranted";

    /// <summary>Written only while dual approval applied; kept so the audit trail still names old rows.</summary>
    public const string RoleCountersigned = "Admin.RoleCountersigned";
    public const string RoleRevoked = "Admin.RoleRevoked";
    public const string MasterDataChanged = "Admin.MasterDataChanged";
    public const string SettingsChanged = "Admin.SettingsChanged";
}
