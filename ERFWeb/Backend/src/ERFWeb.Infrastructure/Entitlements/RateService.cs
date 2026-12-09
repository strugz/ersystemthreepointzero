using System.Text.Json;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Administration;
using ERFWeb.Application.Features.Entitlements;
using ERFWeb.Application.Features.Lookups;
using ERFWeb.Domain;
using ERFWeb.Domain.Rates;
using ERFWeb.Domain.Scope;
using ERFWeb.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ERFWeb.Infrastructure.Entitlements;

/// <summary>
/// Rate profiles (RBAC v0.6 flow 4). Only a System Administrator changes rates, never in an
/// assignment that names themselves (9.12). A planned change adds a new version; only a
/// correction of a mistake edits a version in place, with a reason. A change that starts in the
/// past needs an override and a reason. Every change is audited
/// in the same transaction and affected employees are notified after commit (9.14).
/// </summary>
public sealed class RateService(
    ErfDbContext db,
    ICurrentUser user,
    IClock clock,
    ITransactionRunner tx,
    IWorkflowAuditWriter audit,
    EntitlementContext context,
    IEntitlementChangeNotifier notifier,
    ISystemSettingsService settings,
    ILogger<RateService> logger) : IRateService
{
    private const int MaxNameLength = 200;

    // ---------- Profiles ----------

    public async Task<IReadOnlyList<RateProfileListItemDto>> ListProfilesAsync(bool includeInactive, CancellationToken ct = default)
    {
        var today = context.Today;
        return await db.RateProfiles.AsNoTracking()
            .Where(p => includeInactive || p.IsActive)
            .OrderBy(p => p.Name)
            .Select(p => new RateProfileListItemDto(
                p.Id,
                p.Name,
                p.IsActive,
                db.RateProfileLines.Count(l => l.RateProfileId == p.Id && l.EffectiveFrom <= today && (l.EffectiveTo == null || l.EffectiveTo >= today)),
                db.RateProfileAssignments.Count(a => a.RateProfileId == p.Id && a.EffectiveFrom <= today && (a.EffectiveTo == null || a.EffectiveTo >= today)),
                EF.Property<uint>(p, DbContextExtensions.RowVersionProperty)))
            .ToListAsync(ct);
    }

    public async Task<RateProfileDetailDto> GetProfileAsync(long profileId, CancellationToken ct = default)
    {
        var profile = await db.RateProfiles.AsNoTracking()
            .Where(p => p.Id == profileId)
            .Select(p => new { p.Id, p.Name, p.IsActive, RowVersion = EF.Property<uint>(p, DbContextExtensions.RowVersionProperty) })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Rate profile not found.");

        var lines = await LinesAsync(l => l.RateProfileId == profileId, ct);
        var assignments = await AssignmentsAsync(a => a.RateProfileId == profileId, ct);
        return new RateProfileDetailDto(profile.Id, profile.Name, profile.IsActive, lines, assignments, profile.RowVersion);
    }

    public async Task<RateProfileDetailDto> CreateProfileAsync(CreateRateProfileRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var name = ValidName(request.Name);
        await RequireRateRoleAsync(ct);

        var id = await tx.ExecuteAsync(async token =>
        {
            if (await db.RateProfiles.AnyAsync(p => p.Name == name, token))
            {
                throw new ValidationException("name", "A rate profile with that name already exists.");
            }

            var entity = new RateProfile { Name = name, IsActive = true, CreatedByUserId = user.UserId, CreatedAt = clock.UtcNow };
            db.RateProfiles.Add(entity);
            await db.SaveChangesAsync(token);
            await audit.WriteAsync(new WorkflowAuditEntry(EntitlementAuditEvents.ProfileCreated, null, user.UserId,
                JsonSerializer.Serialize(new { profileId = entity.Id, entity.Name })), token);
            return entity.Id;
        }, ct);

        return await GetProfileAsync(id, ct);
    }

    public async Task<RateProfileDetailDto> UpdateProfileAsync(long profileId, UpdateRateProfileRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var name = ValidName(request.Name);
        await RequireRateRoleAsync(ct);

        await tx.ExecuteAsync(async token =>
        {
            var entity = await db.RateProfiles.FirstOrDefaultAsync(p => p.Id == profileId, token)
                ?? throw new NotFoundException("Rate profile not found.");
            if (await db.RateProfiles.AnyAsync(p => p.Name == name && p.Id != profileId, token))
            {
                throw new ValidationException("name", "A rate profile with that name already exists.");
            }

            var today = context.Today;
            if (!request.IsActive && entity.IsActive
                && await db.RateProfileAssignments.AnyAsync(a => a.RateProfileId == profileId && (a.EffectiveTo == null || a.EffectiveTo >= today), token))
            {
                throw new ConflictException("The profile is still assigned. End its assignments before deactivating it.");
            }

            var before = new { entity.Name, entity.IsActive };
            entity.Name = name;
            entity.IsActive = request.IsActive;
            db.SetRowVersion(entity, request.RowVersion);
            await db.SaveWithConcurrencyAsync(token);
            await audit.WriteAsync(new WorkflowAuditEntry(EntitlementAuditEvents.ProfileUpdated, null, user.UserId,
                JsonSerializer.Serialize(new { profileId, before, after = new { entity.Name, entity.IsActive } })), token);
        }, ct);

        return await GetProfileAsync(profileId, ct);
    }

    // ---------- Lines (versioned) ----------

    public async Task<RateProfileDetailDto> AddLineAsync(long profileId, AddRateLineRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var sub = ValidateLine(request);
        var today = context.Today;

        var outcome = await tx.ExecuteAsync(async token =>
        {
            var profile = await db.RateProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == profileId, token)
                ?? throw new NotFoundException("Rate profile not found.");
            if (!profile.IsActive)
            {
                throw new ConflictException("The profile is inactive. Reactivate it before changing its rates.");
            }

            var currency = await ResolveCurrencyAsync(request.Currency, token);

            // A line change reaches everyone the profile is assigned to on that date; each target is checked (9.12, 9.15).
            var actor = await context.ActorAsync(token);
            var targets = await db.RateProfileAssignments.AsNoTracking()
                .Where(a => a.RateProfileId == profileId && (a.EffectiveTo == null || a.EffectiveTo >= request.EffectiveFrom))
                .Select(a => new RateTarget(a.TargetType, a.UserId, a.JobGrade, a.DepartmentId))
                .ToListAsync(token);
            Authorize(actor, targets.Count > 0 ? targets : [new RateTarget(RateTargetType.Individual, null, null, null)]);

            var key = await db.RateProfileLines
                .Where(l => l.RateProfileId == profileId && l.Category == request.Category && (l.SubCategory ?? "") == (sub ?? ""))
                .ToListAsync(token);
            var plan = RateRules.PlanVersion(
                key.Select(l => new RateLineCandidate(l.Id, l.RateProfileId, l.Category, l.SubCategory, l.RateType, l.Amount, l.RequiresReceipt, l.EffectiveFrom, l.EffectiveTo)),
                request.EffectiveFrom,
                request.EffectiveTo);
            if (!plan.IsValid)
            {
                throw new ValidationException("effectiveFrom", plan.Problem!);
            }

            // Backdating only needs the override when it cuts short a rate already in force.
            if (RateRules.BackdateProblem(request.EffectiveFrom, today, plan.CloseLineId is not null, request.BackdateOverride, request.ChangeReason) is { } backdate)
            {
                throw new ValidationException("effectiveFrom", backdate);
            }

            object? before = null;
            if (plan.CloseLineId is { } closeId)
            {
                var closing = key.First(l => l.Id == closeId);
                before = new { closing.Id, closing.Amount, closing.RateType, closing.EffectiveFrom, closing.EffectiveTo };
                closing.EffectiveTo = plan.CloseOn;
            }

            var line = new RateProfileLine
            {
                RateProfileId = profileId,
                Category = request.Category,
                SubCategory = sub,
                RateType = request.RateType,
                Amount = request.Amount,
                Currency = currency,
                FrequencyCap = request.FrequencyCap,
                RequiresReceipt = request.RequiresReceipt,
                EffectiveFrom = request.EffectiveFrom,
                EffectiveTo = request.EffectiveTo,
                ChangedByUserId = user.UserId,
                ChangeReason = Clean(request.ChangeReason),
                BackdateOverride = request.EffectiveFrom < today && request.BackdateOverride,
                CreatedAt = clock.UtcNow,
            };
            db.RateProfileLines.Add(line);
            await db.SaveWithConcurrencyAsync(token);

            var after = new { line.Id, category = line.Category.ToString(), line.SubCategory, rateType = line.RateType.ToString(), line.Amount, line.EffectiveFrom, line.EffectiveTo };
            await audit.WriteAsync(new WorkflowAuditEntry(EntitlementAuditEvents.LineAdded, null, user.UserId,
                JsonSerializer.Serialize(new { profileId, reason = line.ChangeReason, backdate = line.BackdateOverride, before, after })), token);

            var affected = await AffectedByProfileAsync(profileId, request.EffectiveFrom, token);
            return (Affected: affected, Before: before is null ? null : JsonSerializer.Serialize(before), After: JsonSerializer.Serialize(after), profile.Name);
        }, ct);

        await NotifyAsync(EntitlementAuditEvents.LineAdded, $"Rate change on profile {outcome.Name}", outcome.Affected, outcome.Before, outcome.After, ct);
        return await GetProfileAsync(profileId, ct);
    }

    /// <summary>
    /// Corrects one version in place (a wrong amount, rule or date), unlike AddLineAsync, which plans
    /// a change. Filed ERFs keep their own amounts, so a correction changes only what the line editor
    /// offers from now on; the old values stay in record_history and the audit entry.
    /// </summary>
    public async Task<RateProfileDetailDto> UpdateLineAsync(long profileId, long lineId, UpdateRateLineRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateCorrection(request);
        var today = context.Today;
        if (RateRules.BackdateProblem(request.EffectiveFrom, today, replacesEarlierRate: true, request.BackdateOverride, request.ChangeReason) is { } backdate)
        {
            throw new ValidationException("effectiveFrom", backdate);
        }

        var outcome = await tx.ExecuteAsync(async token =>
        {
            var profile = await db.RateProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == profileId, token)
                ?? throw new NotFoundException("Rate profile not found.");
            if (!profile.IsActive)
            {
                throw new ConflictException("The profile is inactive. Reactivate it before changing its rates.");
            }

            var line = await db.RateProfileLines.FirstOrDefaultAsync(l => l.Id == lineId && l.RateProfileId == profileId, token)
                ?? throw new NotFoundException("Rate line not found.");
            var currency = await ResolveCurrencyAsync(request.Currency, token);

            // The correction reaches everyone the profile is assigned to across the old and new periods (9.12).
            var from = request.EffectiveFrom < line.EffectiveFrom ? request.EffectiveFrom : line.EffectiveFrom;
            var actor = await context.ActorAsync(token);
            var targets = await db.RateProfileAssignments.AsNoTracking()
                .Where(a => a.RateProfileId == profileId && (a.EffectiveTo == null || a.EffectiveTo >= from))
                .Select(a => new RateTarget(a.TargetType, a.UserId, a.JobGrade, a.DepartmentId))
                .ToListAsync(token);
            Authorize(actor, targets.Count > 0 ? targets : [new RateTarget(RateTargetType.Individual, null, null, null)]);

            var others = await db.RateProfileLines.AsNoTracking()
                .Where(l => l.RateProfileId == profileId && l.Category == line.Category && (l.SubCategory ?? "") == (line.SubCategory ?? "") && l.Id != lineId)
                .Select(l => new RateLineCandidate(l.Id, l.RateProfileId, l.Category, l.SubCategory, l.RateType, l.Amount, l.RequiresReceipt, l.EffectiveFrom, l.EffectiveTo))
                .ToListAsync(token);
            if (RateRules.CorrectionProblem(others, request.EffectiveFrom, request.EffectiveTo) is { } clash)
            {
                throw new ValidationException("effectiveFrom", clash);
            }

            var before = new { line.Id, rateType = line.RateType.ToString(), line.Amount, line.Currency, line.FrequencyCap, line.RequiresReceipt, line.EffectiveFrom, line.EffectiveTo };
            line.RateType = request.RateType;
            line.Amount = request.Amount;
            line.Currency = currency;
            line.FrequencyCap = request.FrequencyCap;
            line.RequiresReceipt = request.RequiresReceipt;
            line.EffectiveFrom = request.EffectiveFrom;
            line.EffectiveTo = request.EffectiveTo;
            line.ChangedByUserId = user.UserId;
            line.ChangeReason = Clean(request.ChangeReason);
            line.BackdateOverride = request.EffectiveFrom < today && request.BackdateOverride;
            db.SetRowVersion(line, request.RowVersion);
            await db.SaveWithConcurrencyAsync(token);

            var after = new { line.Id, rateType = line.RateType.ToString(), line.Amount, line.Currency, line.FrequencyCap, line.RequiresReceipt, line.EffectiveFrom, line.EffectiveTo };
            await audit.WriteAsync(new WorkflowAuditEntry(EntitlementAuditEvents.LineCorrected, null, user.UserId,
                JsonSerializer.Serialize(new { profileId, category = line.Category.ToString(), line.SubCategory, reason = line.ChangeReason, backdate = line.BackdateOverride, before, after })), token);

            var affected = await AffectedByProfileAsync(profileId, from, token);
            return (Affected: affected, Before: JsonSerializer.Serialize(before), After: JsonSerializer.Serialize(after), profile.Name);
        }, ct);

        await NotifyAsync(EntitlementAuditEvents.LineCorrected, $"Rate correction on profile {outcome.Name}", outcome.Affected, outcome.Before, outcome.After, ct);
        return await GetProfileAsync(profileId, ct);
    }

    // ---------- Assignments ----------

    public Task<IReadOnlyList<RateAssignmentDto>> ListAssignmentsAsync(RateAssignmentQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var today = context.Today;
        return AssignmentsAsync(a =>
            (query.ProfileId == null || a.RateProfileId == query.ProfileId)
            && (query.TargetType == null || a.TargetType == query.TargetType)
            && (query.IncludeEnded || a.EffectiveTo == null || a.EffectiveTo >= today), ct);
    }

    public async Task<RateAssignmentDto> CreateAssignmentAsync(CreateRateAssignmentRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var target = ValidTarget(request.TargetType, request.UserId, request.JobGrade, request.DepartmentId);
        var today = context.Today;
        var from = request.EffectiveFrom ?? today;
        if (request.EffectiveTo is { } to && to < from)
        {
            throw new ValidationException("effectiveTo", "The end date must be on or after the start date.");
        }

        var outcome = await tx.ExecuteAsync(async token =>
        {
            var profile = await db.RateProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == request.ProfileId, token)
                ?? throw new ValidationException("profileId", "The rate profile does not exist.");
            if (!profile.IsActive)
            {
                throw new ValidationException("profileId", "The rate profile is inactive.");
            }

            await EnsureTargetExistsAsync(target, token);
            Authorize(await context.ActorAsync(token), [target]);

            // One assignment of this profile per target at a time: the open one is closed the day before the
            // new one starts. Other profiles on the target stay, since rates resolve per category.
            var sameTarget = await db.RateProfileAssignments
                .Where(a => a.RateProfileId == request.ProfileId && a.TargetType == target.Type && a.UserId == target.UserId && a.JobGrade == target.JobGrade && a.DepartmentId == target.DepartmentId)
                .ToListAsync(token);
            var overlapping = sameTarget.Where(a => RateRules.Overlaps(a.EffectiveFrom, a.EffectiveTo, from, request.EffectiveTo)).ToList();
            if (overlapping.Any(a => a.EffectiveFrom >= from))
            {
                throw new ConflictException("Another assignment of this profile for this target starts on or after that date. End or change it first.");
            }

            // Backdating only needs the override when it cuts short an assignment already in force.
            if (RateRules.BackdateProblem(from, today, overlapping.Count > 0, request.BackdateOverride, request.ChangeReason) is { } backdate)
            {
                throw new ValidationException("effectiveFrom", backdate);
            }

            object? closed = null;
            foreach (var open in overlapping)
            {
                closed = new { open.Id, open.RateProfileId, open.EffectiveFrom, open.EffectiveTo };
                open.EffectiveTo = from.AddDays(-1);
            }

            var entity = new RateProfileAssignment
            {
                RateProfileId = request.ProfileId,
                TargetType = target.Type,
                UserId = target.UserId,
                JobGrade = target.JobGrade,
                DepartmentId = target.DepartmentId,
                EffectiveFrom = from,
                EffectiveTo = request.EffectiveTo,
                ChangeReason = Clean(request.ChangeReason),
                AssignedByUserId = user.UserId,
                AssignedAt = clock.UtcNow,
            };
            db.RateProfileAssignments.Add(entity);
            await db.SaveWithConcurrencyAsync(token);

            var after = new { entity.Id, profile = profile.Name, target = target.Type.ToString(), target.UserId, target.JobGrade, target.DepartmentId, from, to = request.EffectiveTo };
            await audit.WriteAsync(new WorkflowAuditEntry(EntitlementAuditEvents.AssignmentCreated, null, user.UserId,
                JsonSerializer.Serialize(new { reason = entity.ChangeReason, closed, after })), token);

            var affected = await AffectedByTargetAsync(target, token);
            return (entity.Id, Affected: affected, Before: closed is null ? null : JsonSerializer.Serialize(closed), After: JsonSerializer.Serialize(after));
        }, ct);

        await NotifyAsync(EntitlementAuditEvents.AssignmentCreated, $"Rate profile assignment {outcome.Id} created", outcome.Affected, outcome.Before, outcome.After, ct);
        return (await AssignmentsAsync(a => a.Id == outcome.Id, ct)).Single();
    }

    /// <summary>
    /// Corrects one assignment in place (a wrong target or date), unlike CreateAssignmentAsync, which
    /// ends the open assignment for the target. The profile stays; to move a target to another
    /// profile, assign that profile. Filed ERFs keep their amounts; the old values stay in
    /// record_history and the audit entry.
    /// </summary>
    public async Task<RateAssignmentDto> UpdateAssignmentAsync(long assignmentId, UpdateRateAssignmentRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var target = ValidTarget(request.TargetType, request.UserId, request.JobGrade, request.DepartmentId);
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.ChangeReason))
        {
            errors["changeReason"] = ["Give a reason for the correction."];
        }
        else if (request.ChangeReason.Length > 500)
        {
            errors["changeReason"] = ["The reason must be at most 500 characters."];
        }

        if (request.EffectiveTo is { } to && to < request.EffectiveFrom)
        {
            errors["effectiveTo"] = ["The end date must be on or after the start date."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        var today = context.Today;
        var outcome = await tx.ExecuteAsync(async token =>
        {
            var entity = await db.RateProfileAssignments.FirstOrDefaultAsync(a => a.Id == assignmentId, token)
                ?? throw new NotFoundException("Rate profile assignment not found.");
            var profile = await db.RateProfiles.AsNoTracking().FirstAsync(p => p.Id == entity.RateProfileId, token);
            if (!profile.IsActive)
            {
                throw new ConflictException("The profile is inactive. Reactivate it before changing its assignments.");
            }

            var oldTarget = new RateTarget(entity.TargetType, entity.UserId, entity.JobGrade, entity.DepartmentId);
            var targetChanged = oldTarget != target;
            if (targetChanged)
            {
                await EnsureTargetExistsAsync(target, token);
            }

            // ck_rate_assign_no_self_rate: the original assigner can never be the person it applies to.
            if (target.UserId is { } person && person == entity.AssignedByUserId)
            {
                throw new ValidationException("userId", "This assignment was made by that person, so it cannot apply to them. Ask another administrator to assign it.");
            }

            // Both the people who lose the profile and those who gain it are checked (9.12).
            Authorize(await context.ActorAsync(token), targetChanged ? [oldTarget, target] : [target]);

            var clash = await db.RateProfileAssignments.AsNoTracking()
                .Where(a => a.Id != assignmentId && a.RateProfileId == entity.RateProfileId && a.TargetType == target.Type && a.UserId == target.UserId && a.JobGrade == target.JobGrade && a.DepartmentId == target.DepartmentId)
                .Select(a => new { a.EffectiveFrom, a.EffectiveTo })
                .ToListAsync(token);
            if (clash.FirstOrDefault(a => RateRules.Overlaps(a.EffectiveFrom, a.EffectiveTo, request.EffectiveFrom, request.EffectiveTo)) is { } other)
            {
                throw new ConflictException(
                    $"Another assignment of this profile for this target runs {other.EffectiveFrom:yyyy-MM-dd} to {(other.EffectiveTo is { } t ? t.ToString("yyyy-MM-dd") : "open")}. The dates cannot overlap it.");
            }

            var changedFrom = RateRules.AssignmentCorrectionStart(entity.EffectiveFrom, entity.EffectiveTo, request.EffectiveFrom, request.EffectiveTo, targetChanged);
            if (changedFrom is { } first
                && RateRules.BackdateProblem(first, today, replacesEarlierRate: true, request.BackdateOverride, request.ChangeReason) is { } backdate)
            {
                throw new ValidationException("effectiveFrom", backdate);
            }

            var before = new { target = oldTarget.Type.ToString(), oldTarget.UserId, oldTarget.JobGrade, oldTarget.DepartmentId, from = entity.EffectiveFrom, to = entity.EffectiveTo };
            entity.TargetType = target.Type;
            entity.UserId = target.UserId;
            entity.JobGrade = target.JobGrade;
            entity.DepartmentId = target.DepartmentId;
            entity.EffectiveFrom = request.EffectiveFrom;
            entity.EffectiveTo = request.EffectiveTo;
            entity.ChangeReason = Clean(request.ChangeReason);
            db.SetRowVersion(entity, request.RowVersion);
            await db.SaveWithConcurrencyAsync(token);

            var after = new { target = target.Type.ToString(), target.UserId, target.JobGrade, target.DepartmentId, from = entity.EffectiveFrom, to = entity.EffectiveTo };
            await audit.WriteAsync(new WorkflowAuditEntry(EntitlementAuditEvents.AssignmentCorrected, null, user.UserId,
                JsonSerializer.Serialize(new
                {
                    assignmentId,
                    profile = profile.Name,
                    reason = entity.ChangeReason,
                    backdate = changedFrom < today,
                    before,
                    after,
                })), token);

            var affected = await AffectedByTargetAsync(target, token);
            if (targetChanged)
            {
                affected = affected.Union(await AffectedByTargetAsync(oldTarget, token)).ToList();
            }

            return (Affected: affected, Before: JsonSerializer.Serialize(before), After: JsonSerializer.Serialize(after));
        }, ct);

        await NotifyAsync(EntitlementAuditEvents.AssignmentCorrected, $"Rate profile assignment {assignmentId} corrected", outcome.Affected, outcome.Before, outcome.After, ct);
        return (await AssignmentsAsync(a => a.Id == assignmentId, ct)).Single();
    }

    public async Task<RateAssignmentDto> EndAssignmentAsync(long assignmentId, EndRateAssignmentRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var today = context.Today;
        if (request.EffectiveTo < today.AddDays(-1))
        {
            throw new ValidationException("effectiveTo", "An assignment can end yesterday at the earliest; earlier periods may already hold filed reports.");
        }

        var outcome = await tx.ExecuteAsync(async token =>
        {
            var entity = await db.RateProfileAssignments.FirstOrDefaultAsync(a => a.Id == assignmentId, token)
                ?? throw new NotFoundException("Rate profile assignment not found.");
            if (request.EffectiveTo < entity.EffectiveFrom)
            {
                throw new ValidationException("effectiveTo", "The end date must be on or after the start date.");
            }

            var target = new RateTarget(entity.TargetType, entity.UserId, entity.JobGrade, entity.DepartmentId);
            Authorize(await context.ActorAsync(token), [target]);

            var before = new { entity.EffectiveTo };
            entity.EffectiveTo = request.EffectiveTo;
            db.SetRowVersion(entity, request.RowVersion);
            await db.SaveWithConcurrencyAsync(token);

            await audit.WriteAsync(new WorkflowAuditEntry(EntitlementAuditEvents.AssignmentEnded, null, user.UserId,
                JsonSerializer.Serialize(new { assignmentId, reason = Clean(request.ChangeReason), before, after = new { entity.EffectiveTo } })), token);
            return (Affected: await AffectedByTargetAsync(target, token), Before: JsonSerializer.Serialize(before));
        }, ct);

        await NotifyAsync(EntitlementAuditEvents.AssignmentEnded, $"Rate profile assignment {assignmentId} ends {request.EffectiveTo:yyyy-MM-dd}", outcome.Affected, outcome.Before, null, ct);
        return (await AssignmentsAsync(a => a.Id == assignmentId, ct)).Single();
    }

    // ---------- Resolution ----------

    public Task<ResolvedRatesDto> ResolveAsync(long userId, DateOnly? on, CancellationToken ct = default) => ResolveAsync(userId, on, null, ct);

    /// <summary>A report charged to another department takes that department's rates only when the Rules page says so.</summary>
    private async Task<ResolvedRatesDto> ResolveAsync(long userId, DateOnly? on, long? chargedDepartmentId, CancellationToken ct)
    {
        var date = on ?? context.Today;
        var subject = await context.SubjectAsync(userId, ct) ?? throw new NotFoundException("User not found.");
        var rate = subject.Rate;
        if (MultiDepartmentRules.IsOtherDepartment(chargedDepartmentId, subject.DepartmentId))
        {
            var multiDepartment = await settings.GetMultiDepartmentSettingsAsync(ct);
            rate = rate with { DepartmentId = MultiDepartmentRules.RateDepartment(multiDepartment, chargedDepartmentId, subject.DepartmentId) };
        }

        var ranked = RateRules.RankAssignments(await context.RateAssignmentsAsync(ct), rate, date);
        if (ranked.Count == 0)
        {
            return new ResolvedRatesDto(userId, date, null, null, null, [], []);
        }

        var profileIds = ranked.Select(a => a.ProfileId).Distinct().ToList();
        var candidates = await db.RateProfileLines.AsNoTracking()
            .Where(l => profileIds.Contains(l.RateProfileId) && l.EffectiveFrom <= date && (l.EffectiveTo == null || l.EffectiveTo >= date))
            .Select(l => new RateLineCandidate(l.Id, l.RateProfileId, l.Category, l.SubCategory, l.RateType, l.Amount, l.RequiresReceipt, l.EffectiveFrom, l.EffectiveTo))
            .ToListAsync(ct);
        var resolved = RateRules.ResolveLines(ranked, candidates, rate, date);
        var lineIds = resolved.Select(r => r.Line.Id).ToList();
        var lines = await LinesAsync(l => lineIds.Contains(l.Id), ct);

        var names = await db.RateProfiles.AsNoTracking().Where(p => profileIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Name, ct);
        var sources = resolved.Select(r => r.Assignment).Distinct()
            .Select(a => new ResolvedRateSourceDto(a.ProfileId, names[a.ProfileId], a.TargetType))
            .ToList();
        var top = ranked[0];
        return new ResolvedRatesDto(userId, date, top.ProfileId, names[top.ProfileId], top.TargetType, lines, sources);
    }

    public async Task<EmployeeRatesDto> EditorRatesAsync(long userId, DateOnly date, long? chargedDepartmentId = null, CancellationToken ct = default)
    {
        var resolved = await ResolveAsync(userId, date, chargedDepartmentId, ct);
        decimal Amount(ExpenseCategory category, string? sub) => resolved.Lines
            .FirstOrDefault(l => l.Category == category && string.Equals(l.SubCategory ?? "", sub ?? "", StringComparison.OrdinalIgnoreCase))?.Amount ?? 0m;

        return new EmployeeRatesDto(
            Amount(ExpenseCategory.Transportation, null),
            Amount(ExpenseCategory.Meals, MealSubCategories.Breakfast),
            Amount(ExpenseCategory.Meals, MealSubCategories.Lunch),
            Amount(ExpenseCategory.Meals, MealSubCategories.Dinner),
            Amount(ExpenseCategory.Meals, MealSubCategories.OtMeal),
            Amount(ExpenseCategory.Lodging, null));
    }

    // ---------- Rules and helpers ----------

    private async Task RequireRateRoleAsync(CancellationToken ct)
    {
        var actor = await context.ActorAsync(ct);
        if (!actor.Has(UserRole.SystemAdministrator))
        {
            throw new ForbiddenException("Only a System Administrator can set rates.");
        }
    }

    /// <summary>Checks every target; refuses on the first refusal.</summary>
    private static void Authorize(EntitlementActor actor, IEnumerable<RateTarget> targets)
    {
        foreach (var target in targets)
        {
            var decision = EntitlementAuthority.ForRates(actor, target);
            if (!decision.IsAllowed)
            {
                throw new ForbiddenException(decision.Reason!);
            }
        }
    }

    private async Task<List<long>> AffectedByProfileAsync(long profileId, DateOnly date, CancellationToken ct)
    {
        var assignments = await context.RateAssignmentsAsync(ct);
        var subjects = await context.SubjectsAsync(ct);
        // Any category may come from the profile, so everyone it reaches on the date is affected.
        return subjects.Where(s => RateRules.RankAssignments(assignments, s.Rate, date).Any(a => a.ProfileId == profileId)).Select(s => s.UserId).ToList();
    }

    private async Task<List<long>> AffectedByTargetAsync(RateTarget target, CancellationToken ct)
    {
        var probe = new RateAssignmentCandidate(0, 0, target.Type, target.UserId, target.JobGrade, target.DepartmentId, DateOnly.MinValue, null);
        var subjects = await context.SubjectsAsync(ct);
        return subjects.Where(s => RateRules.Matches(probe, s.Rate)).Select(s => s.UserId).ToList();
    }

    private async Task EnsureTargetExistsAsync(RateTarget target, CancellationToken ct)
    {
        if (target.UserId is { } u && !await db.Users.AsNoTracking().AnyAsync(x => x.Id == u && x.IsActive, ct))
        {
            throw new ValidationException("userId", "The person does not exist or is inactive.");
        }

        if (target.JobGrade is { } g && !await db.JobGrades.AsNoTracking().AnyAsync(x => x.Code == g && x.IsActive, ct))
        {
            throw new ValidationException("jobGrade", "Pick a job grade from the list.");
        }

        if (target.DepartmentId is { } d && !await db.Departments.AsNoTracking().AnyAsync(x => x.Id == d && x.IsActive, ct))
        {
            throw new ValidationException("departmentId", "The department does not exist or is inactive.");
        }
    }

    private async Task<string> ResolveCurrencyAsync(string? code, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return await db.Currencies.AsNoTracking().Where(c => c.IsDefault && c.IsActive).Select(c => c.Code).FirstOrDefaultAsync(ct) ?? "PHP";
        }

        var value = code.Trim().ToUpperInvariant();
        return await db.Currencies.AsNoTracking().AnyAsync(c => c.Code == value && c.IsActive, ct)
            ? value
            : throw new ValidationException("currency", "The currency does not exist or is inactive.");
    }

    private static RateTarget ValidTarget(RateTargetType type, long? userId, string? jobGrade, long? departmentId)
    {
        var grade = string.IsNullOrWhiteSpace(jobGrade) ? null : jobGrade.Trim();
        return type switch
        {
            RateTargetType.Individual when userId is not null && grade is null && departmentId is null => new RateTarget(type, userId, null, null),
            RateTargetType.Grade when grade is not null && userId is null && departmentId is null => new RateTarget(type, null, grade, null),
            RateTargetType.Department when departmentId is not null && userId is null && grade is null => new RateTarget(type, null, null, departmentId),
            RateTargetType.Company when userId is null && grade is null && departmentId is null => new RateTarget(type, null, null, null),
            _ => throw new ValidationException("targetType",
                "Give exactly the field the target needs: a person for Individual, a job grade for Grade, a department for Department, nothing for Company."),
        };
    }

    private static string? ValidateLine(AddRateLineRequest r)
    {
        var errors = new Dictionary<string, string[]>();
        var sub = string.IsNullOrWhiteSpace(r.SubCategory) ? null : r.SubCategory.Trim();
        if (r.Category == ExpenseCategory.Meals)
        {
            var match = MealSubCategories.All.FirstOrDefault(m => string.Equals(m, sub, StringComparison.OrdinalIgnoreCase));
            if (match is null)
            {
                errors["subCategory"] = [$"Meals need a meal: {string.Join(", ", MealSubCategories.All)}."];
            }

            sub = match;
        }
        else if (sub is not null)
        {
            errors["subCategory"] = ["Only Meals take a sub-category."];
        }

        AddValueErrors(errors, r.Amount, r.FrequencyCap, r.ChangeReason);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        return sub;
    }

    private static void ValidateCorrection(UpdateRateLineRequest r)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(r.ChangeReason))
        {
            errors["changeReason"] = ["Give a reason for the correction."];
        }

        AddValueErrors(errors, r.Amount, r.FrequencyCap, r.ChangeReason);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }

    private static void AddValueErrors(Dictionary<string, string[]> errors, decimal amount, int? frequencyCap, string? changeReason)
    {
        if (amount < 0)
        {
            errors["amount"] = ["The amount cannot be negative."];
        }

        if (frequencyCap is < 1)
        {
            errors["frequencyCap"] = ["The frequency cap must be at least 1, or left empty."];
        }

        if (changeReason is { Length: > 500 })
        {
            errors["changeReason"] = ["The reason must be at most 500 characters."];
        }
    }

    private static string ValidName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException("name", "Name is required.");
        }

        var value = name.Trim();
        return value.Length <= MaxNameLength ? value : throw new ValidationException("name", $"Name must be at most {MaxNameLength} characters.");
    }

    private async Task<IReadOnlyList<RateLineDto>> LinesAsync(System.Linq.Expressions.Expression<Func<RateProfileLine, bool>> filter, CancellationToken ct) =>
        await (
            from l in db.RateProfileLines.AsNoTracking().Where(filter)
            join u in db.Users.AsNoTracking() on l.ChangedByUserId equals u.Id
            orderby l.Category, l.SubCategory, l.EffectiveFrom descending
            select new RateLineDto(l.Id, l.RateProfileId, l.Category, l.SubCategory, l.RateType, l.Amount, l.Currency, l.FrequencyCap,
                l.RequiresReceipt, l.EffectiveFrom, l.EffectiveTo, u.FullName, l.ChangeReason, l.BackdateOverride, l.CreatedAt,
                EF.Property<uint>(l, DbContextExtensions.RowVersionProperty)))
            .ToListAsync(ct);

    private async Task<IReadOnlyList<RateAssignmentDto>> AssignmentsAsync(System.Linq.Expressions.Expression<Func<RateProfileAssignment, bool>> filter, CancellationToken ct) =>
        await (
            from a in db.RateProfileAssignments.AsNoTracking().Where(filter)
            join p in db.RateProfiles.AsNoTracking() on a.RateProfileId equals p.Id
            join assigner in db.Users.AsNoTracking() on a.AssignedByUserId equals assigner.Id
            join tu in db.Users.AsNoTracking() on a.UserId equals (long?)tu.Id into tus
            from target in tus.DefaultIfEmpty()
            join dj in db.Departments.AsNoTracking() on a.DepartmentId equals (long?)dj.Id into ds
            from d in ds.DefaultIfEmpty()
            orderby a.TargetType, a.EffectiveFrom descending
            select new RateAssignmentDto(a.Id, a.RateProfileId, p.Name, a.TargetType, a.UserId, target != null ? target.FullName : null,
                a.JobGrade, a.DepartmentId, d != null ? d.Name : null, a.EffectiveFrom, a.EffectiveTo, assigner.FullName, a.AssignedAt,
                a.IsBootstrap, a.ChangeReason, EF.Property<uint>(a, DbContextExtensions.RowVersionProperty)))
            .ToListAsync(ct);

    private async Task NotifyAsync(string kind, string summary, IReadOnlyList<long> affected, string? before, string? after, CancellationToken ct)
    {
        try
        {
            await notifier.NotifyAsync(new EntitlementChangeNotification(kind, summary, user.UserId, affected, before, after), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Rate change notification failed: {Summary}", summary);
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
