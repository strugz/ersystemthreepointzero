using System.Text.Json;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Administration;
using ERFWeb.Application.Features.Approvals;
using ERFWeb.Domain.Expenses;
using ERFWeb.Infrastructure.Entitlements;
using ERFWeb.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERFWeb.Infrastructure.Approvals;

/// <summary>
/// Finance's credit schedule, one <c>app_settings</c> row. Until Finance first saves it, the schedule is the
/// cutoff the System Administrator set on the Rules page before (<see cref="CreditScheduleRules.FromLegacy"/>).
/// </summary>
public sealed class CreditScheduleService(
    ErfDbContext db,
    ICurrentUser user,
    IClock clock,
    ITransactionRunner tx,
    IWorkflowAuditWriter audit,
    ISystemSettingsService settings,
    EntitlementContext calendar) : ICreditScheduleService, ICreditScheduleReader
{
    private const int FinanceUpcomingWeeks = 6;

    public async Task<CreditScheduleDto> GetAsync(CancellationToken ct = default)
    {
        var row = await db.AppSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == CreditScheduleJson.Key, ct);
        var schedule = await ScheduleAsync(row, ct);
        var updatedBy = row?.UpdatedByUserId is { } id
            ? await db.Users.AsNoTracking().Where(u => u.Id == id).Select(u => u.FullName).FirstOrDefaultAsync(ct)
            : null;
        return new CreditScheduleDto(
            schedule,
            CreditScheduleRules.UpcomingWeeks(clock.UtcNow, calendar.UtcOffset, schedule, FinanceUpcomingWeeks),
            row is not null,
            row?.UpdatedAt,
            updatedBy);
    }

    public async Task<CreditScheduleDto> SaveAsync(CreditSchedule schedule, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        var errors = CreditScheduleRules.Validate(schedule);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors.ToDictionary(e => e.Key, e => new[] { e.Value }));
        }

        var value = CreditScheduleJson.Serialize(CreditScheduleRules.Normalize(schedule, calendar.Today));

        await tx.ExecuteAsync(async token =>
        {
            var row = await db.AppSettings.FirstOrDefaultAsync(s => s.Key == CreditScheduleJson.Key, token);
            var previous = row?.Value ?? CreditScheduleJson.Serialize(await ScheduleAsync(null, token));
            var now = clock.UtcNow;
            if (row is null)
            {
                db.AppSettings.Add(new AppSetting { Key = CreditScheduleJson.Key, Value = value, UpdatedByUserId = user.UserId, UpdatedAt = now });
            }
            else if (row.Value != value)
            {
                row.Value = value;
                row.UpdatedByUserId = user.UserId;
                row.UpdatedAt = now;
            }

            await db.SaveChangesAsync(token);
            if (previous != value)
            {
                var detail = JsonSerializer.Serialize(new Dictionary<string, object> { [CreditScheduleJson.Key] = new { from = previous, to = value } });
                await audit.WriteAsync(new WorkflowAuditEntry(AdminAuditEvents.SettingsChanged, null, user.UserId, detail), token);
            }
        }, ct);

        return await GetAsync(ct);
    }

    public async Task<CreditScheduleViewDto> UpcomingAsync(int count, CancellationToken ct = default)
    {
        var schedule = await CurrentAsync(ct);
        return new CreditScheduleViewDto(
            schedule.Enabled,
            schedule.CreditWeekday,
            CreditScheduleRules.RegularCutoffText(schedule),
            CreditScheduleRules.UpcomingWeeks(clock.UtcNow, calendar.UtcOffset, schedule, Math.Clamp(count, 1, 12)));
    }

    public async Task<DateOnly?> CreditDateForAsync(DateTimeOffset approvedAt, CancellationToken ct = default) =>
        CreditScheduleRules.CreditDateFor(approvedAt, calendar.UtcOffset, await CurrentAsync(ct));

    private async Task<CreditSchedule> CurrentAsync(CancellationToken ct) =>
        await ScheduleAsync(await db.AppSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == CreditScheduleJson.Key, ct), ct);

    private async Task<CreditSchedule> ScheduleAsync(AppSetting? row, CancellationToken ct) =>
        (row is null ? null : CreditScheduleJson.Parse(row.Value))
        ?? CreditScheduleRules.FromLegacy(await settings.GetFinanceRulesAsync(ct));
}
