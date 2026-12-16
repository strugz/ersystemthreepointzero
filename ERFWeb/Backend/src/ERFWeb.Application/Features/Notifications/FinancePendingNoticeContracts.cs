namespace ERFWeb.Application.Features.Notifications;

/// <summary>What the Finance summary would cover now, shown before the System Administrator sends it.</summary>
/// <param name="Reports">Fully approved reports whose Finance status is still Pending (no receipts received).</param>
/// <param name="FinanceUsers">Active accounts with an active Finance role.</param>
/// <param name="WithMobile">Of those, how many have a mobile number on file.</param>
/// <param name="WithEmail">Of those, how many have an email address on file.</param>
public sealed record FinancePendingNoticePreviewDto(
    int Reports,
    int FinanceUsers,
    int WithMobile,
    int WithEmail,
    bool SmsConfigured,
    bool EmailConfigured);

public enum FinanceNoticeChannelOutcome
{
    Sent,
    Failed,

    /// <summary>No answer from the gateway; it may have gone out.</summary>
    Unconfirmed,
    NotConfigured,
    NoRecipients,
    NothingToSend,
}

public sealed record FinancePendingNoticeResultDto(
    int Reports,
    FinanceNoticeChannelOutcome Sms,
    FinanceNoticeChannelOutcome Email);

/// <summary>
/// One SMS and one email to every Finance user listing the fully approved reports still waiting for their
/// receipts. Sent by hand from the Rules page; each press sends again, so the page confirms first.
/// </summary>
public interface IFinancePendingNoticeService
{
    Task<FinancePendingNoticePreviewDto> PreviewAsync(CancellationToken ct = default);

    Task<FinancePendingNoticeResultDto> SendAsync(CancellationToken ct = default);
}

public static class FinanceNoticeAuditEvents
{
    /// <summary>The summary was sent; the detail holds the counts and outcomes only.</summary>
    public const string PendingSummarySent = "Finance.PendingSummarySent";
}
