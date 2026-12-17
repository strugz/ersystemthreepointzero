using System.Globalization;

namespace ERFWeb.Domain.Support;

/// <summary>What FWMS records as an IMS Internal Support TTP when IMS closes a concern (FWMS contract of 2026-12-17).</summary>
public sealed record FwmsTtpPayload(
    string Reference,
    string EngineerId,
    string RequesterId,
    string Category,
    string Concern,
    string ActionTaken,
    string StartedAt,
    string ClosedAt);

/// <summary>
/// Rules for sending a closed concern to FWMS: who must be linked to the CRM, the field limits FWMS sets, and
/// which answers are worth another try. FWMS answers the same reference with the same TTP no., so a retry never
/// makes a second TTP.
/// </summary>
public static class FwmsTtpRules
{
    public const int MaxReferenceLength = 40;
    public const int MaxConcernLength = 8000;

    /// <summary>Failure code when FWMS gave no answer (timeout, connection refused).</summary>
    public const string NoAnswer = "NoAnswer";

    /// <summary>Failure code of a Skipped row: the closer or the sender has no CRM employee ID.</summary>
    public const string NoCrmEmployeeId = "NoCrmEmployeeId";

    public static readonly TimeSpan RetryInterval = TimeSpan.FromHours(1);
    public static readonly TimeSpan RetryWindow = TimeSpan.FromDays(3);

    /// <summary>The payload, or null when the closer or the sender is not linked to the CRM (then nothing is sent).</summary>
    public static FwmsTtpPayload? Build(
        string reference,
        string? engineerCrmId,
        string? requesterCrmId,
        ConcernCategory category,
        string subject,
        string message,
        string? closeNote,
        DateTimeOffset createdAt,
        DateTimeOffset closedAt,
        TimeSpan utcOffset)
    {
        ArgumentNullException.ThrowIfNull(reference);
        if (string.IsNullOrWhiteSpace(engineerCrmId) || string.IsNullOrWhiteSpace(requesterCrmId))
        {
            return null;
        }

        return new FwmsTtpPayload(
            Clip(reference, MaxReferenceLength),
            engineerCrmId.Trim(),
            requesterCrmId.Trim(),
            category.ToString(),
            Clip($"{subject} - {message}", MaxConcernLength),
            closeNote?.Trim() ?? string.Empty,
            Stamp(createdAt, utcOffset),
            Stamp(closedAt, utcOffset));
    }

    /// <summary>
    /// True when a failed send may go again: no answer, 401 (the key can be fixed on the server) or 5xx.
    /// 400 and 422 (ENGINEER_NOT_IMS, REQUESTER_NOT_FOUND) would fail the same way, so they stay Failed.
    /// </summary>
    public static bool ShouldRetry(string? failureCode)
    {
        if (failureCode is null || failureCode == NoAnswer)
        {
            return true;
        }

        return int.TryParse(failureCode, NumberStyles.None, CultureInfo.InvariantCulture, out var status)
            && (status == 401 || status >= 500);
    }

    /// <summary>Shown when Record in FWMS cannot send: the closer or the sender is not linked to the CRM.</summary>
    public const string NotLinkedMessage = "The closer or the sender has no CRM link. Link them on the user form, then try again.";

    /// <summary>True when FWMS's refusal is worth trying again later (no answer, 401, 5xx), as opposed to fixing data first.</summary>
    public static bool IsUnavailable(int? httpStatus) => httpStatus is null || httpStatus == 401 || httpStatus >= 500;

    /// <summary>Why Record in FWMS did not record the concern, in words IMS can act on. FWMS's code and field come from its 400/422 answer.</summary>
    public static string RefusalMessage(int? httpStatus, string? code, string? field) => httpStatus switch
    {
        null or >= 500 => "FWMS did not answer. Try again later; ERS also tries again every hour.",
        401 => "FWMS refused the API key. Ask the System Administrator to check FwmsTtp:ApiKey on the server.",
        422 when code == "ENGINEER_NOT_IMS" => "FWMS refused: the person who closed this concern is not an IMS engineer in FWMS.",
        422 when code == "REQUESTER_NOT_FOUND" => "FWMS refused: the sender was not found in FWMS. Check their CRM link on the user form.",
        400 when IsFieldName(field) => $"FWMS refused the field {field}.",
        _ => $"FWMS refused the TTP (HTTP {httpStatus.Value.ToString(CultureInfo.InvariantCulture)}).",
    };

    /// <summary>A retry is due an hour after the last try, for three days after the close.</summary>
    public static bool RetryDue(DateTimeOffset closedAt, DateTimeOffset? lastTry, DateTimeOffset now) =>
        now - closedAt <= RetryWindow && (lastTry is null || now - lastTry.Value >= RetryInterval);

    /// <summary>2026-12-17T09:10:00+08:00, as FWMS expects.</summary>
    private static string Stamp(DateTimeOffset value, TimeSpan offset) =>
        value.ToOffset(offset).ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);

    /// <summary>Only a plain JSON field name from FWMS is echoed back to the user.</summary>
    private static bool IsFieldName(string? field) =>
        !string.IsNullOrEmpty(field) && field.Length <= 40 && field.All(char.IsAsciiLetterOrDigit);

    private static string Clip(string value, int max) => value.Length <= max ? value : value[..max];
}
