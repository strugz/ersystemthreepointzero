using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Approvals;
using ERFWeb.Application.Features.Notifications;
using ERFWeb.Application.Features.Verification;
using ERFWeb.Domain.Notifications;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ERFWeb.Infrastructure.Notifications;

/// <summary>
/// Adds email to the SMS notifier, so the employee hears at every stop (spec 7). Filing, re-filing,
/// each approval, full approval, a return and a rejection email the employee and the report's Level 1
/// and Level 2 signatories, with the R47 PDF as it stands after the event attached. Other workflow
/// events (override, line adjustments, Finance steps) are only logged and texted as before. Events
/// addressed to their recipients (verification steps, Finance on full approval) email those recipients only, R47 attached.
/// <para>
/// Runs after the workflow has committed and never throws: an email problem is logged, never a failed
/// action. Keys follow the SMS keys (report, approval cycle, step), so each event emails once.
/// </para>
/// <para>
/// With <c>Smtp:AppUrl</c> set, each email carries the report's <c>/open/{id}</c> link (<see cref="ReportLinkRules"/>).
/// </para>
/// </summary>
public sealed class EmailApprovalNotifier(
    SmsApprovalNotifier inner,
    IReportEmailService email,
    IOptions<SmtpOptions> smtp,
    ILogger<EmailApprovalNotifier> logger) : IApprovalNotifier
{
    public const string FiledKind = "ReportFiled";

    public async Task NotifyReportFiledAsync(ReportFiledNotification notification, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        await inner.NotifyReportFiledAsync(notification, ct);
        await SendAsync(notification.ReportId, ComposeFiled(notification, LinkFor(notification.ReportId)), $"filed:{notification.ReportId:N}:{notification.Cycle}");
    }

    public async Task NotifyWorkflowEventAsync(WorkflowEventNotification notification, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        await inner.NotifyWorkflowEventAsync(notification, ct);

        var link = LinkFor(notification.ReportId);
        if (ComposeWorkflowEmail(notification, link) is { } composed)
        {
            await SendAsync(notification.ReportId, composed.Content, composed.Key);
        }
        else if (ComposeAddressedEmail(notification, link) is { } addressed)
        {
            await SendAsync(notification.ReportId, addressed, notification.DeliveryKey!, notification.RecipientUserIds);
        }
    }

    /// <summary>
    /// The email for an event addressed to its recipients (a verification step), or null for other
    /// events. One email to all of them. Public for tests.
    /// </summary>
    public static ReportEmailContent? ComposeAddressedEmail(WorkflowEventNotification n, string? reportUrl = null)
    {
        ArgumentNullException.ThrowIfNull(n);
        if (string.IsNullOrWhiteSpace(n.DeliveryKey) || n.RecipientUserIds.Count == 0)
        {
            return null;
        }

        var reference = n.ReferenceNo ?? "An expense report";
        var subject = n.Kind switch
        {
            ApprovalAuditEvents.FullyApproved => $"{reference} fully approved - for Finance",
            ApprovalAuditEvents.VisminCopy => $"{reference} fully approved - VISMIN copy",
            VerificationAuditEvents.Requested => $"{reference} - a line was sent for verification",
            VerificationAuditEvents.Found => $"{reference} - verification finding recorded",
            VerificationAuditEvents.QueryRaised => $"{reference} - your decision is needed on a verification query",
            VerificationAuditEvents.QueryDecided => $"{reference} - verification query decided",
            _ => $"{reference} - update",
        };
        // The VISMIN copy is for people who may not open the report in ERFWeb: the attached R47 is the copy.
        var text = $"{reference} of {n.EmployeeName}: {n.Summary.Trim()}";
        return new ReportEmailContent(n.Kind, subject, n.Kind == ApprovalAuditEvents.VisminCopy ? CopyBody(text) : Body(text, reportUrl));
    }

    /// <summary>The email for a filing or re-filing. Public for tests.</summary>
    public static ReportEmailContent ComposeFiled(ReportFiledNotification n, string? reportUrl = null)
    {
        ArgumentNullException.ThrowIfNull(n);
        var reference = n.ReferenceNo ?? "An expense report";
        var action = n.IsRefile ? "re-filed" : "filed";
        return new ReportEmailContent(
            FiledKind,
            $"{reference} {action} by {n.EmployeeName} - for approval",
            Body($"{reference} was {action} by {n.EmployeeName} and is waiting for {n.ApproverName}'s approval.", reportUrl));
    }

    /// <summary>The email for an approval decision, or null for events that do not email. Public for tests.</summary>
    public static (ReportEmailContent Content, string Key)? ComposeWorkflowEmail(WorkflowEventNotification n, string? reportUrl = null)
    {
        ArgumentNullException.ThrowIfNull(n);
        if (n.Cycle is not { } cycle || n.StepOrder is not { } step)
        {
            return null;
        }

        var reference = n.ReferenceNo ?? "An expense report";
        var actor = string.IsNullOrWhiteSpace(n.ActorName) ? "the approver" : n.ActorName;
        var note = string.IsNullOrWhiteSpace(n.Note) ? null : $"\n\nRemarks: {n.Note.Trim()}";
        (string Subject, string Text)? mail = n.Kind switch
        {
            ApprovalAuditEvents.Approved => ($"{reference} approved by {actor}", string.IsNullOrWhiteSpace(n.NextApproverName)
                ? $"{reference} of {n.EmployeeName} was approved by {actor} and is waiting for the next approval."
                : $"{reference} of {n.EmployeeName} was approved by {actor} and is now waiting for {n.NextApproverName}'s approval."),
            ApprovalAuditEvents.FullyApproved => ($"{reference} fully approved",
                $"{reference} of {n.EmployeeName} was fully approved by {actor}. Please submit the original receipts to Finance."),
            ApprovalAuditEvents.Returned => ($"{reference} returned by {actor}",
                $"{reference} of {n.EmployeeName} was returned by {actor}. Please update and re-file it.{note}"),
            ApprovalAuditEvents.Rejected => ($"{reference} rejected by {actor}",
                $"{reference} of {n.EmployeeName} was rejected by {actor}. A rejected report cannot be re-filed.{note}"),
            _ => null,
        };

        return mail is { } m
            ? (new ReportEmailContent(n.Kind, m.Subject, Body(m.Text, reportUrl)), $"{n.Kind}:{n.ReportId:N}:{cycle}:{step}")
            : null;
    }

    private static string Body(string text, string? reportUrl)
    {
        var open = reportUrl is null ? "Sign in to ERFWeb to view the report." : $"Open the report in ERFWeb:\n{reportUrl}";
        return $"Good day,\n\n{text}\n\nThe Expense Report (R47) PDF is attached. {open}\n\nThis is an automated message; please do not reply.";
    }

    private static string CopyBody(string text) =>
        $"Good day,\n\n{text}\n\nThe Expense Report (R47) PDF is attached for your copy.\n\nThis is an automated message; please do not reply.";

    private string? LinkFor(Guid reportId) => ReportLinkRules.OpenUrl(smtp.Value.AppUrl, reportId);

    /// <param name="userIds">The people to email; null for the report's claimant and signatories.</param>
    private async Task SendAsync(Guid reportId, ReportEmailContent content, string key, IReadOnlyList<long>? userIds = null)
    {
        try
        {
            var result = userIds is null
                ? await email.SendAboutReportAsync(reportId, content, key, CancellationToken.None)
                : await email.SendToUsersAboutReportAsync(reportId, userIds, content, key, CancellationToken.None);
            if (result.Outcome == EmailSendOutcome.Sent)
            {
                logger.LogInformation("{Kind} email for report {ReportId} sent to {RecipientCount} address(es).", content.Kind, reportId, result.RecipientCount);
            }
            else
            {
                logger.LogWarning("{Kind} email for report {ReportId} not sent: {Outcome}.", content.Kind, reportId, result.Outcome);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Kind} email for report {ReportId} failed.", content.Kind, reportId);
        }
    }
}
