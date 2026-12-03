using ERFWeb.Domain.Notifications;

namespace ERFWeb.Domain.Support;

/// <summary>One Contact IMS message: the SMS (within <see cref="SmsRules.MaxMessageLength"/>) and the email.</summary>
public sealed record SupportMessage(string Sms, string EmailSubject, string EmailBody);

/// <summary>The details a new-concern message names.</summary>
public sealed record ConcernFacts(
    string ReferenceNo,
    ConcernCategory Category,
    string Subject,
    string Message,
    string SenderName,
    string? ReportReferenceNo,
    string? Page,
    string? AppVersion,
    int ScreenshotCount = 0);

/// <summary>
/// The texts of Contact IMS messages. The SMS is a short notice (long subjects, replies and names are cut to
/// fit); the email carries the full text and, when <c>Smtp:AppUrl</c> is set, a link to the concern.
/// </summary>
public static class SupportConcernTexts
{
    public const string ConcernsPath = "concerns";

    private const string Footer = "This is an automated message from ERS. Please answer through ERS so the reply is recorded.";

    /// <summary>The concern's page in the SPA, or null when no usable address is set.</summary>
    public static string? ConcernUrl(string? appUrl, long concernId) =>
        concernId <= 0 || ReportLinkRules.AppRoot(appUrl) is not { } root ? null : $"{root}/{ConcernsPath}?id={concernId}";

    /// <summary>To the recipients: a new concern.</summary>
    public static SupportMessage NewConcern(ConcernFacts facts, string? link)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var label = SupportConcernRules.CategoryLabel(facts.Category);
        var shots = facts.ScreenshotCount switch
        {
            <= 0 => string.Empty,
            1 => " (1 screenshot by email)",
            var n => $" ({n} screenshots by email)",
        };
        var sms = FitTail($"ERS concern {facts.ReferenceNo} ({label}) from {Short(facts.SenderName, 60)}: ", facts.Subject, $"{shots} Open ERS > Concerns.");

        var lines = new List<string>
        {
            "Good day,",
            string.Empty,
            $"{facts.SenderName} sent a concern through ERS.",
            string.Empty,
            $"Reference: {facts.ReferenceNo}",
            $"Category: {label}",
            $"Subject: {facts.Subject}",
        };
        if (facts.ReportReferenceNo is { Length: > 0 } report) lines.Add($"Report: {report}");
        if (facts.Page is { Length: > 0 } page) lines.Add($"Page: {page}");
        if (facts.AppVersion is { Length: > 0 } version) lines.Add($"ERS version: {version}");
        if (facts.ScreenshotCount > 0) lines.Add($"Screenshots: {facts.ScreenshotCount} attached (not kept in ERS; save them if needed).");
        lines.Add(string.Empty);
        lines.Add("Message:");
        lines.Add(facts.Message);
        lines.Add(string.Empty);
        lines.Add(link is null ? "Sign in to ERS and open Concerns to reply." : $"Open the concern in ERS to reply:\n{link}");
        lines.Add(string.Empty);
        lines.Add(Footer);

        return new SupportMessage(sms, $"ERS concern {facts.ReferenceNo}: {facts.Subject}", string.Join('\n', lines));
    }

    /// <summary>To the sender: IMS received the concern.</summary>
    public static SupportMessage Received(string referenceNo, string subject, string? link)
    {
        var sms = $"ERS: IMS received your concern {referenceNo}. We will get back to you; replies appear in ERS under Help > Concerns.";
        var body = string.Join('\n',
            "Good day,",
            string.Empty,
            $"IMS received your concern {referenceNo} ({subject}). We will get back to you as soon as we can.",
            string.Empty,
            link is null ? "Replies appear in ERS under Help > Concerns." : $"Follow it in ERS:\n{link}",
            string.Empty,
            Footer);
        return new SupportMessage(sms, $"ERS concern {referenceNo} received", body);
    }

    /// <summary>
    /// A reply in the thread: from IMS to the sender, or from the sender to the recipients
    /// (<paramref name="fromSender"/>). <paramref name="closed"/> when it was written while closing the concern.
    /// </summary>
    public static SupportMessage Reply(string referenceNo, string authorName, string reply, bool fromSender, bool closed, string? link)
    {
        var head = fromSender
            ? $"ERS concern {referenceNo}: {Short(authorName, 60)} replied: "
            : closed ? $"ERS: IMS closed your concern {referenceNo}: " : $"ERS reply to {referenceNo} from {Short(authorName, 60)}: ";
        var sms = FitTail(head, reply, string.Empty);

        var intro = fromSender
            ? $"{authorName} replied to concern {referenceNo}:"
            : closed ? $"{authorName} of IMS closed your concern {referenceNo} with this note:" : $"{authorName} of IMS replied to your concern {referenceNo}:";
        var action = fromSender
            ? (link is null ? "Sign in to ERS and open Concerns to answer." : $"Open the concern in ERS to answer:\n{link}")
            : closed ? "If you still need help, send a new concern from the Help page."
            : (link is null ? "Sign in to ERS and open Help > Concerns to answer." : $"Answer in ERS:\n{link}");
        var subject = fromSender ? $"ERS concern {referenceNo}: new reply" : closed ? $"ERS concern {referenceNo} closed" : $"ERS concern {referenceNo}: IMS replied";

        return new SupportMessage(sms, subject, string.Join('\n', "Good day,", string.Empty, intro, string.Empty, reply, string.Empty, action, string.Empty, Footer));
    }

    /// <summary>To the sender: IMS closed the concern without a note.</summary>
    public static SupportMessage Closed(string referenceNo, string closerName)
    {
        var sms = $"ERS: your concern {referenceNo} was closed by {Short(closerName, 60)} of IMS. If you still need help, send a new concern from the Help page.";
        var body = string.Join('\n',
            "Good day,",
            string.Empty,
            $"{closerName} of IMS closed your concern {referenceNo}.",
            string.Empty,
            "If you still need help, send a new concern from the Help page.",
            string.Empty,
            Footer);
        return new SupportMessage(sms, $"ERS concern {referenceNo} closed", body);
    }

    private static string Short(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";

    /// <summary><paramref name="head"/> + <paramref name="tail"/> + <paramref name="end"/>, the tail cut so the whole fits one SMS.</summary>
    private static string FitTail(string head, string tail, string end)
    {
        var text = tail.ReplaceLineEndings(" ").Trim();
        var room = SmsRules.MaxMessageLength - head.Length - end.Length;
        if (text.Length > room)
        {
            text = room > 1 ? text[..(room - 1)] + "…" : string.Empty;
        }

        return head + text + end;
    }
}
