using System.Text.Json;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Administration;
using ERFWeb.Application.Features.Approvals;
using ERFWeb.Application.Features.Crm;
using ERFWeb.Application.Features.Entitlements;
using ERFWeb.Domain.Administration;
using ERFWeb.Domain.Expenses;
using ERFWeb.Domain.Notifications;
using ERFWeb.Domain.Scope;
using ERFWeb.Application.Features.Lookups;
using ERFWeb.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERFWeb.Infrastructure.Lookups;

/// <summary>Reference lookups for the report editor (LINQ read-only).</summary>
public sealed class LookupService(
    ErfDbContext db,
    ICurrentUser user,
    ISystemSettingsService settings,
    IClock clock,
    IApprovalRouter router,
    IRateService rates,
    ICrmActivityDirectory crm,
    ITransactionRunner tx,
    IWorkflowAuditWriter audit,
    ICreditScheduleReader creditSchedule,
    Entitlements.EntitlementContext calendar) : ILookupService
{
    private const int MaxWorkWithResults = 50;
    private const int MaxCopyRecipientResults = 50;

    public async Task<IReadOnlyList<WorkWithOptionDto>> WorkWithAsync(string? search, CancellationToken ct = default)
    {
        var users =
            from u in db.Users.AsNoTracking()
            where u.IsActive && u.WorkWithEnabled && u.Id != user.UserId
            join dj in db.Departments.AsNoTracking() on u.DepartmentId equals (long?)dj.Id into ds
            from d in ds.DefaultIfEmpty()
            select new { u.Id, u.FullName, u.Position, Department = d != null ? d.Name : null };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            users = users.Where(x => EF.Functions.ILike(x.FullName, term));
        }

        return await users
            .OrderBy(x => x.FullName)
            .Take(MaxWorkWithResults)
            .Select(x => new WorkWithOptionDto(x.Id, x.FullName, x.Position, x.Department))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CopyRecipientOptionDto>> CopyRecipientsAsync(string? search, CancellationToken ct = default)
    {
        if (!VisminCopyRules.CanSend(await settings.GetVisminCopyAsync(ct), user.UserId))
        {
            return [];
        }

        var users =
            from u in db.Users.AsNoTracking()
            where u.IsActive && u.Id != user.UserId
            join dj in db.Departments.AsNoTracking() on u.DepartmentId equals (long?)dj.Id into ds
            from d in ds.DefaultIfEmpty()
            select new { u.Id, u.FullName, u.Position, Department = d != null ? d.Name : null };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            users = users.Where(x => EF.Functions.ILike(x.FullName, term));
        }

        return await users
            .OrderBy(x => x.FullName)
            .Take(MaxCopyRecipientResults)
            .Select(x => new CopyRecipientOptionDto(x.Id, x.FullName, x.Position, x.Department))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DepartmentOptionDto>> DepartmentsAsync(CancellationToken ct = default) =>
        await db.Departments.AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentOptionDto(d.Id, d.Code, d.Name))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<FareModeOptionDto>> FareModesAsync(CancellationToken ct = default) =>
        await db.FareModes.AsNoTracking()
            .Where(m => m.IsActive)
            .OrderBy(m => m.SortOrder).ThenBy(m => m.Name)
            .Select(m => new FareModeOptionDto(m.Id, m.Code, m.Name, m.RequiresDetail, m.ReceiptExpected))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DocumentTypeOptionDto>> DocumentTypesAsync(CancellationToken ct = default) =>
        await db.AttachmentDocumentTypes.AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Name)
            .Select(t => new DocumentTypeOptionDto(t.Code, t.Name, t.Hint))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TollGateOptionDto>> TollGatesAsync(CancellationToken ct = default) =>
        await db.TollGates.AsNoTracking()
            .Where(g => g.IsActive)
            .OrderBy(g => g.SortOrder).ThenBy(g => g.Expressway).ThenBy(g => g.Name)
            .Select(g => new TollGateOptionDto(g.Expressway, g.Name))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TollRateOptionDto>> TollRatesAsync(CancellationToken ct = default) =>
        await db.TollRates.AsNoTracking()
            .Where(r => r.IsActive)
            .OrderBy(r => r.Expressway).ThenBy(r => r.EntryGate).ThenBy(r => r.ExitGate).ThenBy(r => r.EffectiveFrom)
            .Select(r => new TollRateOptionDto(r.Expressway, r.EntryGate, r.ExitGate, r.Amount, r.EffectiveFrom))
            .ToListAsync(ct);

    /// <summary>The rates in force on the expense date (spec section 5); today when no date is given.</summary>
    public async Task<EmployeeRatesDto> MyRatesAsync(DateOnly? date = null, long? departmentId = null, CancellationToken ct = default)
    {
        var account = await MyDepartmentsAsync(ct);
        var charged = account is not null && MultiDepartmentRules.IsAllowed(departmentId, account.DepartmentId, account.MultiDepartmentEnabled, account.OtherDepartmentIds)
            ? MultiDepartmentRules.StoredChoice(departmentId, account.DepartmentId)
            : null;
        var editorRates = await rates.EditorRatesAsync(user.UserId, date ?? calendar.Today, charged, ct);
        var financeRules = await settings.GetFinanceRulesAsync(ct);
        return editorRates with { LodgingRate = LodgingRules.Rate(financeRules, editorRates.LodgingRate) };
    }

    public async Task<MyFilingReadinessDto> MyFilingReadinessAsync(long? departmentId = null, CancellationToken ct = default)
    {
        var account = await db.Users.AsNoTracking()
            .Where(u => u.Id == user.UserId)
            .Select(u => new { HasSignature = u.Signature != null && u.Signature.Length > 0, u.CreatedAt, u.CrmEmployeeId, u.HasFleetCard })
            .FirstOrDefaultAsync(ct);
        var hasSignature = account?.HasSignature ?? false;

        var coolingDays = await settings.GetCoolingPeriodDaysAsync(ct);
        var coolingElapsed = account is null || AccountRules.CoolingPeriodElapsed(account.CreatedAt, clock.UtcNow, coolingDays);
        var coolingEndsAt = account is null || coolingElapsed ? (DateTimeOffset?)null : account.CreatedAt.AddDays(coolingDays);

        // The departments the employee may charge a report to, main first (one unless the account allows more).
        var mine = await MyDepartmentsAsync(ct);
        var allowedIds = mine is null ? [] : MultiDepartmentRules.Allowed(mine.DepartmentId, mine.MultiDepartmentEnabled, mine.OtherDepartmentIds);
        var names = await db.Departments.AsNoTracking()
            .Where(d => allowedIds.Contains(d.Id) || d.Id == departmentId)
            .ToDictionaryAsync(d => d.Id, d => new DepartmentOptionDto(d.Id, d.Code, d.Name), ct);
        var departments = allowedIds.Where(names.ContainsKey).Select(id => names[id]).ToList();

        // A zero total shows the base route; a larger report may still add a Level 2 step at filing.
        var charged = MultiDepartmentRules.StoredChoice(departmentId, mine?.DepartmentId);
        var departmentProblem = mine is null
            ? null
            : MultiDepartmentRules.FilingProblem(charged, mine.DepartmentId, mine.MultiDepartmentEnabled, mine.OtherDepartmentIds,
                charged is { } c && names.TryGetValue(c, out var chargedName) ? chargedName.Name : null,
                mine.DepartmentId is { } m && names.TryGetValue(m, out var mainName) ? mainName.Name : null);
        var routing = departmentProblem is null
            ? await router.RouteAsync(user.UserId, 0m, calendar.Today, charged, ct)
            : new RoutingResultDto([], departmentProblem);
        var approvers = routing.Approvers.Select(a => a.FullName).ToList();

        var crmAvailable = crm.IsConfigured && !string.IsNullOrWhiteSpace(account?.CrmEmployeeId);
        var financeRules = await settings.GetFinanceRulesAsync(ct);
        var credit = (await creditSchedule.UpcomingAsync(1, ct)).Weeks.FirstOrDefault();
        var canSendVisminCopy = VisminCopyRules.CanSend(await settings.GetVisminCopyAsync(ct), user.UserId);
        var documents = CategoryDocumentRules.Required(financeRules)
            .Select(d => new RequiredDocumentDto(d.Category, d.DocumentType, d.Label))
            .ToList();
        return new MyFilingReadinessDto(hasSignature, approvers.Count, approvers, coolingElapsed, coolingEndsAt, routing.Problem, crmAvailable,
            credit, CategoryDocumentRules.Disabled(financeRules), documents,
            WorkWithMealRules.Notice(financeRules), FleetCardRules.ReasonsFor(financeRules, account?.HasFleetCard ?? false),
            financeRules.FleetCardOtherReasonAllowed, departments, canSendVisminCopy);
    }

    private sealed record MyDepartments(long? DepartmentId, bool MultiDepartmentEnabled, List<long> OtherDepartmentIds);

    private Task<MyDepartments?> MyDepartmentsAsync(CancellationToken ct) =>
        db.Users.AsNoTracking()
            .Where(u => u.Id == user.UserId)
            .Select(u => new MyDepartments(u.DepartmentId, u.MultiDepartmentEnabled, u.OtherDepartmentIds))
            .FirstOrDefaultAsync(ct);

    public async Task<MyVehicleDto> MyVehicleAsync(CancellationToken ct = default) =>
        await db.Users.AsNoTracking()
            .Where(u => u.Id == user.UserId)
            .Select(u => new MyVehicleDto(u.VehicleModel, u.VehiclePlateNo))
            .FirstOrDefaultAsync(ct)
        ?? new MyVehicleDto(null, null);

    /// <summary>Always the signed-in user's own vehicle; the audit row says only that it changed, never the values.</summary>
    public async Task<MyVehicleDto> UpdateMyVehicleAsync(UpdateMyVehicleRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var problems = VehicleParticulars.VehicleProblems(request.Model, request.PlateNo);
        if (problems.Count > 0)
        {
            throw new ValidationException(problems.ToDictionary(p => p.Key, p => new[] { p.Value }));
        }

        var model = string.IsNullOrWhiteSpace(request.Model) ? null : request.Model.Trim();
        var plate = VehicleParticulars.NormalizePlate(request.PlateNo);

        return await tx.ExecuteAsync(async token =>
        {
            var account = await db.Users.FirstOrDefaultAsync(u => u.Id == user.UserId, token)
                ?? throw new NotFoundException("Account not found.");
            if (account.VehicleModel != model || account.VehiclePlateNo != plate)
            {
                account.VehicleModel = model;
                account.VehiclePlateNo = plate;
                await db.SaveChangesAsync(token);
                await audit.WriteAsync(new WorkflowAuditEntry(AccountAuditEvents.VehicleChanged, null, user.UserId,
                    JsonSerializer.Serialize(new { cleared = model is null })), token);
            }

            return new MyVehicleDto(model, plate);
        }, ct);
    }
}
