using System.Globalization;

namespace ERFWeb.Domain.Expenses;

/// <summary>A holiday week: Finance moves that week's approval cutoff; the credit day stays.</summary>
public sealed record CutoffOverride(DateOnly CreditDate, DateOnly CutoffDate, string CutoffTime, string? Note = null);

/// <summary>
/// Finance's weekly credit schedule (Finance requirement 1, Finance-owned since 2026-12-22): an ER fully approved
/// before the week's cutoff (default Wednesday 12:00, business local time) is credited that week's credit day
/// (default Friday); approved later, the next week's. A notice only: it never blocks filing or approval.
/// Stored as one JSON row; every property has a default.
/// </summary>
public sealed record CreditSchedule
{
    public static readonly CreditSchedule Default = new();

    public bool Enabled { get; init; } = true;

    public DayOfWeek CreditWeekday { get; init; } = DayOfWeek.Friday;

    /// <summary>On or before <see cref="CreditWeekday"/>, in the same week.</summary>
    public DayOfWeek CutoffWeekday { get; init; } = DayOfWeek.Wednesday;

    /// <summary>"HH:mm" (24-hour), business local time.</summary>
    public string CutoffTime { get; init; } = "12:00";

    public IReadOnlyList<CutoffOverride> Overrides { get; init; } = [];
}

/// <summary>One credit week: ERs fully approved before <see cref="CutoffAt"/> are credited on <see cref="CreditDate"/>.</summary>
public sealed record CreditWeek(DateOnly CreditDate, DateTimeOffset CutoffAt, bool IsOverride, string? Note);

public static class CreditScheduleRules
{
    public const int MaxOverrides = 30;
    public const int MaxNoteLength = 120;

    /// <summary>Overrides older than this many days are dropped on save.</summary>
    public const int KeepPastOverrideDays = 60;

    /// <summary>The schedule before Finance first saved one: the old Rules page cutoff, credited on Friday.</summary>
    public static CreditSchedule FromLegacy(FinanceRuleSet rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var legacy = CreditSchedule.Default with
        {
            Enabled = rules.CutoffEnabled,
            CutoffWeekday = rules.CutoffWeekday,
            CutoffTime = rules.CutoffTime,
        };
        return Validate(legacy).Count == 0 ? legacy : CreditSchedule.Default;
    }

    /// <summary>Field errors (camelCase keys, overrides as <c>overrides[i].field</c>); empty when it can be saved.</summary>
    public static IReadOnlyDictionary<string, string> Validate(CreditSchedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        var errors = new Dictionary<string, string>();

        if (!IsWeekday(schedule.CreditWeekday))
        {
            errors["creditWeekday"] = "Choose a weekday from Monday to Friday.";
        }

        if (!IsWeekday(schedule.CutoffWeekday))
        {
            errors["cutoffWeekday"] = "Choose a weekday from Monday to Friday.";
        }
        else if (IsWeekday(schedule.CreditWeekday) && schedule.CutoffWeekday > schedule.CreditWeekday)
        {
            errors["cutoffWeekday"] = "The cutoff must be on or before the credit day.";
        }

        if (FinanceRuleSetRules.ParseTime(schedule.CutoffTime) is null)
        {
            errors["cutoffTime"] = "Enter a time as HH:mm, for example 12:00.";
        }

        var overrides = schedule.Overrides ?? [];
        if (overrides.Count > MaxOverrides)
        {
            errors["overrides"] = $"Keep at most {MaxOverrides} holiday weeks.";
        }

        var seen = new HashSet<DateOnly>();
        for (var i = 0; i < overrides.Count; i++)
        {
            var o = overrides[i];
            var key = $"overrides[{i}]";
            if (o.CreditDate.DayOfWeek != schedule.CreditWeekday)
            {
                errors[$"{key}.creditDate"] = $"Pick a {schedule.CreditWeekday}, the credit day.";
            }
            else if (!seen.Add(o.CreditDate))
            {
                errors[$"{key}.creditDate"] = "This week already has a holiday cutoff.";
            }

            // Within the week: after the previous credit day, and not after this one, so cutoffs stay in order.
            if (o.CutoffDate > o.CreditDate || o.CutoffDate <= o.CreditDate.AddDays(-7))
            {
                errors[$"{key}.cutoffDate"] = "The last date must be in the 6 days before the credit day, or on it.";
            }

            if (FinanceRuleSetRules.ParseTime(o.CutoffTime) is null)
            {
                errors[$"{key}.cutoffTime"] = "Enter a time as HH:mm, for example 12:00.";
            }

            if (o.Note?.Trim().Length > MaxNoteLength)
            {
                errors[$"{key}.note"] = $"Keep the note within {MaxNoteLength} characters.";
            }
        }

        return errors;
    }

    /// <summary>Trimmed, sorted by credit date, without overrides older than <see cref="KeepPastOverrideDays"/>.</summary>
    public static CreditSchedule Normalize(CreditSchedule schedule, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        var keepFrom = today.AddDays(-KeepPastOverrideDays);
        return schedule with
        {
            CutoffTime = schedule.CutoffTime.Trim(),
            Overrides = (schedule.Overrides ?? [])
                .Where(o => o.CreditDate >= keepFrom)
                .OrderBy(o => o.CreditDate)
                .Select(o => o with
                {
                    CutoffTime = o.CutoffTime.Trim(),
                    Note = string.IsNullOrWhiteSpace(o.Note) ? null : o.Note.Trim(),
                })
                .ToList(),
        };
    }

    /// <summary>The next <paramref name="count"/> weeks whose cutoff is still ahead of <paramref name="now"/>; empty when off.</summary>
    public static IReadOnlyList<CreditWeek> UpcomingWeeks(DateTimeOffset now, TimeSpan utcOffset, CreditSchedule schedule, int count)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        if (!schedule.Enabled || Validate(schedule).Count > 0 || count <= 0)
        {
            return [];
        }

        var weeks = new List<CreditWeek>(count);
        var creditDate = FirstCreditDate(now, utcOffset, schedule);
        while (weeks.Count < count)
        {
            var week = Week(creditDate, utcOffset, schedule);
            if (week.CutoffAt > now)
            {
                weeks.Add(week);
            }

            creditDate = creditDate.AddDays(7);
        }

        return weeks;
    }

    /// <summary>The credit day of an ER fully approved at <paramref name="approvedAt"/>; null when the schedule is off.</summary>
    public static DateOnly? CreditDateFor(DateTimeOffset approvedAt, TimeSpan utcOffset, CreditSchedule schedule) =>
        UpcomingWeeks(approvedAt, utcOffset, schedule, 1) is [var week] ? week.CreditDate : null;

    /// <summary>"Wednesday 12:00 PM".</summary>
    public static string RegularCutoffText(CreditSchedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        var time = FinanceRuleSetRules.ParseTime(schedule.CutoffTime) ?? FinanceRuleSetRules.ParseTime(CreditSchedule.Default.CutoffTime)!.Value;
        return $"{schedule.CutoffWeekday} {time.ToString("h:mm tt", CultureInfo.InvariantCulture)}";
    }

    private static bool IsWeekday(DayOfWeek day) => Enum.IsDefined(day) && day is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    // This week's credit day (today on that day); on later days of the week, the coming one.
    private static DateOnly FirstCreditDate(DateTimeOffset now, TimeSpan utcOffset, CreditSchedule schedule)
    {
        var today = DateOnly.FromDateTime(now.ToOffset(utcOffset).DateTime);
        return today.AddDays(((int)schedule.CreditWeekday - (int)today.DayOfWeek + 7) % 7);
    }

    private static CreditWeek Week(DateOnly creditDate, TimeSpan utcOffset, CreditSchedule schedule)
    {
        var holiday = schedule.Overrides?.FirstOrDefault(o => o.CreditDate == creditDate);
        var (date, time) = holiday is null
            ? (creditDate.AddDays((int)schedule.CutoffWeekday - (int)schedule.CreditWeekday), schedule.CutoffTime)
            : (holiday.CutoffDate, holiday.CutoffTime);
        var cutoff = new DateTimeOffset(date.ToDateTime(FinanceRuleSetRules.ParseTime(time)!.Value), utcOffset);
        return new CreditWeek(creditDate, cutoff, holiday is not null, holiday?.Note);
    }
}
