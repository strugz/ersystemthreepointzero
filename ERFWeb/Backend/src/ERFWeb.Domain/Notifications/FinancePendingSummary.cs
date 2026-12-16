using System.Globalization;
using System.Text;

namespace ERFWeb.Domain.Notifications;

/// <summary>One fully approved report waiting in the Finance queue, as the summary lists it.</summary>
/// <param name="Link">The report's <c>/open/{id}</c> link, or null when <c>Smtp:AppUrl</c> is not set.</param>
public sealed record FinancePendingItem(string ReferenceNo, string EmployeeName, DateOnly? ApprovedOn, string? Link);

/// <summary>
/// The texts of the one-time summary that tells Finance which fully approved reports still wait for their
/// original receipts (sent from the Rules page for reports approved before Finance got its own approval notice).
/// </summary>
public static class FinancePendingSummary
{
    private const string SmsTail = " See the Finance queue in ERFWeb.";

    /// <summary>One SMS within <see cref="SmsRules.MaxMessageLength"/>: the count, then as many references as fit.</summary>
    public static string Sms(IReadOnlyList<FinancePendingItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var head = $"{Count(items.Count)} waiting for the original receipts";
        var refs = items.Select(i => i.ReferenceNo).ToList();
        for (var shown = refs.Count; shown > 0; shown--)
        {
            var rest = refs.Count - shown;
            var text = $"{head}: {string.Join(", ", refs.Take(shown))}{(rest > 0 ? $" and {rest} more" : "")}.{SmsTail}";
            if (text.Length <= SmsRules.MaxMessageLength)
            {
                return text;
            }
        }

        return $"{head}.{SmsTail}";
    }

    public static string EmailSubject(int count) => $"{Count(count)} waiting in the Finance queue";

    public static string EmailBody(IReadOnlyList<FinancePendingItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var body = new StringBuilder("Good day,\n\nThese fully approved expense reports are in the Finance queue, waiting for the original receipts:\n");
        foreach (var item in items)
        {
            var approved = item.ApprovedOn is { } on ? $", approved {on.ToString("d MMM yyyy", CultureInfo.InvariantCulture)}" : "";
            body.Append(CultureInfo.InvariantCulture, $"\n- {item.ReferenceNo} of {item.EmployeeName}{approved}");
            if (item.Link is not null)
            {
                body.Append(CultureInfo.InvariantCulture, $"\n  {item.Link}");
            }
        }

        return body.Append("\n\nThis is an automated message; please do not reply.").ToString();
    }

    private static string Count(int count) => count == 1 ? "1 fully approved report is" : $"{count} fully approved reports are";
}
