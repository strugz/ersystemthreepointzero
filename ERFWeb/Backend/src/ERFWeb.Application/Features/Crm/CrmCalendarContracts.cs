namespace ERFWeb.Application.Features.Crm;

/// <summary>
/// One entry on a day of the claimant's Field calendar, from the CRM or from MDMPI.App Collection
/// (<see cref="Source"/>, see <see cref="CalendarSources"/>). For a CRM activity <see cref="Completed"/> is false
/// for Open and Cancelled ones, <see cref="Role"/> is Lead or Companion and <see cref="WorkWith"/> names the other
/// people on it (ERFWeb names where linked). <see cref="ClaimedOnThisReport"/> is true when a line of the report
/// under review uses it (CRM only). <see cref="IsLeave"/> marks a whole-day leave or other activity from the CRM
/// calendar (VL, SL, Holiday, ...; the type is <see cref="ActivityType"/>, the text <see cref="Subject"/>).
/// A Collection entry is a visit (type Field or Deferred, with its outcome in <see cref="Status"/> and purpose in
/// <see cref="Subject"/>), a deposit (bank in <see cref="Subject"/>) or a CWT pick-up or document routing; Role is
/// Collector, <see cref="Amount"/> the amount collected or deposited and <see cref="Area"/> the client's area.
/// </summary>
public sealed record CrmCalendarEntryDto(
    string ActivityId,
    string? ActivityType,
    string? Status,
    bool Completed,
    DateTimeOffset? StartAt,
    DateTimeOffset? EndAt,
    string? Subject,
    string? ServiceNumber,
    string? CustomerName,
    string? InstrumentName,
    string? SerialNumber,
    string Role,
    string? WorkWith,
    bool ClaimedOnThisReport,
    bool IsLeave,
    string Source = CalendarSources.Crm,
    decimal? Amount = null,
    string? Area = null);

/// <summary>Where a Field calendar entry comes from.</summary>
public static class CalendarSources
{
    public const string Crm = "Crm";
    public const string Collection = "Collection";
}

/// <summary>
/// How one source of the Field calendar fared: Shown, NotLinked (the account has no link to it), NotConfigured
/// (the server has no settings for it), Unavailable (it did not answer) or LinkStale (the CRM no longer knows the
/// linked ID). One source failing never hides the other.
/// </summary>
public sealed record CalendarSourceDto(string Source, string State);

public static class CalendarSourceStates
{
    public const string Shown = "Shown";
    public const string NotLinked = "NotLinked";
    public const string NotConfigured = "NotConfigured";
    public const string Unavailable = "Unavailable";
    public const string LinkStale = "LinkStale";
}

/// <summary>
/// One day of the report period: the claimant's CRM activities and how many of the report's lines fall on it.
/// <see cref="TimeOff"/> is true when the CRM has the claimant on vacation leave, sick leave or a holiday that day.
/// </summary>
public sealed record CrmCalendarDayDto(DateOnly Date, int ExpenseLineCount, IReadOnlyList<CrmCalendarEntryDto> Entries, bool TimeOff);

/// <summary>
/// The claimant's Field calendar over the report period: CRM activities and MDMPI.App Collection activity.
/// <see cref="Linked"/> is true when the account has a CRM employee link; <see cref="Sources"/> says how each source
/// fared. <see cref="Days"/> is empty when the account is linked to neither.
/// </summary>
public sealed record CrmCalendarDto(
    bool Linked,
    string EmployeeName,
    DateOnly? DateFrom,
    DateOnly? DateTo,
    IReadOnlyList<CrmCalendarDayDto> Days,
    IReadOnlyList<CalendarSourceDto> Sources);

public interface ICrmCalendarService
{
    /// <summary>
    /// The CRM and Collection activity of the report's claimant on each day of the report period, for a signatory
    /// who may view the report. 404 for an unknown report, 403 when the caller may not view it; a source that cannot
    /// answer is reported in <see cref="CrmCalendarDto.Sources"/>.
    /// </summary>
    Task<CrmCalendarDto> GetForReportAsync(Guid reportId, CancellationToken ct = default);
}
