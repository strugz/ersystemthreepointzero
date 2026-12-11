using System.Text.Json;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Administration;
using ERFWeb.Application.Features.Entitlements;
using ERFWeb.Application.Features.Expenses;
using ERFWeb.Domain;
using ERFWeb.Domain.Administration;
using ERFWeb.Domain.Expenses;
using ERFWeb.Domain.Scope;
using ERFWeb.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ERFWeb.Infrastructure.Expenses;

/// <summary>
/// Files a report into the ordered approval pipeline (see plan §13.1) and reopens a filed
/// report for correction. Both run in one serializable transaction with an audit row.
/// </summary>
public sealed class ReportFilingService(
    ErfDbContext db,
    ICurrentUser user,
    IClock clock,
    ITransactionRunner tx,
    IWorkflowAuditWriter audit,
    IApprovalNotifier notifier,
    IReferenceNumberGenerator referenceNumbers,
    ReportEditGate gate,
    ExpenseReportDetailLoader loader,
    WorkWithMealCheck workWithMeals,
    DuplicateMealCheck duplicateMeals,
    ISystemSettingsService settings,
    IApprovalRouter router,
    Entitlements.EntitlementContext calendar,
    ILogger<ReportFilingService> logger) : IReportFilingService
{
    public async Task<FileReportResultDto> FileAsync(Guid reportId, CancellationToken ct = default)
    {
        var outcome = await tx.ExecuteAsync(async token =>
        {
            var report = await gate.LoadOwnedAsync(reportId, token);

            var employee = await db.Users.AsNoTracking()
                .Where(u => u.Id == report.EmployeeUserId)
                .Select(u => new { u.FullName, u.CreatedAt, u.DepartmentId, u.HasFleetCard, u.MultiDepartmentEnabled, u.OtherDepartmentIds })
                .FirstAsync(token);

            // Spec 9.11: a newly registered employee files only after the cooling period.
            var coolingDays = await settings.GetCoolingPeriodDaysAsync(token);
            var coolingElapsed = AccountRules.CoolingPeriodElapsed(employee.CreatedAt, clock.UtcNow, coolingDays);

            var lineCount = await db.ExpenseLines.CountAsync(l => l.ReportId == reportId && l.IsActive, token);
            var reportTotal = await db.ExpenseLines.Where(l => l.ReportId == reportId && l.IsActive).SumAsync(l => (decimal?)l.TotalAmount, token) ?? 0m;

            // A report charged to another department files only while the account still allows that department.
            var departmentProblem = MultiDepartmentRules.IsAllowed(report.ChargedDepartmentId, employee.DepartmentId, employee.MultiDepartmentEnabled, employee.OtherDepartmentIds)
                ? null
                : MultiDepartmentRules.FilingProblem(report.ChargedDepartmentId, employee.DepartmentId, employee.MultiDepartmentEnabled, employee.OtherDepartmentIds,
                    await DepartmentNameAsync(report.ChargedDepartmentId, token), await DepartmentNameAsync(employee.DepartmentId, token));

            // Spec 9.3: the approvers are resolved from scope now and snapshotted, so later scope edits never re-route this report.
            var routing = departmentProblem is null
                ? await router.RouteAsync(report.EmployeeUserId, reportTotal, calendar.Today, report.ChargedDepartmentId, token)
                : new RoutingResultDto([], departmentProblem);
            var route = routing.Approvers;
            var cashAmount = await db.CashAdvanceLines.AsNoTracking()
                .Where(c => c.ReportId == reportId).SumAsync(c => (decimal?)c.Amount, token) ?? 0m;

            // Finance rules: categories switched off, and the documents Sponsorship and Demo need.
            var lineCategories = await db.ExpenseLines.AsNoTracking()
                .Where(l => l.ReportId == reportId && l.IsActive).Select(l => l.Category).Distinct().ToListAsync(token);
            var attachedTypes = await db.ReceiptAttachments.AsNoTracking()
                .Where(a => a.ReportId == reportId && ((a.DocumentType != nameof(AttachmentDocumentType.IsoAttendanceSheet) && a.DocumentType != nameof(AttachmentDocumentType.JobOrder)) || a.FormCodeCheck != null))
                .Select(a => a.DocumentType).Distinct().ToListAsync(token);
            var financeRules = await settings.GetFinanceRulesAsync(token);
            var categoryProblems = CategoryDocumentRules.FilingProblems(lineCategories, AttachmentDocumentCodes.Counted(attachedTypes), financeRules).ToList();
            if (FleetCardRules.Restricts(financeRules, employee.HasFleetCard) && lineCategories.Contains(ExpenseCategory.Gas))
            {
                var gasLines = await db.ExpenseLines.AsNoTracking()
                    .Where(l => l.ReportId == reportId && l.IsActive && l.Category == ExpenseCategory.Gas)
                    .Select(l => new GasLineReason(l.TransactionDate, l.Particulars))
                    .ToListAsync(token);
                categoryProblems.AddRange(FleetCardRules.FilingProblems(gasLines, financeRules, employee.HasFleetCard));
            }

            var workWithProblems = await workWithMeals.ReportProblemsAsync(reportId, financeRules, token);
            var mealProblems = await duplicateMeals.ReportProblemsAsync(reportId, report.EmployeeUserId, token);

            var blockers = ReportWorkflowRules.FilingBlockers(
                report.Status, lineCount, route.Count, report.Purpose, report.ReportType, cashAmount, report.RevolvingFundAmount,
                coolingElapsed, routing.Problem, categoryProblems, workWithProblems, mealProblems,
                hasReportPeriod: report.DateFrom is not null && report.DateTo is not null);
            if (blockers.Count > 0)
            {
                throw new ValidationException(new Dictionary<string, string[]> { ["report"] = blockers.ToArray() });
            }

            var isRefile = report.FiledAt is not null;
            var now = clock.UtcNow;

            // Re-filing after a return starts a fresh cycle; earlier steps are kept as history.
            if (isRefile)
            {
                report.CurrentCycle += 1;
            }

            // Snapshot the current route so later route edits never affect an in-flight report.
            foreach (var step in route)
            {
                db.ApprovalSteps.Add(new ApprovalStep
                {
                    ReportId = reportId,
                    Cycle = report.CurrentCycle,
                    StepOrder = step.StepOrder,
                    SignatoryLevel = (short)step.Level,
                    ApproverUserId = step.UserId,
                    Status = ApprovalStatus.Pending,
                });
            }

            // The reference number is issued once, on first filing, and kept across returns and re-files
            // so the series has no gaps from deleted drafts.
            report.ReferenceNo ??= await referenceNumbers.NextAsync(now, token);

            report.Status = ReportStatus.ForApproval;

            // The department's cost center counts this report's spending; snapshotted so a later move does not shift it.
            report.DepartmentId = MultiDepartmentRules.Effective(report.ChargedDepartmentId, employee.DepartmentId);
            report.FiledAt = now;

            // Finance requirement 1: with "Flag for Finance", a report filed after the weekly cutoff is marked late.
            report.FiledLate = FilingCutoffRules.FlagAsLate(now, calendar.UtcOffset, financeRules);
            report.ApprovedAt = null;
            report.CancelNote = null;
            report.UpdatedAt = now;
            await db.SaveWithConcurrencyAsync(token);

            var detail = JsonSerializer.Serialize(new { cycle = report.CurrentCycle, referenceNo = report.ReferenceNo, approvers = route.Select(r => new { r.UserId, r.Level }), refile = isRefile });
            await audit.WriteAsync(new WorkflowAuditEntry(isRefile ? "ReportRefiled" : "ReportFiled", reportId, user.UserId, detail), token);

            var first = route[0];
            return new
            {
                Result = new FileReportResultDto(reportId, report.Status, report.CurrentCycle, first.FullName),
                Notification = new ReportFiledNotification(
                    reportId, report.ReferenceNo, employee.FullName, first.UserId, first.FullName, first.Email, first.MobileNo,
                    report.CurrentCycle, isRefile),
            };
        }, ct);

        // Notify after commit: a delivery failure must never roll back a successful filing.
        try
        {
            await notifier.NotifyReportFiledAsync(outcome.Notification, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Filing notification failed for report {ReportId}", reportId);
        }

        return outcome.Result;
    }

    private async Task<string?> DepartmentNameAsync(long? departmentId, CancellationToken ct) =>
        departmentId is { } id
            ? await db.Departments.AsNoTracking().Where(d => d.Id == id).Select(d => d.Name).FirstOrDefaultAsync(ct)
            : null;

    public async Task<ExpenseReportDetailDto> ReopenAsync(Guid reportId, CancellationToken ct = default)
    {
        await tx.ExecuteAsync(async token =>
        {
            var report = await gate.LoadOwnedAsync(reportId, token);
            var anyApproverActed = await db.ApprovalSteps.AnyAsync(s => s.ReportId == reportId && s.Cycle == report.CurrentCycle
                && (s.Status == ApprovalStatus.Approved || s.Status == ApprovalStatus.Overridden), token);
            if (!ReportWorkflowRules.CanReopen(report.Status, anyApproverActed))
            {
                throw new ConflictException(anyApproverActed
                    ? "An approver has already acted, so the amounts are locked. Ask your approver to return the report."
                    : $"A report in status '{report.Status}' cannot be reopened.");
            }

            var now = clock.UtcNow;
            var pending = await db.ApprovalSteps
                .Where(s => s.ReportId == reportId && s.Cycle == report.CurrentCycle && s.Status == ApprovalStatus.Pending)
                .ToListAsync(token);
            foreach (var step in pending)
            {
                step.Status = ApprovalStatus.Superseded;
                step.ActedAt = now;
            }

            // Approved reports already have Finance tracking; pulling the report back withdraws it.
            var finance = await db.FinanceTrackings.FirstOrDefaultAsync(f => f.ReportId == reportId, token);
            if (finance is not null)
            {
                db.FinanceTrackings.Remove(finance);
            }

            var previous = report.Status;
            report.Status = ReportStatus.New;
            report.ApprovedAt = null;
            report.UpdatedAt = now;
            await db.SaveWithConcurrencyAsync(token);

            var detail = JsonSerializer.Serialize(new { from = previous.ToString(), cycle = report.CurrentCycle, supersededSteps = pending.Count });
            await audit.WriteAsync(new WorkflowAuditEntry("ReportReopened", reportId, user.UserId, detail), token);
        }, ct);

        return await loader.LoadAsync(reportId, ct);
    }
}
