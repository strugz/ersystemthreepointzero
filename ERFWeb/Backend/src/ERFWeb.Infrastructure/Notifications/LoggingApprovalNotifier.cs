using ERFWeb.Application.Common;
using Microsoft.Extensions.Logging;

namespace ERFWeb.Infrastructure.Notifications;

/// <summary>
/// Phase 2 notifier: records the "please approve" event in the application log. The
/// SMTP/SMS senders that deliver the same message arrive with Phase 4 (email) and reuse
/// this seam, so the filing workflow does not change when delivery is switched on.
/// Logs ids, kinds and counts only: never names or the summary text, which names the people who acted.
/// </summary>
public sealed class LoggingApprovalNotifier(ILogger<LoggingApprovalNotifier> logger) : IApprovalNotifier
{
    public Task NotifyReportFiledAsync(ReportFiledNotification n, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(n);
        logger.LogInformation(
            "Report {ReportId} ({ReferenceNo}) {Action}; awaiting approver user {ApproverId} (cycle {Cycle}). Email on file: {HasEmail}, mobile on file: {HasMobile}.",
            n.ReportId, n.ReferenceNo ?? "no ref", n.IsRefile ? "re-filed" : "filed", n.ApproverUserId,
            n.Cycle, !string.IsNullOrWhiteSpace(n.ApproverEmail), !string.IsNullOrWhiteSpace(n.ApproverMobileNo));
        return Task.CompletedTask;
    }

    public Task NotifyWorkflowEventAsync(WorkflowEventNotification n, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(n);
        logger.LogInformation(
            "Report {ReportId} ({ReferenceNo}): {Kind}. {RecipientCount} recipient(s) to notify.",
            n.ReportId, n.ReferenceNo ?? "no ref", n.Kind, n.RecipientUserIds.Count);
        return Task.CompletedTask;
    }
}
