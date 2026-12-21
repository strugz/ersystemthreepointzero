using System.Globalization;
using System.Text.Json;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Administration;
using ERFWeb.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ERFWeb.Infrastructure.Administration;

/// <summary>
/// The System Administrator's delete for Scope, Rates and Master data entries (the API allows that role only).
/// Setup rows that point at the entry go with it; anything a report holds blocks it (user's decision 2026-12-21),
/// so filed R47s, budgets and fare legs never change. One transaction and one <c>Admin.EntryDeleted</c> audit row each.
/// </summary>
public sealed class AdminEntryService(
    ErfDbContext db,
    ICurrentUser user,
    ITransactionRunner tx,
    IWorkflowAuditWriter audit) : IAdminEntryService
{
    public async Task DeleteAsync(AdminEntryKind kind, string id, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        var number = kind == AdminEntryKind.Currency ? 0 : ParseLong(id);

        try
        {
            await tx.ExecuteAsync(async token =>
            {
                var removed = kind switch
                {
                    AdminEntryKind.ScopeAssignment => await DeleteScopeAssignmentsAsync(db.ScopeAssignments.Where(s => s.Id == number), token),
                    AdminEntryKind.RateProfile => await DeleteRateProfileAsync(number, token),
                    AdminEntryKind.RateProfileLine => await db.RateProfileLines.Where(l => l.Id == number).ExecuteDeleteAsync(token),
                    AdminEntryKind.RateAssignment => await db.RateProfileAssignments.Where(a => a.Id == number).ExecuteDeleteAsync(token),
                    AdminEntryKind.Department => await DeleteDepartmentAsync(number, token),
                    AdminEntryKind.CostCenter => await DeleteCostCenterAsync(number, token),
                    AdminEntryKind.Currency => await DeleteCurrencyAsync(id, token),
                    AdminEntryKind.Site => await db.Sites.Where(s => s.Id == number).ExecuteDeleteAsync(token),
                    AdminEntryKind.FareMode => await DeleteFareModeAsync(number, token),
                    AdminEntryKind.JobGrade => await DeleteJobGradeAsync(number, token),
                    AdminEntryKind.DocumentType => await DeleteDocumentTypeAsync(number, token),
                    // Legs store the gate's name and their toll as values, so nothing blocks deleting a gate or a rate.
                    AdminEntryKind.TollGate => await db.TollGates.Where(g => g.Id == number).ExecuteDeleteAsync(token),
                    AdminEntryKind.TollRate => await db.TollRates.Where(r => r.Id == number).ExecuteDeleteAsync(token),
                    _ => throw new ValidationException("kind", "Unknown kind of entry."),
                };

                if (removed == 0)
                {
                    throw new NotFoundException();
                }

                await audit.WriteAsync(new WorkflowAuditEntry("Admin.EntryDeleted", null, user.UserId,
                    JsonSerializer.Serialize(new { kind = kind.ToString(), id })), token);
            }, ct);
        }
        catch (Exception ex) when (IsForeignKeyViolation(ex))
        {
            throw new ConflictException("Other records still use this entry. Deactivate it instead.");
        }
    }

    private async Task<int> DeleteScopeAssignmentsAsync(IQueryable<ScopeAssignment> assignments, CancellationToken ct)
    {
        var ids = assignments.Select(s => s.Id);
        await db.ScopeAssignmentMembers.Where(m => ids.Contains(m.ScopeAssignmentId)).ExecuteDeleteAsync(ct);
        return await assignments.ExecuteDeleteAsync(ct);
    }

    private async Task<int> DeleteRateProfileAsync(long profileId, CancellationToken ct)
    {
        await db.RateProfileAssignments.Where(a => a.RateProfileId == profileId).ExecuteDeleteAsync(ct);
        await db.RateProfileLines.Where(l => l.RateProfileId == profileId).ExecuteDeleteAsync(ct);
        return await db.RateProfiles.Where(p => p.Id == profileId).ExecuteDeleteAsync(ct);
    }

    /// <summary>Scope and rate assignments for the department go; users and cost centers only lose the link.</summary>
    private async Task<int> DeleteDepartmentAsync(long departmentId, CancellationToken ct)
    {
        if (await db.ExpenseReports.AnyAsync(r => r.DepartmentId == departmentId || r.ChargedDepartmentId == departmentId, ct))
        {
            throw new ConflictException("Expense reports are charged to this department, so it cannot be deleted. Deactivate it instead.");
        }

        await db.Users.Where(u => u.DepartmentId == departmentId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.DepartmentId, (long?)null), ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE users SET other_department_ids = array_remove(other_department_ids, {departmentId}) WHERE {departmentId} = ANY(other_department_ids)", ct);
        await db.CostCenters.Where(c => c.DepartmentId == departmentId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.DepartmentId, (long?)null), ct);
        await DeleteScopeAssignmentsAsync(db.ScopeAssignments.Where(s => s.DepartmentId == departmentId), ct);
        await db.RateProfileAssignments.Where(a => a.DepartmentId == departmentId).ExecuteDeleteAsync(ct);
        await db.DepartmentSignatories.Where(s => s.DepartmentId == departmentId).ExecuteDeleteAsync(ct);
        return await db.Departments.Where(d => d.Id == departmentId).ExecuteDeleteAsync(ct);
    }

    private async Task<int> DeleteCostCenterAsync(long costCenterId, CancellationToken ct)
    {
        await db.Users.Where(u => u.CostCenterId == costCenterId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.CostCenterId, (long?)null), ct);
        await db.CostCenterBudgets.Where(b => b.CostCenterId == costCenterId).ExecuteDeleteAsync(ct);
        return await db.CostCenters.Where(c => c.Id == costCenterId).ExecuteDeleteAsync(ct);
    }

    private async Task<int> DeleteCurrencyAsync(string code, CancellationToken ct)
    {
        if (await db.Currencies.AnyAsync(c => c.Code == code && c.IsDefault, ct))
        {
            throw new ConflictException("This is the default currency, so it cannot be deleted.");
        }

        if (await db.RateProfileLines.AnyAsync(l => l.Currency == code, ct))
        {
            throw new ConflictException("Rate lines use this currency, so it cannot be deleted. Deactivate it instead.");
        }

        return await db.Currencies.Where(c => c.Code == code).ExecuteDeleteAsync(ct);
    }

    private async Task<int> DeleteFareModeAsync(long fareModeId, CancellationToken ct)
    {
        if (await db.ExpenseTransportItems.AnyAsync(t => t.FareModeId == fareModeId, ct))
        {
            throw new ConflictException("Expense lines use this fare mode, so it cannot be deleted. Deactivate it instead.");
        }

        return await db.FareModes.Where(f => f.Id == fareModeId).ExecuteDeleteAsync(ct);
    }

    /// <summary>Users keep no grade; Grade rate assignments for it go.</summary>
    private async Task<int> DeleteJobGradeAsync(long jobGradeId, CancellationToken ct)
    {
        var code = await db.JobGrades.Where(g => g.Id == jobGradeId).Select(g => g.Code).SingleOrDefaultAsync(ct)
            ?? throw new NotFoundException();

        await db.Users.Where(u => u.JobGrade == code)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.JobGrade, (string?)null), ct);
        await db.RateProfileAssignments.Where(a => a.JobGrade == code).ExecuteDeleteAsync(ct);
        return await db.JobGrades.Where(g => g.Id == jobGradeId).ExecuteDeleteAsync(ct);
    }

    private async Task<int> DeleteDocumentTypeAsync(long documentTypeId, CancellationToken ct)
    {
        var type = await db.AttachmentDocumentTypes.Where(t => t.Id == documentTypeId)
            .Select(t => new { t.Code, t.IsBuiltIn }).SingleOrDefaultAsync(ct)
            ?? throw new NotFoundException();
        if (type.IsBuiltIn)
        {
            throw new ConflictException("The Finance rules check this built-in document type, so it cannot be deleted.");
        }

        if (await db.ReceiptAttachments.AnyAsync(a => a.DocumentType == type.Code, ct))
        {
            throw new ConflictException("Uploaded files use this document type, so it cannot be deleted. Deactivate it instead.");
        }

        return await db.AttachmentDocumentTypes.Where(t => t.Id == documentTypeId).ExecuteDeleteAsync(ct);
    }

    private static long ParseLong(string id) =>
        long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : throw new NotFoundException();

    private static bool IsForeignKeyViolation(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (e is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
            {
                return true;
            }
        }

        return false;
    }
}
