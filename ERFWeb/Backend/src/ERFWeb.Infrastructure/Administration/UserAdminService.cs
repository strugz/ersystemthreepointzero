using System.Text.Json;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Administration;
using ERFWeb.Application.Features.Crm;
using ERFWeb.Domain;
using ERFWeb.Domain.Administration;
using ERFWeb.Domain.Scope;
using ERFWeb.Infrastructure.Persistence;
using ERFWeb.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace ERFWeb.Infrastructure.Administration;

/// <summary>
/// System Administrator account management. Every mutation runs in the serializable
/// transaction runner and writes an <c>Admin.*</c> audit row in the same transaction, so
/// Finance can review it later (spec 9.10). An administrator never changes their own
/// account (spec 9.7).
/// </summary>
public sealed class UserAdminService(
    ErfDbContext db,
    ICurrentUser user,
    IClock clock,
    ITransactionRunner tx,
    IWorkflowAuditWriter audit,
    UserDetailReader reader,
    ICrmEmployeeDirectory crm) : IUserAdminService
{
    private const int MaxTextLength = 200;
    private const int MaxCrmEmployeeIdLength = 50;
    private const int MaxMdmpiAppUsernameLength = 50;
    private const long MaxSignatureBytes = 2 * 1024 * 1024;
    private static readonly string[] SignatureContentTypes = ["image/png", "image/jpeg"];

    public async Task<PagedResult<UserListItemDto>> ListAsync(UserListQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var users =
            from u in db.Users.AsNoTracking()
            join dj in db.Departments.AsNoTracking() on u.DepartmentId equals (long?)dj.Id into ds
            from d in ds.DefaultIfEmpty()
            select new { User = u, DepartmentName = d != null ? d.Name : null };

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = $"%{query.Search.Trim()}%";
            users = users.Where(x => EF.Functions.ILike(x.User.FullName, term) || EF.Functions.ILike(x.User.Username, term));
        }

        if (query.DepartmentId is { } departmentId)
        {
            users = users.Where(x => x.User.DepartmentId == departmentId);
        }

        if (query.IsActive is { } isActive)
        {
            users = users.Where(x => x.User.IsActive == isActive);
        }

        if (query.Role is { } role && role != UserRole.Employee)
        {
            users = users.Where(x => db.UserRoleGrants.Any(g => g.UserId == x.User.Id && g.Role == role && g.Status != RoleGrantStatus.Revoked));
        }

        var total = await users.CountAsync(ct);

        var ordered = (query.Sort?.ToLowerInvariant(), query.Direction) switch
        {
            ("username", SortDirection.Desc) => users.OrderByDescending(x => x.User.Username),
            ("username", _) => users.OrderBy(x => x.User.Username),
            ("department", SortDirection.Desc) => users.OrderByDescending(x => x.DepartmentName).ThenBy(x => x.User.FullName),
            ("department", _) => users.OrderBy(x => x.DepartmentName).ThenBy(x => x.User.FullName),
            ("created", SortDirection.Desc) => users.OrderByDescending(x => x.User.CreatedAt),
            ("created", _) => users.OrderBy(x => x.User.CreatedAt),
            (_, SortDirection.Desc) => users.OrderByDescending(x => x.User.FullName),
            _ => users.OrderBy(x => x.User.FullName),
        };

        var page = await ordered
            .Skip(query.Skip)
            .Take(query.NormalizedPageSize)
            .Select(x => new
            {
                x.User.Id,
                x.User.Username,
                x.User.FullName,
                x.User.Position,
                x.User.JobGrade,
                x.User.Email,
                x.User.MobileNo,
                x.User.DepartmentId,
                x.DepartmentName,
                x.User.IsActive,
                HasSignature = x.User.Signature != null && x.User.Signature.Length > 0,
                x.User.WorkWithEnabled,
                x.User.CreatedAt,
            })
            .ToListAsync(ct);

        var ids = page.Select(p => p.Id).ToList();
        var grants = await db.UserRoleGrants.AsNoTracking()
            .Where(g => ids.Contains(g.UserId) && g.Status != RoleGrantStatus.Revoked)
            .Select(g => new { g.UserId, g.Role, g.Status })
            .ToListAsync(ct);

        var items = page.Select(p => new UserListItemDto(
            p.Id, p.Username, p.FullName, p.Position, p.JobGrade, p.Email, p.MobileNo, p.DepartmentId, p.DepartmentName,
            p.IsActive, p.HasSignature, p.WorkWithEnabled, p.CreatedAt,
            ActiveRoles: new[] { UserRole.Employee }
                .Concat(grants.Where(g => g.UserId == p.Id && g.Status == RoleGrantStatus.Active).Select(g => g.Role).OrderBy(r => r))
                .ToList()))
            .ToList();

        return new PagedResult<UserListItemDto>(items, total, query.NormalizedPage, query.NormalizedPageSize);
    }

    public Task<UserDetailDto> GetAsync(long userId, CancellationToken ct = default) => reader.ReadAsync(userId, ct);

    public async Task<UserDetailDto> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new Dictionary<string, string[]>();
        if (AccountRules.UsernameError(request.Username) is { } usernameError)
        {
            errors["username"] = [usernameError];
        }

        if (AccountRules.PasswordError(request.Password) is { } passwordError)
        {
            errors["password"] = [passwordError];
        }

        ValidateProfile(request.FullName, request.Position, request.JobGrade, request.Email, request.MobileNo, request.CrmEmployeeId, errors);
        ValidateReviewedBy(request.R47ReviewedBy, errors);
        ValidateMdmpiAppUsername(request.MdmpiAppUsername, errors);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        var crmEmployeeId = Clean(request.CrmEmployeeId);
        await EnsureCrmEmployeeExistsAsync(crmEmployeeId, ct);

        var username = request.Username.Trim();
        var usernameKey = username.ToLowerInvariant();
        var created = await tx.ExecuteAsync(async token =>
        {
            // Sign-in ignores case, so two accounts may not differ only in case.
            if (await db.Users.AnyAsync(u => u.Username.ToLower() == usernameKey, token))
            {
                throw new ValidationException("username", "That username is already taken.");
            }

            await EnsureReferencesAsync(request.DepartmentId, request.CostCenterId, token);
            var otherDepartmentIds = await OtherDepartmentsAsync(request.OtherDepartmentIds, request.DepartmentId, [], token);
            await EnsureCrmLinkFreeAsync(crmEmployeeId, null, token);
            var mdmpiAppUsername = Clean(request.MdmpiAppUsername);
            await EnsureMdmpiAppLinkFreeAsync(mdmpiAppUsername, null, token);
            var jobGrade = await JobGradeCheck.RequireAsync(db, request.JobGrade, null, token);

            var entity = new User
            {
                Username = username,
                PasswordHash = Pbkdf2PasswordHasher.Hash(request.Password),
                FullName = request.FullName.Trim(),
                Position = Clean(request.Position),
                JobGrade = jobGrade,
                Email = Clean(request.Email),
                MobileNo = Clean(request.MobileNo),
                DepartmentId = request.DepartmentId,
                CostCenterId = request.CostCenterId,
                WorkWithEnabled = request.WorkWithEnabled,
                HasFleetCard = request.HasFleetCard,
                MultiDepartmentEnabled = request.MultiDepartmentEnabled,
                OtherDepartmentIds = otherDepartmentIds,
                CrmEmployeeId = crmEmployeeId,
                MdmpiAppUsername = mdmpiAppUsername,
                R47ReviewedBy = Clean(request.R47ReviewedBy),
                IsActive = true,
                MustChangePassword = true,
                CreatedAt = clock.UtcNow,
            };
            db.Users.Add(entity);
            await db.SaveChangesAsync(token);

            await audit.WriteAsync(new WorkflowAuditEntry(
                AdminAuditEvents.UserCreated, null, user.UserId,
                JsonSerializer.Serialize(new { userId = entity.Id, entity.Username, entity.FullName, entity.DepartmentId, entity.CrmEmployeeId, entity.MdmpiAppUsername, entity.R47ReviewedBy })), token);
            return entity.Id;
        }, ct);

        return await reader.ReadAsync(created, ct);
    }

    public async Task<UserDetailDto> UpdateAsync(long userId, UpdateUserRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RefuseSelfChange(userId);

        var errors = new Dictionary<string, string[]>();
        ValidateProfile(request.FullName, request.Position, request.JobGrade, request.Email, request.MobileNo, request.CrmEmployeeId, errors);
        ValidateReviewedBy(request.R47ReviewedBy, errors);
        ValidateMdmpiAppUsername(request.MdmpiAppUsername, errors);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        // Ask the CRM only when the link changes, so an unreachable CRM never blocks an ordinary profile edit.
        var crmEmployeeId = Clean(request.CrmEmployeeId);
        var currentCrmEmployeeId = await db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.CrmEmployeeId).FirstOrDefaultAsync(ct);
        if (!string.Equals(crmEmployeeId, currentCrmEmployeeId, StringComparison.Ordinal))
        {
            await EnsureCrmEmployeeExistsAsync(crmEmployeeId, ct);
        }

        await tx.ExecuteAsync(async token =>
        {
            var entity = await LoadAsync(userId, token);

            // The console no longer edits the per-user cost center (the department's counts) and sends the stored
            // one back; check it only when it changes, so a since-deactivated cost center never blocks a profile save.
            await EnsureReferencesAsync(request.DepartmentId, request.CostCenterId == entity.CostCenterId ? null : request.CostCenterId, token);
            await EnsureCrmLinkFreeAsync(crmEmployeeId, userId, token);

            var before = Snapshot(entity);
            var mainBefore = entity.DepartmentId;
            entity.FullName = request.FullName.Trim();
            entity.Position = Clean(request.Position);
            entity.JobGrade = await JobGradeCheck.RequireAsync(db, request.JobGrade, entity.JobGrade, token);
            entity.Email = Clean(request.Email);
            entity.MobileNo = Clean(request.MobileNo);
            entity.DepartmentId = request.DepartmentId;
            entity.CostCenterId = request.CostCenterId;
            entity.WorkWithEnabled = request.WorkWithEnabled;
            entity.CrmEmployeeId = crmEmployeeId;

            // A client that predates the field sends none; leave the stored value as it is.
            if (request.R47ReviewedBy is not null)
            {
                entity.R47ReviewedBy = Clean(request.R47ReviewedBy);
            }

            // A client that predates the field sends none and keeps the link; an empty value removes it.
            if (request.MdmpiAppUsername is not null)
            {
                var mdmpiAppUsername = Clean(request.MdmpiAppUsername);
                await EnsureMdmpiAppLinkFreeAsync(mdmpiAppUsername, userId, token);
                entity.MdmpiAppUsername = mdmpiAppUsername;
            }

            if (request.HasFleetCard is { } hasFleetCard)
            {
                entity.HasFleetCard = hasFleetCard;
            }

            // Switching it off keeps the other departments, so switching it back on restores them.
            if (request.MultiDepartmentEnabled is { } multiDepartmentEnabled)
            {
                entity.MultiDepartmentEnabled = multiDepartmentEnabled;
            }

            if (request.OtherDepartmentIds is not null || request.DepartmentId != mainBefore)
            {
                entity.OtherDepartmentIds = await OtherDepartmentsAsync(
                    request.OtherDepartmentIds ?? entity.OtherDepartmentIds, request.DepartmentId, entity.OtherDepartmentIds, token);
            }

            db.SetRowVersion(entity, request.RowVersion);
            await db.SaveWithConcurrencyAsync(token);

            await audit.WriteAsync(new WorkflowAuditEntry(
                AdminAuditEvents.UserUpdated, null, user.UserId,
                JsonSerializer.Serialize(new { userId, before, after = Snapshot(entity) })), token);
        }, ct);

        return await reader.ReadAsync(userId, ct);
    }

    public async Task<UserDetailDto> SetActiveAsync(long userId, SetUserActiveRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RefuseSelfChange(userId);

        await tx.ExecuteAsync(async token =>
        {
            var entity = await LoadAsync(userId, token);
            if (entity.IsActive == request.IsActive)
            {
                throw new ConflictException(request.IsActive ? "The account is already active." : "The account is already deactivated.");
            }

            entity.IsActive = request.IsActive;
            db.SetRowVersion(entity, request.RowVersion);
            await db.SaveWithConcurrencyAsync(token);

            await audit.WriteAsync(new WorkflowAuditEntry(
                request.IsActive ? AdminAuditEvents.UserActivated : AdminAuditEvents.UserDeactivated, null, user.UserId,
                JsonSerializer.Serialize(new { userId, entity.Username })), token);
        }, ct);

        return await reader.ReadAsync(userId, ct);
    }

    public async Task ResetPasswordAsync(long userId, ResetPasswordRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RefuseSelfChange(userId);
        if (AccountRules.PasswordError(request.NewPassword) is { } passwordError)
        {
            throw new ValidationException("newPassword", passwordError);
        }

        await tx.ExecuteAsync(async token =>
        {
            var entity = await LoadAsync(userId, token);
            entity.PasswordHash = Pbkdf2PasswordHasher.Hash(request.NewPassword);
            entity.MustChangePassword = true;
            await db.SaveWithConcurrencyAsync(token);

            // A reset is also how an administrator unlocks a locked-out account.
            await db.LoginSecurities.Where(l => l.Username == entity.Username).ExecuteDeleteAsync(token);

            // The audit row records that a reset happened, never the credential itself.
            await audit.WriteAsync(new WorkflowAuditEntry(
                AdminAuditEvents.PasswordReset, null, user.UserId,
                JsonSerializer.Serialize(new { userId, entity.Username })), token);
        }, ct);
    }

    public async Task<UserDetailDto> SetSignatureAsync(long userId, SetSignatureRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RefuseSelfChange(userId);
        if (!SignatureContentTypes.Contains(request.ContentType, StringComparer.OrdinalIgnoreCase))
        {
            throw new ValidationException("file", "The signature must be a PNG or JPEG image.");
        }

        using var buffer = new MemoryStream();
        await request.Content.CopyToAsync(buffer, ct);
        if (buffer.Length == 0 || buffer.Length > MaxSignatureBytes)
        {
            throw new ValidationException("file", $"The signature image must be between 1 byte and {MaxSignatureBytes / (1024 * 1024)} MB.");
        }

        var bytes = buffer.ToArray();
        await tx.ExecuteAsync(async token =>
        {
            var entity = await LoadAsync(userId, token);
            // A new image is a new consent: it prints only after Finance approves it.
            entity.Signature = bytes;
            entity.SignatureUploadedAt = clock.UtcNow;
            entity.SignatureApprovedAt = null;
            entity.SignatureApprovedByUserId = null;
            await db.SaveWithConcurrencyAsync(token);

            await audit.WriteAsync(new WorkflowAuditEntry(
                AdminAuditEvents.SignatureSet, null, user.UserId,
                JsonSerializer.Serialize(new { userId, fileName = Path.GetFileName(request.FileName), size = bytes.Length })), token);
        }, ct);

        return await reader.ReadAsync(userId, ct);
    }

    public async Task<UserDetailDto> DeleteSignatureAsync(long userId, CancellationToken ct = default)
    {
        RefuseSelfChange(userId);

        await tx.ExecuteAsync(async token =>
        {
            var entity = await LoadAsync(userId, token);
            if (entity.Signature is not { Length: > 0 })
            {
                throw new ConflictException("No signature is on file.");
            }

            // The R47 reads signatures live, so every report this user prepared or approved prints without one from now on.
            entity.Signature = null;
            entity.SignatureUploadedAt = null;
            entity.SignatureApprovedAt = null;
            entity.SignatureApprovedByUserId = null;
            await db.SaveWithConcurrencyAsync(token);

            await audit.WriteAsync(new WorkflowAuditEntry(
                AdminAuditEvents.SignatureDeleted, null, user.UserId,
                JsonSerializer.Serialize(new { userId, entity.Username })), token);
        }, ct);

        return await reader.ReadAsync(userId, ct);
    }

    public async Task<SignatureImageDto> GetSignatureAsync(long userId, CancellationToken ct = default)
    {
        var bytes = await db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.Signature)
            .FirstOrDefaultAsync(ct);
        if (bytes is not { Length: > 0 })
        {
            throw new NotFoundException("No signature is on file.");
        }

        return SignatureImages.ToDto(bytes);
    }

    private void RefuseSelfChange(long targetUserId)
    {
        if (RoleRules.IsSelfChange(user.UserId, targetUserId))
        {
            throw new ForbiddenException("An administrator cannot change their own account. Ask another System Administrator.");
        }
    }

    private async Task<User> LoadAsync(long userId, CancellationToken ct) =>
        await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
        ?? throw new NotFoundException("User not found.");

    private async Task EnsureReferencesAsync(long? departmentId, long? costCenterId, CancellationToken ct)
    {
        if (departmentId is { } d && !await db.Departments.AnyAsync(x => x.Id == d && x.IsActive, ct))
        {
            throw new ValidationException("departmentId", "The department does not exist or is inactive.");
        }

        if (costCenterId is { } c && !await db.CostCenters.AnyAsync(x => x.Id == c && x.IsActive, ct))
        {
            throw new ValidationException("costCenterId", "The cost center does not exist or is inactive.");
        }
    }

    /// <summary>
    /// The other departments as stored (never the main one). A newly named department must be active; one the
    /// account already has stays even if since deactivated, so an ordinary profile save is never blocked by it.
    /// </summary>
    private async Task<List<long>> OtherDepartmentsAsync(IEnumerable<long>? requested, long? mainDepartmentId, IReadOnlyCollection<long> current, CancellationToken ct)
    {
        var ids = MultiDepartmentRules.NormalizeOthers(requested, mainDepartmentId);
        var added = ids.Where(id => !current.Contains(id)).ToList();
        if (added.Count > 0 && await db.Departments.CountAsync(d => added.Contains(d.Id) && d.IsActive, ct) != added.Count)
        {
            throw new ValidationException("otherDepartmentIds", "One of the other departments does not exist or is inactive.");
        }

        return ids;
    }

    /// <summary>The admin picks the ID from the CRM lookup; this catches a stale or typed ID before it is stored.</summary>
    private async Task EnsureCrmEmployeeExistsAsync(string? crmEmployeeId, CancellationToken ct)
    {
        if (crmEmployeeId is not null && await crm.GetAsync(crmEmployeeId, ct) is null)
        {
            throw new ValidationException("crmEmployeeId", "No CRM employee has that ID. Search the CRM and pick the person again.");
        }
    }

    /// <summary>One CRM employee links to one ERFWeb account (also enforced by a unique index).</summary>
    private async Task EnsureCrmLinkFreeAsync(string? crmEmployeeId, long? exceptUserId, CancellationToken ct)
    {
        if (crmEmployeeId is null)
        {
            return;
        }

        var holder = await db.Users.AsNoTracking()
            .Where(u => u.CrmEmployeeId == crmEmployeeId && u.Id != exceptUserId)
            .Select(u => u.Username)
            .FirstOrDefaultAsync(ct);
        if (holder is not null)
        {
            throw new ValidationException("crmEmployeeId", $"That CRM employee is already linked to the account {holder}.");
        }
    }

    private static void ValidateProfile(string? fullName, string? position, string? jobGrade, string? email, string? mobileNo, string? crmEmployeeId, Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            errors["fullName"] = ["Full name is required."];
        }
        else if (fullName.Trim().Length > MaxTextLength)
        {
            errors["fullName"] = [$"Full name must be at most {MaxTextLength} characters."];
        }

        if (position is { Length: > MaxTextLength })
        {
            errors["position"] = [$"Position must be at most {MaxTextLength} characters."];
        }

        if (string.IsNullOrWhiteSpace(jobGrade))
        {
            errors["jobGrade"] = ["Job grade is required."];
        }

        if (!string.IsNullOrWhiteSpace(email) && (email.Length > MaxTextLength || !email.Contains('@')))
        {
            errors["email"] = ["Enter a valid email address."];
        }

        if (mobileNo is { Length: > 32 })
        {
            errors["mobileNo"] = ["Mobile number must be at most 32 characters."];
        }

        if (crmEmployeeId is not null && crmEmployeeId.Trim().Length > MaxCrmEmployeeIdLength)
        {
            errors["crmEmployeeId"] = [$"CRM employee ID must be at most {MaxCrmEmployeeIdLength} characters."];
        }
    }

    /// <summary>One MDMPI.App username links to one ERFWeb account, ignoring case (also enforced by a unique index).</summary>
    private async Task EnsureMdmpiAppLinkFreeAsync(string? mdmpiAppUsername, long? exceptUserId, CancellationToken ct)
    {
        if (mdmpiAppUsername is null)
        {
            return;
        }

        var key = mdmpiAppUsername.ToLowerInvariant();
        var holder = await db.Users.AsNoTracking()
            .Where(u => u.MdmpiAppUsername != null && u.MdmpiAppUsername.ToLower() == key && u.Id != exceptUserId)
            .Select(u => u.Username)
            .FirstOrDefaultAsync(ct);
        if (holder is not null)
        {
            throw new ValidationException("mdmpiAppUsername", $"That MDMPI.App username is already linked to the account {holder}.");
        }
    }

    private static void ValidateMdmpiAppUsername(string? mdmpiAppUsername, Dictionary<string, string[]> errors)
    {
        if (mdmpiAppUsername is not null && mdmpiAppUsername.Trim().Length > MaxMdmpiAppUsernameLength)
        {
            errors["mdmpiAppUsername"] = [$"MDMPI.App username must be at most {MaxMdmpiAppUsernameLength} characters."];
        }
    }

    private static void ValidateReviewedBy(string? reviewedBy, Dictionary<string, string[]> errors)
    {
        if (reviewedBy is not null && reviewedBy.Trim().Length > SystemSettingKeys.R47ReviewedByMaxLength)
        {
            errors["r47ReviewedBy"] = [$"Reviewed by must be at most {SystemSettingKeys.R47ReviewedByMaxLength} characters."];
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static object Snapshot(User u) => new
    {
        u.FullName,
        u.Position,
        u.JobGrade,
        u.Email,
        u.MobileNo,
        u.DepartmentId,
        u.CostCenterId,
        u.WorkWithEnabled,
        u.HasFleetCard,
        u.MultiDepartmentEnabled,
        OtherDepartmentIds = u.OtherDepartmentIds.ToList(),
        u.CrmEmployeeId,
        u.MdmpiAppUsername,
        u.R47ReviewedBy,
    };
}
