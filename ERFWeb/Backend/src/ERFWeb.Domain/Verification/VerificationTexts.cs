using System.Globalization;
using ERFWeb.Domain.Expenses;

namespace ERFWeb.Domain.Verification;

/// <summary>The line a finding is about, as its notice names it.</summary>
public sealed record VerifiedLine(ExpenseCategory Category, DateOnly Date, string? Particulars, decimal TotalAmount);

/// <summary>
/// The notice text of a verification finding, sent to the requester, the claimant and Finance. It names the
/// line and quotes the verifier's remarks last, so an SMS that must be shortened loses the end of the remarks
/// and never the line or the next step.
/// </summary>
public static class VerificationTexts
{
    public const int MaxParticularsLength = 50;

    public static string Finding(VerificationFinding finding, string verifierName, VerifiedLine line, string? note)
    {
        ArgumentNullException.ThrowIfNull(line);
        var verifier = string.IsNullOrWhiteSpace(verifierName) ? "the Expense Verifier" : verifierName.Trim();
        var head = finding switch
        {
            VerificationFinding.NotVerified => $"Not verified by {verifier}",
            VerificationFinding.VerifiedWithNote => $"Verified with a note by {verifier}",
            _ => $"Verified by {verifier}",
        };
        var next = finding == VerificationFinding.NotVerified ? " Finance will refer it to the Level 2 Signatory." : string.Empty;
        var remarks = string.IsNullOrWhiteSpace(note) ? string.Empty : $" Remarks: \"{note.Trim()}\"";
        return $"{head}: {Describe(line)}.{next}{remarks}";
    }

    /// <summary><c>Vehicle emergency purchase "Flat tire - Vios - ABC 1234" (18 Dec 2026, PHP 2,500.00)</c>.</summary>
    private static string Describe(VerifiedLine line)
    {
        var name = CategoryDocumentRules.CategoryName(line.Category);
        var particulars = line.Particulars?.Trim();
        if (particulars is { Length: > MaxParticularsLength })
        {
            // Plain dots: "…" is not in the GSM-7 SMS alphabet.
            particulars = particulars[..(MaxParticularsLength - 3)].TrimEnd() + "...";
        }

        var quoted = string.IsNullOrEmpty(particulars) ? string.Empty : $" \"{particulars}\"";
        var date = line.Date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
        var amount = line.TotalAmount.ToString("N2", CultureInfo.InvariantCulture);
        return $"{name}{quoted} ({date}, PHP {amount})";
    }
}
