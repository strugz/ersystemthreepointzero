using System.Globalization;

namespace ERFWeb.Domain.Reporting;

/// <summary>
/// One fare leg as the R47 prints it. Mode is the fare mode name, the typed mode for "Others", or a Toll leg's
/// expressway; InvoiceOrNo is a Toll leg's own Invoice/OR no.
/// </summary>
public sealed record R47FareLeg(string? From, string? To, string? Mode, decimal Fare, string? InvoiceOrNo = null);

/// <summary>
/// Fare legs on the R47, as the desktop's one-line-per-fare particulars did. When the legs split the line's
/// total exactly, each leg is its own row with its fare in the amount columns ("Taxi: base → LRT Gil Puyat",
/// 200.00). Otherwise the line's row keeps the amounts and each leg is a text row under it with its fare in
/// brackets, so the R47 totals never depend on fares that do not add up.
/// </summary>
public static class R47FareLegs
{
    /// <summary>
    /// The legs replace the line's row only when every fare is above 0, they add up to the line total
    /// (multiplier included) and the line has no VAT, which would otherwise need a row of its own.
    /// </summary>
    public static bool SplitsTotal(R47Line line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var legs = line.FareLegs ?? [];
        return legs.Count > 0
            && line.VatAmount == 0
            && legs.All(l => l.Fare > 0)
            && legs.Sum(l => l.Fare) == line.TotalAmount;
    }

    /// <summary>The leg's row text; the fare in brackets when <paramref name="withFare"/> and it is not 0.</summary>
    public static string Text(R47FareLeg leg, bool withFare = true)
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

        if (!withFare || leg.Fare == 0)
        {
            return text;
        }

        var fare = "₱" + leg.Fare.ToString("N2", CultureInfo.InvariantCulture);
        return text.Length == 0 ? fare : $"{text} ({fare})";
    }
}
