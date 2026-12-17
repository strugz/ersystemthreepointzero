using System.Text.Json;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Administration;
using ERFWeb.Application.Features.Notifications;
using ERFWeb.Application.Features.Support;
using ERFWeb.Domain;
using ERFWeb.Domain.Support;
using ERFWeb.Infrastructure.Expenses;
using ERFWeb.Infrastructure.Notifications;
using ERFWeb.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ERFWeb.Infrastructure.Support;

/// <summary>
/// Contact IMS. A signed-in user sends a concern; it is saved, then sent by SMS and email to the recipients the
/// System Administrator routes its category to on the Rules page (<see cref="SupportConcernRouting"/>). The sender
/// sees their own concerns; a recipient sees and answers the concerns of their categories; the System
/// Administrator sees all of them but answers only as a recipient (view only otherwise). Who answers is read from the routing at each request, so a
/// recipient removed on the Rules page loses access at once.
/// </summary>
public sealed class SupportConcernService(
    ErfDbContext db,
    ICurrentUser user,
    IClock clock,
    ITransactionRunner tx,
    IWorkflowAuditWriter audit,
    ISystemSettingsService settings,
    SupportConcernNotifier notifier,
    FwmsTtpSender fwms,
    IOptions<ReferenceNumberOptions> calendar,
    IOptions<SmtpOptions> smtp) : ISupportConcernService
{
    private const string NewEvent = "new";
    private const string ClosedEvent = "closed";

    public async Task<SupportContactDto> GetContactAsync(CancellationToken ct = default)
    {
        var routing = await settings.GetSupportConcernRoutingAsync(ct);
        return routing.Enabled
            ? new SupportContactDto(Blank(routing.OfficePhone), Blank(routing.OfficeHours))
            : new SupportContactDto(null, null);
    }

    public async Task<SupportOptionsDto> GetOptionsAsync(CancellationToken ct = default)
    {
        var routing = await settings.GetSupportConcernRoutingAsync(ct);
        var since = clock.UtcNow.AddHours(-24);
        var sent = await db.SupportConcerns.CountAsync(c => c.UserId == user.UserId && c.CreatedAt >= since, ct);
        return new SupportOptionsDto(
            routing.Enabled,
            Blank(routing.OfficePhone),
            Blank(routing.OfficeHours),
            AnswerCategories(routing) is not null,
            routing.DailyLimitPerUser,
            sent,
            ViewCategories(routing) is not null);
    }

    public async Task<SupportConcernDto> SubmitAsync(SubmitConcernRequest request, IReadOnlyList<byte[]>? screenshots = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var routing = await settings.GetSupportConcernRoutingAsync(ct);
        if (!routing.Enabled)
        {
            throw new ServiceUnavailableException("Contact IMS is switched off. Please call IMS.", "support_disabled");
        }

        var shots = screenshots ?? [];
        var errors = SupportConcernRules.Validate(request.Category, request.Subject, request.Message).ToDictionary(e => e.Key, e => new[] { e.Value });
        if (SupportScreenshotRules.Error(shots) is { } screenshotError)
        {
            errors["screenshots"] = [screenshotError];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        string? reportReferenceNo = null;
        if (request.ReportId is { } reportId)
        {
            var report = await db.ExpenseReports.AsNoTracking()
                .Where(r => r.Id == reportId && r.EmployeeUserId == user.UserId)
                .Select(r => new { r.ReferenceNo })
                .FirstOrDefaultAsync(ct)
                ?? throw new ValidationException("reportId", "Pick one of your own reports.");
            reportReferenceNo = report.ReferenceNo;
        }

        var since = clock.UtcNow.AddHours(-24);
        var concern = await tx.ExecuteAsync(async token =>
        {
            var sent = await db.SupportConcerns.CountAsync(c => c.UserId == user.UserId && c.CreatedAt >= since, token);
            if (!SupportConcernRules.CanSubmit(sent, routing.DailyLimitPerUser))
            {
                var call = Blank(routing.OfficePhone) is { } phone ? $" Please call IMS at {phone}." : " Please call IMS.";
                throw new ValidationException("message", $"You have sent {sent} concerns in the last 24 hours, the most allowed.{call}");
            }

            var row = new SupportConcern
            {
                UserId = user.UserId,
                Category = request.Category,
                Subject = request.Subject!.Trim(),
                Message = request.Message!.Trim(),
                ReportId = request.ReportId,
                Page = SupportConcernRules.Clip(request.Page, SupportConcernRules.MaxPageLength),
                AppVersion = SupportConcernRules.Clip(request.AppVersion, SupportConcernRules.MaxAppVersionLength),
                Status = ConcernStatus.Open,
                CreatedAt = clock.UtcNow,
            };
            db.SupportConcerns.Add(row);
            await db.SaveChangesAsync(token);
            await audit.WriteAsync(new WorkflowAuditEntry(
                SupportAuditEvents.ConcernSubmitted, null, user.UserId,
                JsonSerializer.Serialize(new { concernId = row.Id, category = row.Category.ToString(), screenshots = shots.Count })), token);
            return row;
        }, ct);

        var reference = Reference(concern.Id, concern.CreatedAt);
        var link = SupportConcernTexts.ConcernUrl(smtp.Value.AppUrl, concern.Id);
        var recipients = SupportConcernRoutingRules.RecipientsFor(routing, concern.Category);
        var facts = new ConcernFacts(reference, concern.Category, concern.Subject, concern.Message, user.FullName,
            reportReferenceNo, concern.Page, concern.AppVersion, shots.Count);
        // The screenshots exist only in this request: they go with the recipients' email and are then dropped.
        var attachments = shots.Select((s, i) =>
        {
            var type = SupportScreenshotRules.ContentTypeOf(s)!;
            return new EmailAttachment(SupportScreenshotRules.FileName(reference, i + 1, type), type, s);
        }).ToList();
        await notifier.DeliverAsync(new SupportNotice(
            concern.Id, NewEvent, SupportConcernNotifier.RecipientsAudience,
            recipients.Where(r => r.Sms).Select(r => r.UserId).ToList(),
            recipients.Where(r => r.Email).Select(r => r.UserId).ToList(),
            SupportConcernTexts.NewConcern(facts, link),
            attachments));
        if (routing.ConfirmToSender)
        {
            await notifier.DeliverAsync(new SupportNotice(
                concern.Id, NewEvent, SupportConcernNotifier.SenderAudience, [user.UserId], [user.UserId],
                SupportConcernTexts.Received(reference, concern.Subject, link)));
        }

        return await GetAsync(concern.Id, ct);
    }

    public async Task<PagedResult<SupportConcernListItemDto>> ListAsync(ConcernListQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var concerns = db.SupportConcerns.AsNoTracking();
        if (query.View == ConcernListView.Mine)
        {
            concerns = concerns.Where(c => c.UserId == user.UserId);
        }
        else
        {
            var categories = ViewCategories(await settings.GetSupportConcernRoutingAsync(ct))
                ?? throw new ForbiddenException("Only the Contact IMS recipients see these concerns.");
            var status = query.View == ConcernListView.Open ? ConcernStatus.Open : ConcernStatus.Closed;
            concerns = concerns.Where(c => c.Status == status && categories.Contains(c.Category));
        }

        var total = await concerns.CountAsync(ct);
        var ordered = query.View == ConcernListView.Open
            ? concerns.OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
            : concerns.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id);
        var rows = await ordered
            .Skip(query.Skip)
            .Take(query.NormalizedPageSize)
            .Select(c => new
            {
                c.Id,
                c.Category,
                c.Subject,
                c.Status,
                c.CreatedAt,
                SenderName = db.Users.Where(u => u.Id == c.UserId).Select(u => u.FullName).FirstOrDefault(),
                ReportReferenceNo = db.ExpenseReports.Where(r => r.Id == c.ReportId).Select(r => r.ReferenceNo).FirstOrDefault(),
                ReplyCount = db.SupportConcernReplies.Count(r => r.ConcernId == c.Id),
                LastReplyAt = db.SupportConcernReplies.Where(r => r.ConcernId == c.Id).Max(r => (DateTimeOffset?)r.CreatedAt),
            })
            .ToListAsync(ct);

        var items = rows.Select(r => new SupportConcernListItemDto(
            r.Id, Reference(r.Id, r.CreatedAt), r.Category, r.Subject, r.Status, r.SenderName ?? string.Empty,
            r.ReportReferenceNo, r.ReplyCount, r.CreatedAt, r.LastReplyAt)).ToList();
        return new PagedResult<SupportConcernListItemDto>(items, total, query.NormalizedPage, query.NormalizedPageSize);
    }

    public async Task<SupportConcernDto> GetAsync(long id, CancellationToken ct = default)
    {
        var routing = await settings.GetSupportConcernRoutingAsync(ct);
        var concern = await db.SupportConcerns.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("The concern was not found.");
        var isMine = concern.UserId == user.UserId;
        var canAnswer = CanAnswer(routing, concern.Category);
        var canView = CanView(routing, concern.Category);
        if (!isMine && !canView)
        {
            throw new NotFoundException("The concern was not found.");
        }

        var replies = await db.SupportConcernReplies.AsNoTracking()
            .Where(r => r.ConcernId == id)
            .OrderBy(r => r.CreatedAt).ThenBy(r => r.Id)
            .ToListAsync(ct);
        var userIds = replies.Select(r => r.UserId).Append(concern.UserId);
        if (concern.ClosedByUserId is { } closedBy)
        {
            userIds = userIds.Append(closedBy);
        }

        var ids = userIds.Distinct().ToList();
        var people = await db.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.FullName, u.Position, u.CrmEmployeeId })
            .ToDictionaryAsync(u => u.Id, ct);
        string NameOf(long userId) => people.TryGetValue(userId, out var p) ? p.FullName : string.Empty;

        var reportReferenceNo = concern.ReportId is { } reportId
            ? await db.ExpenseReports.AsNoTracking().Where(r => r.Id == reportId).Select(r => r.ReferenceNo).FirstOrDefaultAsync(ct)
            : null;

        IReadOnlyList<SupportDeliveryDto> deliveries = [];
        if (canView)
        {
            deliveries = await db.SupportConcernDeliveries.AsNoTracking()
                .Where(d => d.ConcernId == id)
                .OrderBy(d => d.Id)
                .Select(d => new SupportDeliveryDto(d.EventKey, d.Channel, d.Audience, d.Status, d.RecipientCount, d.SentAt))
                .ToListAsync(ct);
        }

        return new SupportConcernDto(
            concern.Id,
            Reference(concern.Id, concern.CreatedAt),
            concern.Category,
            concern.Subject,
            concern.Message,
            concern.Status,
            NameOf(concern.UserId),
            people.TryGetValue(concern.UserId, out var sender) ? sender.Position : null,
            isMine,
            concern.ReportId,
            reportReferenceNo,
            concern.Page,
            concern.AppVersion,
            concern.CreatedAt,
            concern.ClosedAt,
            concern.ClosedByUserId is { } closer ? NameOf(closer) : null,
            canAnswer,
            replies.Select(r => new SupportConcernReplyDto(r.Id, NameOf(r.UserId), r.UserId == concern.UserId, r.Message, r.CreatedAt)).ToList(),
            deliveries,
            canView ? concern.FwmsTtpNo : null,
            canAnswer && concern.Status == ConcernStatus.Closed && concern.FwmsTtpNo is null && fwms.IsConfigured
                && concern.ClosedByUserId == user.UserId
                && people.TryGetValue(user.UserId, out var me) && !string.IsNullOrWhiteSpace(me.CrmEmployeeId),
            canView);
    }

    public async Task<SupportConcernDto> ReplyAsync(long id, ReplyConcernRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var routing = await settings.GetSupportConcernRoutingAsync(ct);
        var concern = await db.SupportConcerns.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("The concern was not found.");
        var fromSender = concern.UserId == user.UserId;
        if (!fromSender && !CanAnswer(routing, concern.Category))
        {
            throw NotAnswerer(routing, concern, "The concern was not found.");
        }

        if (SupportConcernRules.MessageError(request.Message) is { } error)
        {
            throw new ValidationException("message", error);
        }

        var reply = await tx.ExecuteAsync(async token =>
        {
            var status = await db.SupportConcerns.Where(c => c.Id == id).Select(c => c.Status).FirstAsync(token);
            if (status == ConcernStatus.Closed)
            {
                throw new ConflictException("This concern is closed. Send a new concern if you still need help.");
            }

            var row = new SupportConcernReply { ConcernId = id, UserId = user.UserId, Message = request.Message!.Trim(), CreatedAt = clock.UtcNow };
            db.SupportConcernReplies.Add(row);
            await db.SaveChangesAsync(token);
            await audit.WriteAsync(new WorkflowAuditEntry(
                SupportAuditEvents.ConcernReplied, null, user.UserId,
                JsonSerializer.Serialize(new { concernId = id, replyId = row.Id, fromSender })), token);
            return row;
        }, ct);

        var reference = Reference(concern.Id, concern.CreatedAt);
        var link = SupportConcernTexts.ConcernUrl(smtp.Value.AppUrl, concern.Id);
        var message = SupportConcernTexts.Reply(reference, user.FullName, reply.Message, fromSender, closed: false, link);
        var eventKey = $"reply-{reply.Id}";
        if (fromSender)
        {
            var recipients = SupportConcernRoutingRules.RecipientsFor(routing, concern.Category);
            await notifier.DeliverAsync(new SupportNotice(
                id, eventKey, SupportConcernNotifier.RecipientsAudience,
                recipients.Where(r => r.Sms).Select(r => r.UserId).ToList(),
                recipients.Where(r => r.Email).Select(r => r.UserId).ToList(),
                message));
        }
        else
        {
            await notifier.DeliverAsync(new SupportNotice(
                id, eventKey, SupportConcernNotifier.SenderAudience, [concern.UserId], [concern.UserId], message));
        }

        return await GetAsync(id, ct);
    }

    public async Task<SupportConcernDto> CloseAsync(long id, CloseConcernRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var routing = await settings.GetSupportConcernRoutingAsync(ct);
        var concern = await db.SupportConcerns.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("The concern was not found.");
        if (!CanAnswer(routing, concern.Category))
        {
            throw NotAnswerer(routing, concern, "Only IMS closes a concern.");
        }

        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note is not null && SupportConcernRules.MessageError(note) is { } error)
        {
            throw new ValidationException("note", error);
        }

        await tx.ExecuteAsync(async token =>
        {
            var now = clock.UtcNow;
            var closed = await db.SupportConcerns
                .Where(c => c.Id == id && c.Status == ConcernStatus.Open)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(c => c.Status, ConcernStatus.Closed)
                    .SetProperty(c => c.ClosedAt, now)
                    .SetProperty(c => c.ClosedByUserId, user.UserId), token);
            if (closed == 0)
            {
                throw new ConflictException("This concern is already closed.");
            }

            if (note is not null)
            {
                db.SupportConcernReplies.Add(new SupportConcernReply { ConcernId = id, UserId = user.UserId, Message = note, CreatedAt = now });
                await db.SaveChangesAsync(token);
            }

            await audit.WriteAsync(new WorkflowAuditEntry(
                SupportAuditEvents.ConcernClosed, null, user.UserId,
                JsonSerializer.Serialize(new { concernId = id, withNote = note is not null })), token);
        }, ct);

        var reference = Reference(concern.Id, concern.CreatedAt);
        var message = note is null
            ? SupportConcernTexts.Closed(reference, user.FullName)
            : SupportConcernTexts.Reply(reference, user.FullName, note, fromSender: false, closed: true, SupportConcernTexts.ConcernUrl(smtp.Value.AppUrl, concern.Id));
        await notifier.DeliverAsync(new SupportNotice(
            id, ClosedEvent, SupportConcernNotifier.SenderAudience, [concern.UserId], [concern.UserId], message));
        await fwms.SendAfterCloseAsync(id);

        return await GetAsync(id, ct);
    }

    public async Task<SupportConcernDto> RecordInFwmsAsync(long id, CancellationToken ct = default)
    {
        var routing = await settings.GetSupportConcernRoutingAsync(ct);
        var concern = await db.SupportConcerns.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("The concern was not found.");
        if (!CanAnswer(routing, concern.Category))
        {
            throw NotAnswerer(routing, concern, "Only IMS records a concern in FWMS.");
        }

        if (concern.Status != ConcernStatus.Closed)
        {
            throw new ConflictException("Close the concern first; FWMS records closed concerns only.");
        }

        // FWMS records the closer as the IMS engineer, so only they send it, and only once linked to the CRM.
        if (concern.ClosedByUserId != user.UserId)
        {
            throw new ForbiddenException("Only the person who closed this concern records it in FWMS.");
        }

        if (concern.FwmsTtpNo is not null)
        {
            throw new ConflictException($"This concern is already recorded as TTP #{concern.FwmsTtpNo}.");
        }

        if (!fwms.IsConfigured)
        {
            throw new ServiceUnavailableException("FWMS is not set up on the server (FwmsTtp).", "fwms_not_configured");
        }

        await audit.WriteAsync(new WorkflowAuditEntry(
            SupportAuditEvents.FwmsTtpRequested, null, user.UserId, JsonSerializer.Serialize(new { concernId = id })), ct);
        var result = await fwms.SendNowAsync(id, ct)
            ?? throw new ConflictException(FwmsTtpRules.NotLinkedMessage);
        if (!result.Recorded)
        {
            var message = FwmsTtpRules.RefusalMessage(result.HttpStatus, result.Code, result.Field);
            throw FwmsTtpRules.IsUnavailable(result.HttpStatus)
                ? new ServiceUnavailableException(message, "fwms_unavailable")
                : new ConflictException(message);
        }

        return await GetAsync(id, ct);
    }

    /// <summary>The categories the caller answers: only a Rules page recipient's; null when they answer none.</summary>
    private IReadOnlyList<ConcernCategory>? AnswerCategories(SupportConcernRouting routing) =>
        SupportConcernRoutingRules.CategoriesOf(routing, user.UserId);

    /// <summary>The categories the caller sees: all for the System Administrator (view only unless also a recipient), else those they answer.</summary>
    private IReadOnlyList<ConcernCategory>? ViewCategories(SupportConcernRouting routing) =>
        user.IsInRole(UserRole.SystemAdministrator)
            ? Enum.GetValues<ConcernCategory>()
            : AnswerCategories(routing);

    private bool CanAnswer(SupportConcernRouting routing, ConcernCategory category) =>
        AnswerCategories(routing)?.Contains(category) == true;

    private bool CanView(SupportConcernRouting routing, ConcernCategory category) =>
        ViewCategories(routing)?.Contains(category) == true;

    /// <summary>The refusal for someone who may not answer: view only for the System Administrator, else as before.</summary>
    private Exception NotAnswerer(SupportConcernRouting routing, SupportConcern concern, string senderMessage) =>
        CanView(routing, concern.Category)
            ? new ForbiddenException("The System Administrator only views concerns; the IMS recipients on the Rules page answer them.")
            : concern.UserId == user.UserId
                ? new ForbiddenException(senderMessage)
                : new NotFoundException("The concern was not found.");

    private string Reference(long id, DateTimeOffset createdAt) =>
        SupportConcernRules.ReferenceNo(id, createdAt.ToOffset(TimeSpan.FromHours(calendar.Value.UtcOffsetHours)).Year);

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
