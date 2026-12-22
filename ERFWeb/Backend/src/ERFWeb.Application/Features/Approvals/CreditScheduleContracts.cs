using ERFWeb.Domain.Expenses;

namespace ERFWeb.Application.Features.Approvals;

/// <summary>
/// Finance's credit schedule as Finance edits it: the schedule in force (<see cref="IsSaved"/> false = taken from
/// the old Rules page cutoff), the next weeks it gives, and who saved it last.
/// </summary>
public sealed record CreditScheduleDto(
    CreditSchedule Schedule,
    IReadOnlyList<CreditWeek> Upcoming,
    bool IsSaved,
    DateTimeOffset? UpdatedAt,
    string? UpdatedByName);

/// <summary>What every signed-in user sees: the regular week in words and the next weeks; no weeks when it is off.</summary>
public sealed record CreditScheduleViewDto(bool Enabled, DayOfWeek CreditWeekday, string RegularCutoffText, IReadOnlyList<CreditWeek> Weeks);

/// <summary>Finance edits the credit schedule (Finance only).</summary>
public interface ICreditScheduleService
{
    Task<CreditScheduleDto> GetAsync(CancellationToken ct = default);

    /// <summary>Validates (400 with field errors), normalizes, saves and audits the schedule.</summary>
    Task<CreditScheduleDto> SaveAsync(CreditSchedule schedule, CancellationToken ct = default);
}

/// <summary>Reads the credit schedule for employees and for stamping a fully approved report.</summary>
public interface ICreditScheduleReader
{
    Task<CreditScheduleViewDto> UpcomingAsync(int count, CancellationToken ct = default);

    /// <summary>The credit day of a report fully approved at <paramref name="approvedAt"/>; null while the schedule is off.</summary>
    Task<DateOnly?> CreditDateForAsync(DateTimeOffset approvedAt, CancellationToken ct = default);
}
