using ERFWeb.Application.Common;
using ERFWeb.Domain.Support;

namespace ERFWeb.Application.Features.Support;

/// <summary>What the sign-in page shows (anonymous): the IMS office line, only while Contact IMS is on.</summary>
public sealed record SupportContactDto(string? OfficePhone, string? OfficeHours);

/// <summary>
/// Contact IMS for the signed-in user: whether the form is on, the office line, whether they answer concerns
/// (a recipient on the Rules page, or System Administrator), and how many they may still send today.
/// </summary>
public sealed record SupportOptionsDto(
    bool Enabled,
    string? OfficePhone,
    string? OfficeHours,
    bool CanAnswer,
    int DailyLimit,
    int SentLast24Hours,
    bool CanView);

public sealed record SubmitConcernRequest(
    ConcernCategory Category,
    string? Subject,
    string? Message,
    Guid? ReportId = null,
    string? Page = null,
    string? AppVersion = null);

public sealed record ReplyConcernRequest(string? Message);

/// <param name="Note">Optional; sent to the sender like a reply.</param>
public sealed record CloseConcernRequest(string? Note);

/// <summary>Mine: the caller's own concerns. Open and Closed: the concerns the caller answers.</summary>
public enum ConcernListView
{
    Mine,
    Open,
    Closed,
}

public sealed record ConcernListQuery : PagedRequest
{
    public ConcernListView View { get; init; } = ConcernListView.Mine;
}

public sealed record SupportConcernListItemDto(
    long Id,
    string ReferenceNo,
    ConcernCategory Category,
    string Subject,
    ConcernStatus Status,
    string SenderName,
    string? ReportReferenceNo,
    int ReplyCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastReplyAt);

public sealed record SupportConcernReplyDto(long Id, string AuthorName, bool FromSender, string Message, DateTimeOffset CreatedAt);

/// <summary>One message sent about the concern; counts and status only.</summary>
public sealed record SupportDeliveryDto(string EventKey, string Channel, string Audience, string Status, int RecipientCount, DateTimeOffset? SentAt);

public sealed record SupportConcernDto(
    long Id,
    string ReferenceNo,
    ConcernCategory Category,
    string Subject,
    string Message,
    ConcernStatus Status,
    string SenderName,
    string? SenderPosition,
    bool IsMine,
    Guid? ReportId,
    string? ReportReferenceNo,
    string? Page,
    string? AppVersion,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ClosedAt,
    string? ClosedByName,
    bool CanAnswer,
    IReadOnlyList<SupportConcernReplyDto> Replies,
    IReadOnlyList<SupportDeliveryDto> Deliveries,
    string? FwmsTtpNo,
    bool CanRecordInFwms,
    bool ShowImsDetails);

public interface ISupportConcernService
{
    Task<SupportContactDto> GetContactAsync(CancellationToken ct = default);

    Task<SupportOptionsDto> GetOptionsAsync(CancellationToken ct = default);

    /// <summary>
    /// Saves the concern, then sends it to its recipients; a failed send never fails the request. The screenshots
    /// (optional) go only as attachments of the recipients' email and are not stored.
    /// </summary>
    Task<SupportConcernDto> SubmitAsync(SubmitConcernRequest request, IReadOnlyList<byte[]>? screenshots = null, CancellationToken ct = default);

    Task<PagedResult<SupportConcernListItemDto>> ListAsync(ConcernListQuery query, CancellationToken ct = default);

    Task<SupportConcernDto> GetAsync(long id, CancellationToken ct = default);

    /// <summary>The sender or a recipient adds to the thread; the other side gets it by SMS and email. 409 once closed.</summary>
    Task<SupportConcernDto> ReplyAsync(long id, ReplyConcernRequest request, CancellationToken ct = default);

    /// <summary>A recipient closes the concern (409 when already closed); the sender is told and FWMS records it as a TTP.</summary>
    Task<SupportConcernDto> CloseAsync(long id, CloseConcernRequest request, CancellationToken ct = default);

    /// <summary>
    /// Record in FWMS: the IMS user who closed the concern sends it (no TTP no. yet) to FWMS now. 403 for anyone else;
    /// 409 while open, already recorded or refused by FWMS (with the reason); 503 while FwmsTtp is not set up or FWMS
    /// does not answer.
    /// </summary>
    Task<SupportConcernDto> RecordInFwmsAsync(long id, CancellationToken ct = default);
}

/// <summary>Audit events of Contact IMS: ids and counts only, never the text, numbers or addresses.</summary>
public static class SupportAuditEvents
{
    public const string ConcernSubmitted = "Support.ConcernSubmitted";
    public const string ConcernReplied = "Support.ConcernReplied";
    public const string ConcernClosed = "Support.ConcernClosed";
    public const string FwmsTtpRequested = "Support.FwmsTtpRequested";
    public const string DeliverySent = "Support.DeliverySent";
    public const string DeliveryFailed = "Support.DeliveryFailed";
    public const string DeliveryUnconfirmed = "Support.DeliveryUnconfirmed";
}
