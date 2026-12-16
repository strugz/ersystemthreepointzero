using System.Text.Json;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Notifications;
using ERFWeb.Domain;
using ERFWeb.Domain.Notifications;
using ERFWeb.Infrastructure.Expenses;
using ERFWeb.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ERFWeb.Infrastructure.Notifications;

/// <summary>
/// The Finance summary of fully approved reports still waiting for their receipts (<see cref="FinancePendingSummary"/>).
/// Talks to the gateways directly, like the SLA reminders: one SMS to every Finance number and one email to every
/// Finance address. Only counts and outcomes go to the log and <c>workflow_audit</c>.
/// </summary>
public sealed class FinancePendingNoticeService(
    ErfDbContext db,
    ICurrentUser user,
    IOptions<ReferenceNumberOptions> calendar,
    IOptions<SmtpOptions> smtp,
    ISmsGateway smsGateway,
    IEmailGateway emailGateway,
    IWorkflowAuditWriter audit,
    ILogger<FinancePendingNoticeService> logger) : IFinancePendingNoticeService
{
    public async Task<FinancePendingNoticePreviewDto> PreviewAsync(CancellationToken ct = default)
    {
        var reports = await PendingReports().CountAsync(ct);
        var finance = await FinanceContactsAsync(ct);
        return new FinancePendingNoticePreviewDto(
            reports,
            finance.Count,
            finance.Count(c => SmsRules.RecipientNumbers(c.MobileNo).Count > 0),
            finance.Count(c => EmailRules.RecipientAddress(c.Email) is not null),
            smsGateway.IsConfigured,
            emailGateway.IsConfigured);
    }

    public async Task<FinancePendingNoticeResultDto> SendAsync(CancellationToken ct = default)
    {
        var offset = TimeSpan.FromHours(calendar.Value.UtcOffsetHours);
        var rows = await (
            from r in PendingReports()
            join u in db.Users.AsNoTracking() on r.EmployeeUserId equals u.Id
            orderby r.ApprovedAt, r.ReferenceNo
            select new { r.Id, r.ReferenceNo, u.FullName, r.ApprovedAt })
            .ToListAsync(ct);
        if (rows.Count == 0)
        {
            return new FinancePendingNoticeResultDto(0, FinanceNoticeChannelOutcome.NothingToSend, FinanceNoticeChannelOutcome.NothingToSend);
        }

        var items = rows.Select(r => new FinancePendingItem(
            r.ReferenceNo ?? "(no reference)",
            r.FullName,
            r.ApprovedAt is { } at ? DateOnly.FromDateTime(at.ToOffset(offset).DateTime) : null,
            ReportLinkRules.OpenUrl(smtp.Value.AppUrl, r.Id))).ToList();
        var finance = await FinanceContactsAsync(ct);

        var sms = await SendSmsAsync(finance.SelectMany(c => SmsRules.RecipientNumbers(c.MobileNo)).Distinct().ToList(), FinancePendingSummary.Sms(items));
        var email = await SendEmailAsync(
            EmailRules.DistinctAddresses(finance.Select(c => c.Email)),
            FinancePendingSummary.EmailSubject(items.Count),
            FinancePendingSummary.EmailBody(items));

        await audit.WriteAsync(new WorkflowAuditEntry(FinanceNoticeAuditEvents.PendingSummarySent, null, user.UserId,
            JsonSerializer.Serialize(new { reports = items.Count, financeUsers = finance.Count, sms = sms.ToString(), email = email.ToString() })), ct);
        logger.LogInformation("Finance pending summary of {ReportCount} report(s): SMS {Sms}, email {Email}.", items.Count, sms, email);
        return new FinancePendingNoticeResultDto(items.Count, sms, email);
    }

    private IQueryable<ExpenseReport> PendingReports() =>
        db.ExpenseReports.AsNoTracking().Where(r => r.Status == ReportStatus.Approved
            && db.FinanceTrackings.Any(f => f.ReportId == r.Id && f.Status == FinanceStatus.Pending));

    private Task<List<Contact>> FinanceContactsAsync(CancellationToken ct) =>
        db.Users.AsNoTracking()
            .Where(u => u.IsActive && db.UserRoleGrants.Any(g => g.UserId == u.Id && g.Role == UserRole.Finance && g.Status == RoleGrantStatus.Active))
            .OrderBy(u => u.Id)
            .Select(u => new Contact(u.Email, u.MobileNo))
            .ToListAsync(ct);

    private async Task<FinanceNoticeChannelOutcome> SendSmsAsync(IReadOnlyList<string> numbers, string message)
    {
        if (!smsGateway.IsConfigured)
        {
            return FinanceNoticeChannelOutcome.NotConfigured;
        }

        if (numbers.Count == 0)
        {
            return FinanceNoticeChannelOutcome.NoRecipients;
        }

        try
        {
            var result = await smsGateway.SendAsync(new SmsGatewayMessage(user.FullName, numbers, message), CancellationToken.None);
            return Outcome(result.Status == SmsGatewayStatus.Accepted, result.Status == SmsGatewayStatus.Rejected);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Finance pending summary SMS failed unexpectedly.");
            return FinanceNoticeChannelOutcome.Unconfirmed;
        }
    }

    private async Task<FinanceNoticeChannelOutcome> SendEmailAsync(IReadOnlyList<string> addresses, string subject, string body)
    {
        if (!emailGateway.IsConfigured)
        {
            return FinanceNoticeChannelOutcome.NotConfigured;
        }

        if (addresses.Count == 0)
        {
            return FinanceNoticeChannelOutcome.NoRecipients;
        }

        try
        {
            var result = await emailGateway.SendAsync(new EmailMessage(addresses, subject, body, []), CancellationToken.None);
            return Outcome(result.Status == EmailGatewayStatus.Accepted, result.Status == EmailGatewayStatus.Rejected);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Finance pending summary email failed unexpectedly.");
            return FinanceNoticeChannelOutcome.Unconfirmed;
        }
    }

    private static FinanceNoticeChannelOutcome Outcome(bool accepted, bool rejected) =>
        accepted ? FinanceNoticeChannelOutcome.Sent : rejected ? FinanceNoticeChannelOutcome.Failed : FinanceNoticeChannelOutcome.Unconfirmed;

    private sealed record Contact(string? Email, string? MobileNo);
}
