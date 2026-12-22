using System.Globalization;
using System.Text.Json;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Administration;
using ERFWeb.Domain.Administration;
using ERFWeb.Domain.Authentication;
using ERFWeb.Domain.Expenses;
using ERFWeb.Domain.Notifications;
using ERFWeb.Domain.Reporting;
using ERFWeb.Domain.Scope;
using ERFWeb.Domain.Support;
using ERFWeb.Infrastructure.Persistence;
using ERFWeb.Infrastructure.Reporting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ERFWeb.Infrastructure.Administration;

/// <summary>Keys of the rows in <c>app_settings</c>, with their defaults.</summary>
public static class SystemSettingKeys
{
    public const string Level2ThresholdAmount = "Workflow.Level2ThresholdAmount";
    public const string Level2AlwaysRequired = "Workflow.Level2AlwaysRequired";
    public const string SlaDaysLevel1 = "Workflow.SlaDaysLevel1";
    public const string SlaDaysLevel2 = "Workflow.SlaDaysLevel2";
    public const string EscalationAfterDays = "Workflow.EscalationAfterDays";
    public const string FilingCutoffDays = "Business.FilingCutoffDays";
    public const string ReceiptRequiredAboveAmount = "Business.ReceiptRequiredAboveAmount";
    public const string CoolingPeriodDays = "Business.CoolingPeriodDays";
    public const string EmailNotificationsEnabled = "Notifications.EmailEnabled";
    public const string SmsNotificationsEnabled = "Notifications.SmsEnabled";
    public const string NotificationFromAddress = "Notifications.FromAddress";
    public const string EmailDomains = "Accounts.EmailDomains";
    public const string R47ReviewedBy = "Reports.R47ReviewedBy";
    public const string R47SignatureMode = "Reports.R47SignatureMode";
    public const string LoginMaxFailedAttempts = "Security.LoginMaxFailedAttempts";
    public const string LoginLockoutMinutes = "Security.LoginLockoutMinutes";

    /// <summary>Reports charged to another department (<see cref="MultiDepartmentSettings"/>).</summary>
    public const string MultiDepartmentByName = "Workflow.MultiDepartmentByName";
    public const string MultiDepartmentRates = "Workflow.MultiDepartmentRates";

    /// <summary>The Finance rules, one JSON row (<see cref="FinanceRuleSet"/>).</summary>
    public const string FinanceRules = "Business.FinanceRules";

    /// <summary>Contact IMS, one JSON row (<see cref="SupportConcernRouting"/>).</summary>
    public const string SupportConcernRouting = "Support.ConcernRouting";

    /// <summary>The copy of fully approved VISMIN reports, one JSON row (<see cref="VisminCopy"/>).</summary>
    public const string VisminCopy = "Notifications.VisminCopy";

    // The R47 format (Rules page). No built-in defaults: a key never saved falls back to the server's
    // R47Report settings in appsettings.json, so they are not in Defaults.
    public const string R47Engine = "Reports.R47Engine";
    public const string R47CompanyName = "Reports.R47CompanyName";
    public const string R47CompanyShortName = "Reports.R47CompanyShortName";
    public const string R47Title = "Reports.R47Title";
    public const string R47DocumentCode = "Reports.R47DocumentCode";
    public const string R47EffectivityDate = "Reports.R47EffectivityDate";
    public const string R47RevisionNo = "Reports.R47RevisionNo";

    public static readonly IReadOnlyList<string> R47FormatKeys =
        [R47Engine, R47CompanyName, R47CompanyShortName, R47Title, R47DocumentCode, R47EffectivityDate, R47RevisionNo];

    /// <summary>Longest REVIEWED BY text that still fits the R47 signatory line.</summary>
    public const int R47ReviewedByMaxLength = 60;

    public static readonly IReadOnlyDictionary<string, string> Defaults = new Dictionary<string, string>
    {
        [Level2ThresholdAmount] = "0",
        [Level2AlwaysRequired] = "true",
        [SlaDaysLevel1] = "3",
        [SlaDaysLevel2] = "3",
        [EscalationAfterDays] = "3",
        [FilingCutoffDays] = "0",
        [ReceiptRequiredAboveAmount] = "0",
        [CoolingPeriodDays] = AccountRules.DefaultCoolingPeriodDays.ToString(CultureInfo.InvariantCulture),
        [EmailNotificationsEnabled] = "false",
        [SmsNotificationsEnabled] = "false",
        [NotificationFromAddress] = "",
        [EmailDomains] = EmailDomainRules.DefaultDomain,
        [R47ReviewedBy] = "FINANCE",

        // Signature images keep printing (now watermarked) until the administrator chooses status only.
        [R47SignatureMode] = nameof(Domain.Reporting.R47SignatureMode.ESignature),
        [LoginMaxFailedAttempts] = LoginLockoutPolicy.Default.MaxFailedAttempts.ToString(CultureInfo.InvariantCulture),
        [LoginLockoutMinutes] = LoginLockoutPolicy.Default.LockoutMinutes.ToString(CultureInfo.InvariantCulture),
        [FinanceRules] = FinanceRulesJson.Serialize(FinanceRuleSet.Default),
        [MultiDepartmentByName] = MultiDepartmentSettings.Default.ByName.ToString(),
        [MultiDepartmentRates] = MultiDepartmentSettings.Default.Rates.ToString(),
        [SupportConcernRouting] = SupportConcernRoutingJson.Serialize(Domain.Support.SupportConcernRouting.Default),
        [VisminCopy] = VisminCopyJson.Serialize(Domain.Notifications.VisminCopy.Default),
    };
}

/// <summary>
/// Workflow, business, and notification rules stored as key/value rows so the System
/// Administrator can change them without a deployment. Missing rows fall back to defaults,
/// so the application starts on a database that predates the table contents.
/// </summary>
public sealed class SystemSettingsService(
    ErfDbContext db,
    ICurrentUser user,
    IClock clock,
    ITransactionRunner tx,
    IWorkflowAuditWriter audit,
    IOptions<R47ReportOptions> r47Options) : ISystemSettingsService
{
    public async Task<SystemSettingsDto> GetAsync(CancellationToken ct = default)
    {
        var rows = await db.AppSettings.AsNoTracking().ToListAsync(ct);
        var values = rows.ToDictionary(r => r.Key, r => r.Value, StringComparer.Ordinal);

        var latest = rows.OrderByDescending(r => r.UpdatedAt).FirstOrDefault();
        string? updatedByName = null;
        if (latest?.UpdatedByUserId is { } updatedBy)
        {
            updatedByName = await db.Users.AsNoTracking().Where(u => u.Id == updatedBy).Select(u => u.FullName).FirstOrDefaultAsync(ct);
        }

        return new SystemSettingsDto(
            Decimal(values, SystemSettingKeys.Level2ThresholdAmount),
            Bool(values, SystemSettingKeys.Level2AlwaysRequired),
            Int(values, SystemSettingKeys.SlaDaysLevel1),
            Int(values, SystemSettingKeys.SlaDaysLevel2),
            Int(values, SystemSettingKeys.EscalationAfterDays),
            Int(values, SystemSettingKeys.FilingCutoffDays),
            Decimal(values, SystemSettingKeys.ReceiptRequiredAboveAmount),
            Int(values, SystemSettingKeys.CoolingPeriodDays),
            Bool(values, SystemSettingKeys.EmailNotificationsEnabled),
            Bool(values, SystemSettingKeys.SmsNotificationsEnabled),
            Text(values, SystemSettingKeys.NotificationFromAddress),
            latest?.UpdatedAt,
            updatedByName,
            EmailDomainRules.Parse(Raw(values, SystemSettingKeys.EmailDomains)),
            Text(values, SystemSettingKeys.R47ReviewedBy) ?? SystemSettingKeys.Defaults[SystemSettingKeys.R47ReviewedBy],
            R47Signatures.ParseMode(Raw(values, SystemSettingKeys.R47SignatureMode)),
            FormatFrom(values),
            Int(values, SystemSettingKeys.LoginMaxFailedAttempts),
            Int(values, SystemSettingKeys.LoginLockoutMinutes),
            FinanceRulesJson.Parse(Raw(values, SystemSettingKeys.FinanceRules)),
            MultiDepartmentFrom(values),
            SupportConcernRoutingJson.Parse(Raw(values, SystemSettingKeys.SupportConcernRouting)),
            VisminCopyJson.Parse(Raw(values, SystemSettingKeys.VisminCopy)));
    }

    public async Task<SystemSettingsDto> UpdateAsync(UpdateSystemSettingsRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        Validate(request);

        var incoming = new Dictionary<string, string>
        {
            [SystemSettingKeys.Level2ThresholdAmount] = request.Level2ThresholdAmount.ToString(CultureInfo.InvariantCulture),
            [SystemSettingKeys.Level2AlwaysRequired] = request.Level2AlwaysRequired ? "true" : "false",
            [SystemSettingKeys.SlaDaysLevel1] = request.SlaDaysLevel1.ToString(CultureInfo.InvariantCulture),
            [SystemSettingKeys.SlaDaysLevel2] = request.SlaDaysLevel2.ToString(CultureInfo.InvariantCulture),
            [SystemSettingKeys.EscalationAfterDays] = request.EscalationAfterDays.ToString(CultureInfo.InvariantCulture),
            [SystemSettingKeys.FilingCutoffDays] = request.FilingCutoffDays.ToString(CultureInfo.InvariantCulture),
            [SystemSettingKeys.ReceiptRequiredAboveAmount] = request.ReceiptRequiredAboveAmount.ToString(CultureInfo.InvariantCulture),
            [SystemSettingKeys.CoolingPeriodDays] = request.CoolingPeriodDays.ToString(CultureInfo.InvariantCulture),
            [SystemSettingKeys.EmailNotificationsEnabled] = request.EmailNotificationsEnabled ? "true" : "false",
            [SystemSettingKeys.SmsNotificationsEnabled] = request.SmsNotificationsEnabled ? "true" : "false",
            [SystemSettingKeys.NotificationFromAddress] = request.NotificationFromAddress?.Trim() ?? string.Empty,
        };

        // A client that predates the domain list sends none; leave the stored list as it is.
        if (request.EmailDomains is not null)
        {
            incoming[SystemSettingKeys.EmailDomains] = EmailDomainRules.Format(EmailDomainRules.Normalize(request.EmailDomains).Domains);
        }

        // Likewise a client that predates the R47 REVIEWED BY rule sends none.
        if (request.R47ReviewedBy is not null)
        {
            incoming[SystemSettingKeys.R47ReviewedBy] = request.R47ReviewedBy.Trim();
        }

        // And one that predates the R47 signature rule.
        if (request.R47SignatureMode is { } signatureMode)
        {
            incoming[SystemSettingKeys.R47SignatureMode] = signatureMode.ToString();
        }

        // And one that predates the R47 format. Saving stores every value, so the R47 then follows the
        // Rules page rather than appsettings.json.
        if (request.R47Format is { } format)
        {
            var f = R47FormatRules.Normalize(format);
            incoming[SystemSettingKeys.R47Engine] = f.Engine.ToString();
            incoming[SystemSettingKeys.R47CompanyName] = f.CompanyName;
            incoming[SystemSettingKeys.R47CompanyShortName] = f.CompanyShortName;
            incoming[SystemSettingKeys.R47Title] = f.Title;
            incoming[SystemSettingKeys.R47DocumentCode] = f.DocumentCode;
            incoming[SystemSettingKeys.R47EffectivityDate] = f.EffectivityDate;
            incoming[SystemSettingKeys.R47RevisionNo] = f.RevisionNo;
        }

        // And one that predates the sign-in lockout rule.
        if (request.LoginMaxFailedAttempts is { } attempts)
        {
            incoming[SystemSettingKeys.LoginMaxFailedAttempts] = attempts.ToString(CultureInfo.InvariantCulture);
        }

        if (request.LoginLockoutMinutes is { } minutes)
        {
            incoming[SystemSettingKeys.LoginLockoutMinutes] = minutes.ToString(CultureInfo.InvariantCulture);
        }

        // And one that predates the Finance rules.
        if (request.FinanceRules is { } financeRules)
        {
            incoming[SystemSettingKeys.FinanceRules] = FinanceRulesJson.Serialize(financeRules with
            {
                CutoffTime = financeRules.CutoffTime.Trim(),
                FleetCardGasReasons = FleetCardRules.NormalizeReasons(financeRules.FleetCardGasReasons),
            });
        }

        // And one that predates the multi-department rules.
        if (request.MultiDepartment is { } multiDepartment)
        {
            incoming[SystemSettingKeys.MultiDepartmentByName] = multiDepartment.ByName.ToString();
            incoming[SystemSettingKeys.MultiDepartmentRates] = multiDepartment.Rates.ToString();
        }

        // And one that predates Contact IMS. Every recipient must be an existing account.
        if (request.SupportConcerns is { } supportConcerns)
        {
            var routing = SupportConcernRoutingRules.Normalize(supportConcerns);
            var ids = routing.Recipients.Select(r => r.UserId).ToList();
            if (ids.Count > 0 && await db.Users.CountAsync(u => ids.Contains(u.Id), ct) != ids.Count)
            {
                throw new ValidationException("supportConcerns.recipients", "A recipient's account no longer exists; pick another.");
            }

            incoming[SystemSettingKeys.SupportConcernRouting] = SupportConcernRoutingJson.Serialize(routing);
        }

        // And one that predates the VISMIN copy. Every employee listed must be an existing account.
        if (request.VisminCopy is { } visminCopy)
        {
            var copy = VisminCopyRules.Normalize(visminCopy);
            var ids = copy.SenderUserIds;
            if (ids.Count > 0 && await db.Users.CountAsync(u => ids.Contains(u.Id), ct) != ids.Count)
            {
                throw new ValidationException("visminCopy.senderUserIds", "An employee's account no longer exists; pick another.");
            }

            incoming[SystemSettingKeys.VisminCopy] = VisminCopyJson.Serialize(copy);
        }

        await tx.ExecuteAsync(async token =>
        {
            var existing = await db.AppSettings.ToDictionaryAsync(r => r.Key, token);
            var changes = new Dictionary<string, object>();
            var now = clock.UtcNow;

            foreach (var (key, value) in incoming)
            {
                if (existing.TryGetValue(key, out var row))
                {
                    if (row.Value == value)
                    {
                        continue;
                    }

                    changes[key] = new { from = row.Value, to = value };
                    row.Value = value;
                    row.UpdatedByUserId = user.UserId;
                    row.UpdatedAt = now;
                }
                else
                {
                    var previous = Fallback(key);
                    if (previous == value)
                    {
                        // Unchanged from the default: still persist it so the row exists, but do not report a change.
                        db.AppSettings.Add(new AppSetting { Key = key, Value = value, UpdatedByUserId = user.UserId, UpdatedAt = now });
                        continue;
                    }

                    changes[key] = new { from = previous, to = value };
                    db.AppSettings.Add(new AppSetting { Key = key, Value = value, UpdatedByUserId = user.UserId, UpdatedAt = now });
                }
            }

            await db.SaveChangesAsync(token);
            if (changes.Count > 0)
            {
                await audit.WriteAsync(new WorkflowAuditEntry(
                    AdminAuditEvents.SettingsChanged, null, user.UserId, JsonSerializer.Serialize(changes)), token);
            }
        }, ct);

        return await GetAsync(ct);
    }

    public async Task<int> GetCoolingPeriodDaysAsync(CancellationToken ct = default)
    {
        var value = await db.AppSettings.AsNoTracking()
            .Where(s => s.Key == SystemSettingKeys.CoolingPeriodDays)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(ct);
        return value is not null && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var days) && days >= 0
            ? days
            : AccountRules.DefaultCoolingPeriodDays;
    }

    public async Task<R47SignatureMode> GetR47SignatureModeAsync(CancellationToken ct = default)
    {
        var value = await db.AppSettings.AsNoTracking()
            .Where(s => s.Key == SystemSettingKeys.R47SignatureMode)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(ct);
        return R47Signatures.ParseMode(value);
    }

    public async Task<R47Format> GetR47FormatAsync(CancellationToken ct = default)
    {
        var values = await db.AppSettings.AsNoTracking()
            .Where(s => SystemSettingKeys.R47FormatKeys.Contains(s.Key))
            .ToDictionaryAsync(s => s.Key, s => s.Value, StringComparer.Ordinal, ct);
        return FormatFrom(values);
    }

    public async Task<LoginLockoutPolicy> GetLoginLockoutPolicyAsync(CancellationToken ct = default)
    {
        var values = await db.AppSettings.AsNoTracking()
            .Where(s => s.Key == SystemSettingKeys.LoginMaxFailedAttempts || s.Key == SystemSettingKeys.LoginLockoutMinutes)
            .ToDictionaryAsync(s => s.Key, s => s.Value, StringComparer.Ordinal, ct);

        int? Saved(string key) =>
            values.TryGetValue(key, out var v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? i : null;

        return LoginLockoutRules.Parse(Saved(SystemSettingKeys.LoginMaxFailedAttempts), Saved(SystemSettingKeys.LoginLockoutMinutes));
    }

    public async Task<FinanceRuleSet> GetFinanceRulesAsync(CancellationToken ct = default)
    {
        var value = await db.AppSettings.AsNoTracking()
            .Where(s => s.Key == SystemSettingKeys.FinanceRules)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(ct);
        return FinanceRulesJson.Parse(value);
    }

    public async Task<MultiDepartmentSettings> GetMultiDepartmentSettingsAsync(CancellationToken ct = default)
    {
        var values = await db.AppSettings.AsNoTracking()
            .Where(s => s.Key == SystemSettingKeys.MultiDepartmentByName || s.Key == SystemSettingKeys.MultiDepartmentRates)
            .ToDictionaryAsync(s => s.Key, s => s.Value, StringComparer.Ordinal, ct);
        return MultiDepartmentFrom(values);
    }

    public async Task<SupportConcernRouting> GetSupportConcernRoutingAsync(CancellationToken ct = default)
    {
        var value = await db.AppSettings.AsNoTracking()
            .Where(s => s.Key == SystemSettingKeys.SupportConcernRouting)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(ct);
        return SupportConcernRoutingJson.Parse(value);
    }

    public async Task<VisminCopy> GetVisminCopyAsync(CancellationToken ct = default)
    {
        var value = await db.AppSettings.AsNoTracking()
            .Where(s => s.Key == SystemSettingKeys.VisminCopy)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(ct);
        return VisminCopyJson.Parse(value);
    }

    /// <summary>The saved multi-department rules; a value never saved or unknown is the default.</summary>
    private static MultiDepartmentSettings MultiDepartmentFrom(IReadOnlyDictionary<string, string> values) =>
        new(
            Enum.TryParse<MultiDepartmentByName>(values.GetValueOrDefault(SystemSettingKeys.MultiDepartmentByName), out var byName) && Enum.IsDefined(byName)
                ? byName
                : MultiDepartmentSettings.Default.ByName,
            Enum.TryParse<MultiDepartmentRates>(values.GetValueOrDefault(SystemSettingKeys.MultiDepartmentRates), out var rates) && Enum.IsDefined(rates)
                ? rates
                : MultiDepartmentSettings.Default.Rates);

    /// <summary>The saved R47 format; each value never saved (or blank, or an unknown engine) is the server's.</summary>
    private R47Format FormatFrom(IReadOnlyDictionary<string, string> values)
    {
        var server = r47Options.Value.DefaultFormat();
        string Saved(string key, string fallback) =>
            values.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v : fallback;

        return new R47Format(
            R47FormatRules.ParseEngine(values.GetValueOrDefault(SystemSettingKeys.R47Engine)) ?? server.Engine,
            Saved(SystemSettingKeys.R47CompanyName, server.CompanyName),
            Saved(SystemSettingKeys.R47CompanyShortName, server.CompanyShortName),
            Saved(SystemSettingKeys.R47Title, server.Title),
            Saved(SystemSettingKeys.R47DocumentCode, server.DocumentCode),
            Saved(SystemSettingKeys.R47EffectivityDate, server.EffectivityDate),
            Saved(SystemSettingKeys.R47RevisionNo, server.RevisionNo));
    }

    /// <summary>What a key reads as before its row exists: the built-in default, or for the R47 format the server's value.</summary>
    private string? Fallback(string key)
    {
        if (SystemSettingKeys.Defaults.TryGetValue(key, out var d))
        {
            return d;
        }

        var server = r47Options.Value.DefaultFormat();
        return key switch
        {
            SystemSettingKeys.R47Engine => server.Engine.ToString(),
            SystemSettingKeys.R47CompanyName => server.CompanyName,
            SystemSettingKeys.R47CompanyShortName => server.CompanyShortName,
            SystemSettingKeys.R47Title => server.Title,
            SystemSettingKeys.R47DocumentCode => server.DocumentCode,
            SystemSettingKeys.R47EffectivityDate => server.EffectivityDate,
            SystemSettingKeys.R47RevisionNo => server.RevisionNo,
            _ => null,
        };
    }

    private static void Validate(UpdateSystemSettingsRequest r)
    {
        var errors = new Dictionary<string, string[]>();
        if (r.Level2ThresholdAmount < 0) errors["level2ThresholdAmount"] = ["The threshold cannot be negative."];
        if (r.SlaDaysLevel1 < 0 || r.SlaDaysLevel1 > 365) errors["slaDaysLevel1"] = ["Enter 0 to 365 days."];
        if (r.SlaDaysLevel2 < 0 || r.SlaDaysLevel2 > 365) errors["slaDaysLevel2"] = ["Enter 0 to 365 days."];
        if (r.EscalationAfterDays < 0 || r.EscalationAfterDays > 365) errors["escalationAfterDays"] = ["Enter 0 to 365 days."];
        if (r.FilingCutoffDays < 0 || r.FilingCutoffDays > 365) errors["filingCutoffDays"] = ["Enter 0 to 365 days (0 disables the cut-off)."];
        if (r.ReceiptRequiredAboveAmount < 0) errors["receiptRequiredAboveAmount"] = ["The amount cannot be negative."];
        if (r.CoolingPeriodDays < 0 || r.CoolingPeriodDays > 90) errors["coolingPeriodDays"] = ["Enter 0 to 90 days (0 disables the cooling period)."];
        if (r.R47SignatureMode is { } mode && !Enum.IsDefined(mode))
        {
            errors["r47SignatureMode"] = ["Choose E-signature or Status only."];
        }

        if (r.LoginMaxFailedAttempts is not null || r.LoginLockoutMinutes is not null)
        {
            var defaults = LoginLockoutPolicy.Default;
            foreach (var (field, message) in LoginLockoutRules.Validate(
                r.LoginMaxFailedAttempts ?? defaults.MaxFailedAttempts, r.LoginLockoutMinutes ?? defaults.LockoutMinutes))
            {
                errors[field] = [message];
            }
        }

        if (r.FinanceRules is { } financeRules)
        {
            foreach (var (field, message) in FinanceRuleSetRules.Validate(financeRules))
            {
                errors[field] = [message];
            }
        }

        if (r.SupportConcerns is { } supportConcerns)
        {
            foreach (var (field, message) in SupportConcernRoutingRules.Validate(supportConcerns))
            {
                errors[field] = [message];
            }
        }

        if (r.VisminCopy is { } visminCopy)
        {
            foreach (var (field, message) in VisminCopyRules.Validate(visminCopy))
            {
                errors[field] = [message];
            }
        }

        if (r.MultiDepartment is { } multiDepartment)
        {
            if (!Enum.IsDefined(multiDepartment.ByName))
            {
                errors["multiDepartment.byName"] = ["Choose who signs a report charged to another department."];
            }

            if (!Enum.IsDefined(multiDepartment.Rates))
            {
                errors["multiDepartment.rates"] = ["Choose which department's rates apply."];
            }
        }

        if (r.R47Format is { } format)
        {
            foreach (var (field, message) in R47FormatRules.Validate(format))
            {
                errors[field] = [message];
            }
        }

        if (!string.IsNullOrWhiteSpace(r.NotificationFromAddress) && (r.NotificationFromAddress.Length > 200 || !r.NotificationFromAddress.Contains('@')))
        {
            errors["notificationFromAddress"] = ["Enter a valid sender email address."];
        }

        if (r.EmailDomains is not null && EmailDomainRules.Normalize(r.EmailDomains).Error is { } domainError)
        {
            errors["emailDomains"] = [domainError];
        }

        if (r.R47ReviewedBy is not null && (string.IsNullOrWhiteSpace(r.R47ReviewedBy) || r.R47ReviewedBy.Trim().Length > SystemSettingKeys.R47ReviewedByMaxLength))
        {
            errors["r47ReviewedBy"] = [$"Enter who reviews the report, up to {SystemSettingKeys.R47ReviewedByMaxLength} characters."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }

    private static string Raw(IReadOnlyDictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var v) ? v : SystemSettingKeys.Defaults[key];

    private static decimal Decimal(IReadOnlyDictionary<string, string> values, string key) =>
        decimal.TryParse(Raw(values, key), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;

    private static int Int(IReadOnlyDictionary<string, string> values, string key) =>
        int.TryParse(Raw(values, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? i : 0;

    private static bool Bool(IReadOnlyDictionary<string, string> values, string key) =>
        string.Equals(Raw(values, key), "true", StringComparison.OrdinalIgnoreCase);

    private static string? Text(IReadOnlyDictionary<string, string> values, string key)
    {
        var v = Raw(values, key);
        return string.IsNullOrWhiteSpace(v) ? null : v;
    }
}
