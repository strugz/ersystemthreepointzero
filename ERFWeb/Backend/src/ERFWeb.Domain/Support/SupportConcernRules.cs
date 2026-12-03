namespace ERFWeb.Domain.Support;

/// <summary>What a Contact IMS concern is about; the Rules page routes each category to its recipients.</summary>
public enum ConcernCategory
{
    SignIn,
    Error,
    RatesAndRules,
    ReportStuck,
    Other,
}

public enum ConcernStatus
{
    Open,
    Closed,
}

/// <summary>One account that receives concerns: by SMS, by email, or both, for some or all categories.</summary>
public sealed record SupportRecipient
{
    public long UserId { get; init; }

    public bool Sms { get; init; } = true;

    public bool Email { get; init; } = true;

    /// <summary>Empty: every category.</summary>
    public IReadOnlyList<ConcernCategory> Categories { get; init; } = [];
}

/// <summary>
/// Contact IMS as the System Administrator sets it on the Rules page, stored as one JSON row
/// (<c>Support.ConcernRouting</c>). Every property has a default, so JSON saved before a property existed still loads.
/// </summary>
public sealed record SupportConcernRouting
{
    public static readonly SupportConcernRouting Default = new();

    /// <summary>Off: the Contact IMS form is hidden and refused; existing concerns stay readable.</summary>
    public bool Enabled { get; init; }

    public IReadOnlyList<SupportRecipient> Recipients { get; init; } = [];

    /// <summary>Send the sender an "IMS received your concern" SMS and email.</summary>
    public bool ConfirmToSender { get; init; } = true;

    /// <summary>Concerns one user may send in 24 hours, so nobody floods the SMS modem.</summary>
    public int DailyLimitPerUser { get; init; } = 5;

    /// <summary>Shown on the form and the sign-in page; an office line, not a personal mobile.</summary>
    public string OfficePhone { get; init; } = string.Empty;

    public string OfficeHours { get; init; } = string.Empty;
}

public static class SupportConcernRoutingRules
{
    public const int MaxRecipients = 10;
    public const int MinDailyLimit = 1;
    public const int MaxDailyLimit = 20;
    public const int MaxOfficePhoneLength = 40;
    public const int MaxOfficeHoursLength = 80;

    /// <summary>Errors keyed by the Rules page field (<c>supportConcerns.*</c>); empty when the routing can be saved.</summary>
    public static IReadOnlyDictionary<string, string> Validate(SupportConcernRouting routing)
    {
        ArgumentNullException.ThrowIfNull(routing);
        var errors = new Dictionary<string, string>();
        var recipients = routing.Recipients ?? [];

        if (recipients.Count > MaxRecipients)
        {
            errors["supportConcerns.recipients"] = $"Pick at most {MaxRecipients} recipients.";
        }
        else if (recipients.Any(r => r is null || r.UserId <= 0))
        {
            errors["supportConcerns.recipients"] = "Pick an account for every recipient.";
        }
        else if (recipients.Select(r => r.UserId).Distinct().Count() != recipients.Count)
        {
            errors["supportConcerns.recipients"] = "Each account can be a recipient once.";
        }
        else if (recipients.Any(r => !r.Sms && !r.Email))
        {
            errors["supportConcerns.recipients"] = "Tick SMS, Email or both for every recipient.";
        }
        else if (recipients.Any(r => (r.Categories ?? []).Any(c => !Enum.IsDefined(c))))
        {
            errors["supportConcerns.recipients"] = "Choose the categories from the list.";
        }
        else if (routing.Enabled && recipients.Count == 0)
        {
            errors["supportConcerns.recipients"] = "Add at least one recipient before switching Contact IMS on.";
        }

        if (routing.DailyLimitPerUser is < MinDailyLimit or > MaxDailyLimit)
        {
            errors["supportConcerns.dailyLimitPerUser"] = $"Enter {MinDailyLimit} to {MaxDailyLimit} concerns.";
        }

        if ((routing.OfficePhone ?? string.Empty).Trim().Length > MaxOfficePhoneLength)
        {
            errors["supportConcerns.officePhone"] = $"The office phone must be at most {MaxOfficePhoneLength} characters.";
        }

        if ((routing.OfficeHours ?? string.Empty).Trim().Length > MaxOfficeHoursLength)
        {
            errors["supportConcerns.officeHours"] = $"The office hours must be at most {MaxOfficeHoursLength} characters.";
        }

        return errors;
    }

    /// <summary>Trimmed texts and each recipient's categories without repeats (all of them = every category).</summary>
    public static SupportConcernRouting Normalize(SupportConcernRouting routing)
    {
        ArgumentNullException.ThrowIfNull(routing);
        var all = Enum.GetValues<ConcernCategory>();
        return routing with
        {
            Recipients = (routing.Recipients ?? []).Select(r =>
            {
                var categories = (r.Categories ?? []).Distinct().Order().ToList();
                return r with { Categories = categories.Count == all.Length ? [] : categories };
            }).ToList(),
            OfficePhone = (routing.OfficePhone ?? string.Empty).Trim(),
            OfficeHours = (routing.OfficeHours ?? string.Empty).Trim(),
        };
    }

    /// <summary>The recipients a concern of this category goes to.</summary>
    public static IReadOnlyList<SupportRecipient> RecipientsFor(SupportConcernRouting routing, ConcernCategory category)
    {
        ArgumentNullException.ThrowIfNull(routing);
        return routing.Recipients.Where(r => r.Categories.Count == 0 || r.Categories.Contains(category)).ToList();
    }

    /// <summary>The categories this user answers; null when they are not a recipient.</summary>
    public static IReadOnlyList<ConcernCategory>? CategoriesOf(SupportConcernRouting routing, long userId)
    {
        ArgumentNullException.ThrowIfNull(routing);
        var rows = routing.Recipients.Where(r => r.UserId == userId).ToList();
        if (rows.Count == 0)
        {
            return null;
        }

        return rows.Any(r => r.Categories.Count == 0)
            ? Enum.GetValues<ConcernCategory>()
            : rows.SelectMany(r => r.Categories).Distinct().ToList();
    }
}

public static class SupportConcernRules
{
    public const string ReferencePrefix = "SUP";
    public const int MaxSubjectLength = 120;
    public const int MaxMessageLength = 2000;
    public const int MaxPageLength = 200;
    public const int MaxAppVersionLength = 40;

    /// <summary><c>SUP-2026-000012</c>: the row id under the year it was sent (Philippine time).</summary>
    public static string ReferenceNo(long id, int year) => $"{ReferencePrefix}-{year}-{id:D6}";

    public static string CategoryLabel(ConcernCategory category) => category switch
    {
        ConcernCategory.SignIn => "Sign-in or account",
        ConcernCategory.Error => "Error or problem",
        ConcernCategory.RatesAndRules => "Rates and rules",
        ConcernCategory.ReportStuck => "Report stuck",
        _ => "Other",
    };

    /// <summary>Errors keyed by field; empty when the concern can be sent.</summary>
    public static IReadOnlyDictionary<string, string> Validate(ConcernCategory category, string? subject, string? message)
    {
        var errors = new Dictionary<string, string>();
        if (!Enum.IsDefined(category))
        {
            errors["category"] = "Choose what the concern is about.";
        }

        var s = subject?.Trim() ?? string.Empty;
        if (s.Length == 0)
        {
            errors["subject"] = "Enter a short subject.";
        }
        else if (s.Length > MaxSubjectLength)
        {
            errors["subject"] = $"The subject must be at most {MaxSubjectLength} characters.";
        }

        if (MessageError(message) is { } messageError)
        {
            errors["message"] = messageError;
        }

        return errors;
    }

    /// <summary>Null when the text (a concern or a reply) can be sent; otherwise why not.</summary>
    public static string? MessageError(string? message)
    {
        var m = message?.Trim() ?? string.Empty;
        if (m.Length == 0)
        {
            return "Enter the message.";
        }

        return m.Length > MaxMessageLength ? $"The message must be at most {MaxMessageLength} characters." : null;
    }

    /// <summary>The text cut to <paramref name="max"/> characters (null when blank).</summary>
    public static string? Clip(string? value, int max)
    {
        var v = value?.Trim();
        return string.IsNullOrEmpty(v) ? null : v.Length > max ? v[..max] : v;
    }

    /// <summary>Whether one more concern is allowed after <paramref name="sentLast24Hours"/>.</summary>
    public static bool CanSubmit(int sentLast24Hours, int dailyLimit) => sentLast24Hours < dailyLimit;
}
