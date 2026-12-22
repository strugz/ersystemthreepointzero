namespace ERFWeb.Domain.Notifications;

/// <summary>
/// Whether employees may send a copy (SMS and email, R47 attached, no report link) of a VISMIN report when it is fully
/// approved, and which employees may. Set on the Rules page and stored as one JSON row
/// (<c>Notifications.VisminCopy</c>). The employee picks who gets the copy on the report. A copy only: the approval
/// route is unchanged and the recipients get no access to the report.
/// </summary>
public sealed record VisminCopy
{
    public static readonly VisminCopy Default = new();

    public bool Enabled { get; init; }

    /// <summary>The employees who may send a copy of their own reports.</summary>
    public IReadOnlyList<long> SenderUserIds { get; init; } = [];
}

public static class VisminCopyRules
{
    public const int MaxSenders = 200;

    /// <summary>Per report.</summary>
    public const int MaxRecipients = 10;

    public static IReadOnlyDictionary<string, string> Validate(VisminCopy copy)
    {
        ArgumentNullException.ThrowIfNull(copy);
        var errors = new Dictionary<string, string>();
        var ids = copy.SenderUserIds ?? [];
        if (ids.Any(id => id <= 0))
        {
            errors["visminCopy.senderUserIds"] = "Pick an account for every employee.";
        }
        else if (ids.Distinct().Count() > MaxSenders)
        {
            errors["visminCopy.senderUserIds"] = $"Name at most {MaxSenders} employees.";
        }
        else if (copy.Enabled && ids.Count == 0)
        {
            errors["visminCopy.senderUserIds"] = "Add at least one employee before switching the VISMIN copy on.";
        }

        return errors;
    }

    public static VisminCopy Normalize(VisminCopy copy)
    {
        ArgumentNullException.ThrowIfNull(copy);
        return copy with { SenderUserIds = (copy.SenderUserIds ?? []).Distinct().ToList() };
    }

    public static bool CanSend(VisminCopy copy, long employeeUserId)
    {
        ArgumentNullException.ThrowIfNull(copy);
        return copy.Enabled && copy.SenderUserIds.Contains(employeeUserId);
    }

    /// <summary>What is wrong with the recipients picked on a VISMIN report; null when they are fine.</summary>
    public static string? RecipientsProblem(long employeeUserId, IReadOnlyCollection<long> recipientUserIds)
    {
        ArgumentNullException.ThrowIfNull(recipientUserIds);
        if (recipientUserIds.Count == 0)
        {
            return "Pick at least one person to get the copy, or turn VISMIN report off.";
        }

        if (recipientUserIds.Contains(employeeUserId))
        {
            return "Pick someone other than yourself.";
        }

        return recipientUserIds.Distinct().Count() > MaxRecipients ? $"Pick at most {MaxRecipients} people." : null;
    }

    /// <summary>
    /// Who gets the copy of a fully approved report: the people its employee picked, while the copy is on and the
    /// employee may send one. People who already hear of the approval (claimant, the approver, signatories) are left
    /// out by the caller.
    /// </summary>
    public static IReadOnlyList<long> RecipientsFor(VisminCopy copy, long employeeUserId, bool isVismin, IReadOnlyList<long> pickedUserIds)
    {
        ArgumentNullException.ThrowIfNull(pickedUserIds);
        return isVismin && CanSend(copy, employeeUserId) ? pickedUserIds.Distinct().ToList() : [];
    }
}
