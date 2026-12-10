using System.Globalization;

namespace ERFWeb.Domain.Expenses;

/// <summary>
/// A collector's MDMPI.App Collection activity on the review page's Field calendar. MDMPI.App stores each date as
/// text, <c>yyyy-MM-ddTHH:mm:ss.ffffff</c> in Philippine time with no offset, so a period is searched as a text
/// range (the fixed-width ISO form sorts like the date) and each value is read back as +08:00.
/// </summary>
public static class CollectionCalendarRules
{
    public const string EngagementPrefix = "ENG-";
    public const string DepositPrefix = "DEP-";
    public const string ActivityPrefix = "ACT-";

    private static readonly TimeSpan PhilippineOffset = TimeSpan.FromHours(8);

    private static readonly string[] Formats =
    [
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF",
        "yyyy-MM-dd'T'HH:mm",
        "yyyy-MM-dd HH:mm:ss.FFFFFFF",
        "yyyy-MM-dd",
    ];

    /// <summary>The first text value of the period, included.</summary>
    public static string RangeStart(DateOnly from) => from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>The day after the period, excluded: every time on <paramref name="to"/> sorts below it.</summary>
    public static string RangeEnd(DateOnly to) => to.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>The stored text as a Philippine time; null when it is not one of MDMPI.App's date forms.</summary>
    public static DateTimeOffset? TryParseLocal(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)
            || !DateTime.TryParseExact(value.Trim(), Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
        {
            return null;
        }

        return new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), PhilippineOffset);
    }

    /// <summary>True when the stored text had a time of day (a bare date shows as "No time").</summary>
    public static bool HasTime(string? value) => value is not null && value.Trim().Length > 10;
}
