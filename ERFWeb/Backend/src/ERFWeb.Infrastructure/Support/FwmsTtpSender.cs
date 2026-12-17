using System.Globalization;
using System.Text.Json;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Support;
using ERFWeb.Domain.Support;
using ERFWeb.Infrastructure.Expenses;
using ERFWeb.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ERFWeb.Infrastructure.Support;

/// <summary>
/// Sends a closed concern to FWMS, which records it as an IMS Internal Support TTP. The send is the
/// <c>support_concern_deliveries</c> row (closed, FWMS, Recipients), claimed once like the SMS and email; a failed
/// send is retried hourly for three days by the API's <c>FwmsTtpRetryJob</c> (Domain <see cref="FwmsTtpRules"/>).
/// Runs after the close is committed and never throws. Only the subject, message, close note, CRM IDs and times
/// go to FWMS: no screenshots, replies, numbers or addresses. Logs and audit hold ids and HTTP status only.
/// </summary>
public sealed class FwmsTtpSender(
    ErfDbContext db,
    IClock clock,
    FwmsTtpClient client,
    IWorkflowAuditWriter audit,
    IOptions<ReferenceNumberOptions> calendar,
    ILogger<FwmsTtpSender> logger)
{
    public const string Channel = "FWMS";
    private const string EventKey = "closed";
    private const string Sending = "Sending";
    private const string Sent = "Sent";
    private const string Failed = "Failed";
    private const string Skipped = "Skipped";

    public bool IsConfigured => client.IsConfigured;

    /// <summary>Called by <c>CloseAsync</c> once the close is saved.</summary>
    public async Task SendAfterCloseAsync(long concernId)
    {
        if (!client.IsConfigured)
        {
            return;
        }

        try
        {
            var payload = await BuildAsync(concernId, CancellationToken.None);
            var row = new SupportConcernDelivery
            {
                ConcernId = concernId,
                EventKey = EventKey,
                Channel = Channel,
                Audience = SupportConcernNotifier.RecipientsAudience,
                Status = payload is null ? Skipped : Sending,
                RecipientCount = payload is null ? 0 : 1,
                FailureCode = payload is null ? FwmsTtpRules.NoCrmEmployeeId : null,
                SentAt = clock.UtcNow,
            };
            db.SupportConcernDeliveries.Add(row);
            try
            {
                await db.SaveChangesAsync(CancellationToken.None);
            }
            catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
            {
                db.Entry(row).State = EntityState.Detached;
                return;
            }

            if (payload is null)
            {
                logger.LogInformation("FWMS TTP for concern {ConcernId} skipped: the closer or the sender has no CRM employee ID.", concernId);
                return;
            }

            await SendAndRecordAsync(row.Id, concernId, payload, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "FWMS TTP for concern {ConcernId} could not be sent.", concernId);
        }
    }

    /// <summary>
    /// Record in FWMS: sends a closed concern now, whatever happened before (also after 400/422, since a person fixed
    /// the cause first). Reuses the concern's FWMS row or makes one. Null when the closer or the sender has no CRM link.
    /// </summary>
    public async Task<FwmsTtpResult?> SendNowAsync(long concernId, CancellationToken ct)
    {
        var payload = await BuildAsync(concernId, ct);
        var now = clock.UtcNow;
        var existing = await db.SupportConcernDeliveries.AsNoTracking()
            .Where(x => x.ConcernId == concernId && x.EventKey == EventKey && x.Channel == Channel && x.Audience == SupportConcernNotifier.RecipientsAudience)
            .Select(x => (long?)x.Id)
            .FirstOrDefaultAsync(ct);

        long deliveryId;
        if (existing is { } id)
        {
            // A send still in flight (another press, the hourly job) keeps its row; a stale Sending is taken over.
            var busySince = now - TimeSpan.FromMinutes(2);
            var claimed = await db.SupportConcernDeliveries
                .Where(x => x.Id == id && (x.Status != Sending || x.SentAt == null || x.SentAt < busySince))
                .ExecuteUpdateAsync(x => x
                    .SetProperty(r => r.Status, payload is null ? Skipped : Sending)
                    .SetProperty(r => r.RecipientCount, payload is null ? 0 : 1)
                    .SetProperty(r => r.FailureCode, payload is null ? FwmsTtpRules.NoCrmEmployeeId : null)
                    .SetProperty(r => r.SentAt, now), ct);
            if (claimed == 0)
            {
                throw new ConflictException("This concern is being sent to FWMS right now. Try again in a minute.");
            }

            deliveryId = id;
        }
        else
        {
            var row = new SupportConcernDelivery
            {
                ConcernId = concernId,
                EventKey = EventKey,
                Channel = Channel,
                Audience = SupportConcernNotifier.RecipientsAudience,
                Status = payload is null ? Skipped : Sending,
                RecipientCount = payload is null ? 0 : 1,
                FailureCode = payload is null ? FwmsTtpRules.NoCrmEmployeeId : null,
                SentAt = now,
            };
            db.SupportConcernDeliveries.Add(row);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
            {
                db.Entry(row).State = EntityState.Detached;
                throw new ConflictException("This concern is being sent to FWMS right now. Try again in a minute.");
            }

            deliveryId = row.Id;
        }

        return payload is null ? null : await SendAndRecordAsync(deliveryId, concernId, payload, ct);
    }

    /// <summary>Sends again every failed FWMS call that is due (<see cref="FwmsTtpRules"/>); returns how many were tried.</summary>
    public async Task<int> RetryDueAsync(CancellationToken ct)
    {
        if (!client.IsConfigured)
        {
            return 0;
        }

        var now = clock.UtcNow;
        var since = now - FwmsTtpRules.RetryWindow;
        var candidates = await (
                from d in db.SupportConcernDeliveries.AsNoTracking()
                join c in db.SupportConcerns.AsNoTracking() on d.ConcernId equals c.Id
                where d.Channel == Channel && (d.Status == Failed || d.Status == Sending)
                    && c.ClosedAt != null && c.ClosedAt >= since
                select new { d.Id, d.ConcernId, d.Status, d.SentAt, d.FailureCode, ClosedAt = c.ClosedAt!.Value })
            .ToListAsync(ct);

        var tried = 0;
        foreach (var d in candidates.Where(d => FwmsTtpRules.ShouldRetry(d.FailureCode) && FwmsTtpRules.RetryDue(d.ClosedAt, d.SentAt, now)))
        {
            ct.ThrowIfCancellationRequested();
            // Claim the try: only one run sends it, even if a close request or another run got there first.
            var claimed = await db.SupportConcernDeliveries
                .Where(x => x.Id == d.Id && x.Status == d.Status && x.SentAt == d.SentAt)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, Sending).SetProperty(x => x.SentAt, clock.UtcNow), ct);
            if (claimed == 0)
            {
                continue;
            }

            var payload = await BuildAsync(d.ConcernId, ct);
            if (payload is null)
            {
                await db.SupportConcernDeliveries.Where(x => x.Id == d.Id).ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Status, Skipped)
                    .SetProperty(x => x.RecipientCount, 0)
                    .SetProperty(x => x.FailureCode, FwmsTtpRules.NoCrmEmployeeId), ct);
                continue;
            }

            await SendAndRecordAsync(d.Id, d.ConcernId, payload, ct);
            tried++;
        }

        return tried;
    }

    private async Task<FwmsTtpPayload?> BuildAsync(long concernId, CancellationToken ct)
    {
        var c = await db.SupportConcerns.AsNoTracking()
            .Where(x => x.Id == concernId && x.ClosedAt != null)
            .Select(x => new
            {
                x.Id,
                x.Category,
                x.Subject,
                x.Message,
                x.CreatedAt,
                ClosedAt = x.ClosedAt!.Value,
                x.ClosedByUserId,
                SenderCrmId = db.Users.Where(u => u.Id == x.UserId).Select(u => u.CrmEmployeeId).FirstOrDefault(),
                CloserCrmId = db.Users.Where(u => u.Id == x.ClosedByUserId).Select(u => u.CrmEmployeeId).FirstOrDefault(),
                // CloseAsync saves the closing note as the closer's reply stamped with the close time.
                CloseNote = db.SupportConcernReplies
                    .Where(r => r.ConcernId == x.Id && r.UserId == x.ClosedByUserId && r.CreatedAt == x.ClosedAt)
                    .Select(r => r.Message)
                    .FirstOrDefault(),
            })
            .FirstOrDefaultAsync(ct);
        if (c is null)
        {
            return null;
        }

        var offset = TimeSpan.FromHours(calendar.Value.UtcOffsetHours);
        var reference = SupportConcernRules.ReferenceNo(c.Id, c.CreatedAt.ToOffset(offset).Year);
        return FwmsTtpRules.Build(reference, c.CloserCrmId, c.SenderCrmId, c.Category, c.Subject, c.Message, c.CloseNote, c.CreatedAt, c.ClosedAt, offset);
    }

    private async Task<FwmsTtpResult> SendAndRecordAsync(long deliveryId, long concernId, FwmsTtpPayload payload, CancellationToken ct)
    {
        var result = await client.SendAsync(payload, ct);
        var status = result.Recorded ? Sent : Failed;
        var code = result.Recorded
            ? null
            : result.HttpStatus?.ToString(CultureInfo.InvariantCulture) ?? FwmsTtpRules.NoAnswer;
        var now = clock.UtcNow;
        await db.SupportConcernDeliveries.Where(x => x.Id == deliveryId).ExecuteUpdateAsync(s => s
            .SetProperty(x => x.Status, status)
            .SetProperty(x => x.SentAt, now)
            .SetProperty(x => x.FailureCode, code), CancellationToken.None);
        if (result.Recorded)
        {
            var ttpNo = result.TtpNo!.Length <= 40 ? result.TtpNo : result.TtpNo[..40];
            await db.SupportConcerns.Where(x => x.Id == concernId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.FwmsTtpNo, ttpNo), CancellationToken.None);
        }

        await audit.WriteAsync(
            new WorkflowAuditEntry(
                result.Recorded ? SupportAuditEvents.DeliverySent : SupportAuditEvents.DeliveryFailed,
                null,
                null,
                JsonSerializer.Serialize(new { concernId, deliveryId, eventKey = EventKey, channel = Channel, httpStatus = result.HttpStatus })),
            CancellationToken.None);
        logger.LogInformation("FWMS TTP for concern {ConcernId}: {Status} (HTTP {HttpStatus}).", concernId, status, result.HttpStatus);
        return result;
    }
}
