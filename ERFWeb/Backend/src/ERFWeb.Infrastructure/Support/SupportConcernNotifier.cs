using System.Globalization;
using System.Text.Json;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Notifications;
using ERFWeb.Application.Features.Support;
using ERFWeb.Domain.Notifications;
using ERFWeb.Domain.Support;
using ERFWeb.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ERFWeb.Infrastructure.Support;

/// <summary>One Contact IMS message to send: who gets it by SMS and by email, the text, and the email's attachments (screenshots).</summary>
public sealed record SupportNotice(
    long ConcernId,
    string EventKey,
    string Audience,
    IReadOnlyList<long> SmsUserIds,
    IReadOnlyList<long> EmailUserIds,
    SupportMessage Message,
    IReadOnlyList<EmailAttachment>? Attachments = null);

/// <summary>
/// Sends Contact IMS messages through the SMS and SMTP gateways, as the SLA reminders do (there is no report
/// to send about). Each (concern, event, channel, audience) is claimed once in <c>support_concern_deliveries</c>,
/// so a retried request never sends twice. Runs after the concern is committed and never throws: a gateway
/// that is down or not set up leaves the concern on the Concerns page. Logs and audit hold counts only.
/// </summary>
public sealed class SupportConcernNotifier(
    ErfDbContext db,
    IClock clock,
    ISmsGateway smsGateway,
    IEmailGateway emailGateway,
    IWorkflowAuditWriter audit,
    ILogger<SupportConcernNotifier> logger)
{
    public const string RecipientsAudience = "Recipients";
    public const string SenderAudience = "Sender";
    public const string SmsChannel = "SMS";
    public const string EmailChannel = "Email";

    private const string Sending = "Sending";
    private const string Sent = "Sent";
    private const string Failed = "Failed";
    private const string Unconfirmed = "Unconfirmed";
    private const string Skipped = "Skipped";

    /// <summary>Shown as the SMS sender, as on the SLA reminders.</summary>
    private const string SmsSender = "ERFWeb";

    public async Task DeliverAsync(SupportNotice notice)
    {
        ArgumentNullException.ThrowIfNull(notice);
        try
        {
            if (notice.SmsUserIds.Count > 0)
            {
                await DeliverChannelAsync(notice, SmsChannel, notice.SmsUserIds);
            }

            if (notice.EmailUserIds.Count > 0)
            {
                await DeliverChannelAsync(notice, EmailChannel, notice.EmailUserIds);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Contact IMS {EventKey} for concern {ConcernId} could not be sent.", notice.EventKey, notice.ConcernId);
        }
    }

    private async Task DeliverChannelAsync(SupportNotice notice, string channel, IReadOnlyList<long> userIds)
    {
        var isSms = channel == SmsChannel;
        if (isSms ? !smsGateway.IsConfigured : !emailGateway.IsConfigured)
        {
            return;
        }

        var contacts = await db.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id) && u.IsActive)
            .Select(u => new { u.Email, u.MobileNo })
            .ToListAsync(CancellationToken.None);
        var to = isSms
            ? contacts.SelectMany(u => SmsRules.RecipientNumbers(u.MobileNo)).Distinct().ToList()
            : EmailRules.DistinctAddresses(contacts.Select(u => u.Email));

        var deliveryId = await ClaimAsync(notice, channel, to.Count);
        if (deliveryId is null || to.Count == 0)
        {
            return;
        }

        string status;
        string? failureCode = null;
        try
        {
            if (isSms)
            {
                var result = await smsGateway.SendAsync(new SmsGatewayMessage(SmsSender, to, notice.Message.Sms), CancellationToken.None);
                status = Status(result.Status == SmsGatewayStatus.Accepted, result.Status == SmsGatewayStatus.Rejected);
                failureCode = result.HttpStatus?.ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                var result = await emailGateway.SendAsync(
                    new EmailMessage(to, notice.Message.EmailSubject, notice.Message.EmailBody, notice.Attachments ?? []), CancellationToken.None);
                status = Status(result.Status == EmailGatewayStatus.Accepted, result.Status == EmailGatewayStatus.Rejected);
                failureCode = result.SmtpStatusCode?.ToString(CultureInfo.InvariantCulture);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Channel} for concern {ConcernId} failed unexpectedly.", channel, notice.ConcernId);
            status = Unconfirmed;
        }

        var now = clock.UtcNow;
        var code = status == Sent ? null : failureCode;
        await db.SupportConcernDeliveries
            .Where(x => x.Id == deliveryId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, status)
                .SetProperty(x => x.SentAt, now)
                .SetProperty(x => x.FailureCode, code), CancellationToken.None);

        var auditEvent = status switch
        {
            Sent => SupportAuditEvents.DeliverySent,
            Failed => SupportAuditEvents.DeliveryFailed,
            _ => SupportAuditEvents.DeliveryUnconfirmed,
        };
        await audit.WriteAsync(
            new WorkflowAuditEntry(
                auditEvent,
                null,
                null,
                JsonSerializer.Serialize(new
                {
                    concernId = notice.ConcernId,
                    deliveryId,
                    eventKey = notice.EventKey,
                    channel,
                    audience = notice.Audience,
                    recipientCount = to.Count,
                    attachmentCount = isSms ? 0 : notice.Attachments?.Count ?? 0,
                })),
            CancellationToken.None);

        logger.LogInformation("{Channel} for concern {ConcernId} ({EventKey}, {Audience}) to {RecipientCount} recipient(s): {Status}.",
            channel, notice.ConcernId, notice.EventKey, notice.Audience, to.Count, status);
    }

    /// <summary>The row id when this request may send; null when it was already sent.</summary>
    private async Task<long?> ClaimAsync(SupportNotice notice, string channel, int recipientCount)
    {
        var row = new SupportConcernDelivery
        {
            ConcernId = notice.ConcernId,
            EventKey = notice.EventKey,
            Channel = channel,
            Audience = notice.Audience,
            Status = recipientCount == 0 ? Skipped : Sending,
            RecipientCount = recipientCount,
            FailureCode = recipientCount == 0 ? "NoContact" : null,
            SentAt = clock.UtcNow,
        };
        db.SupportConcernDeliveries.Add(row);
        try
        {
            await db.SaveChangesAsync(CancellationToken.None);
            return row.Id;
        }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
        {
            db.Entry(row).State = EntityState.Detached;
            return null;
        }
    }

    private static string Status(bool accepted, bool rejected) => accepted ? Sent : rejected ? Failed : Unconfirmed;
}
