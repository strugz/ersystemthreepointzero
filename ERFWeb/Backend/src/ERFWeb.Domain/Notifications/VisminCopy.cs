namespace ERFWeb.Domain.Notifications;

/// <summary>
/// Who gets a copy (SMS and email, R47 attached, no report link) when a report marked VISMIN is fully approved.
/// Set on the Rules page and stored as one JSON row (<c>Notifications.VisminCopy</c>). A copy only: the approval
/// route is unchanged and the recipients get no access to the report.
/// </summary>
public sealed record VisminCopy
{
    public static readonly VisminCopy Default = new();

    public bool Enabled { get; init; }

    public IReadOnlyList<long> RecipientUserIds { get; init; } = [];
}

public static class VisminCopyRules
{
    public const int MaxRecipients = 10;

    public static IReadOnlyDictionary<string, string> Validate(VisminCopy copy)
    {
        ArgumentNullException.ThrowIfNull(copy);
        var errors = new Dictionary<string, string>();
        var ids = copy.RecipientUserIds ?? [];
        if (ids.Any(id => id <= 0))
        {
            errors["visminCopy.recipientUserIds"] = "Pick an account for every recipient.";
        }
        else if (ids.Distinct().Count() > MaxRecipients)
        {
            errors["visminCopy.recipientUserIds"] = $"Name at most {MaxRecipients} recipients.";
        }
        else if (copy.Enabled && ids.Count == 0)
        {
            errors["visminCopy.recipientUserIds"] = "Add at least one recipient before switching the VISMIN copy on.";
        }

        return errors;
    }

    public static VisminCopy Normalize(VisminCopy copy)
    {
        ArgumentNullException.ThrowIfNull(copy);
        return copy with { RecipientUserIds = (copy.RecipientUserIds ?? []).Distinct().ToList() };
    }

    /// <summary>
    /// Who gets the copy of a fully approved report: none unless it is VISMIN and the copy is on. People who already
    /// hear of the approval (claimant, the approver, signatories) are left out by the caller.
    /// </summary>
    public static IReadOnlyList<long> RecipientsFor(VisminCopy copy, bool isVismin)
    {
        ArgumentNullException.ThrowIfNull(copy);
        return isVismin && copy.Enabled ? copy.RecipientUserIds.Distinct().ToList() : [];
    }
}
