using System.Globalization;

namespace ERFWeb.Domain.Reporting;

/// <summary>One fare leg as the R47 prints it. Mode is the fare mode name, or the typed mode for "Others".</summary>
public sealed record R47FareLeg(string? From, string? To, string? Mode, decimal Fare);

/// <summary>
/// Each fare leg prints as its own text row under its Transportation line, as the desktop's
/// "From To To (Fare)" particulars did: "Taxi: base → LRT Gil Puyat (₱200.00)".
/// A leg's fare prints only when it is not 0; the line's row keeps the amounts.
/// </summary>
public static class R47FareLegs
{
    /// <summary>The leg's row text; empty when the leg has nothing to print.</summary>
    public static string Text(R47FareLeg leg)
    {
        ArgumentNullException.ThrowIfNull(leg);
        var from = leg.From?.Trim();
        var to = leg.To?.Trim();
        var route = string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to)
            ? from + to
            : $"{from} → {to}";

        var mode = leg.Mode?.Trim() ?? string.Empty;
        var text = (mode, route) switch
        {
            ("", _) => route,
            (_, "") => mode,
            _ => $"{mode}: {route}",
        };

        if (leg.Fare == 0)
        {
            return text;
        }

        var fare = "₱" + leg.Fare.ToString("N2", CultureInfo.InvariantCulture);
        return text.Length == 0 ? fare : $"{text} ({fare})";
    }
}
