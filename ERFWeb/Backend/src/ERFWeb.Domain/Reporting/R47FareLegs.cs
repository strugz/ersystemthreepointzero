using System.Globalization;

namespace ERFWeb.Domain.Reporting;

/// <summary>One fare leg as the R47 prints it. Mode is the fare mode name, or the typed mode for "Others".</summary>
public sealed record R47FareLeg(string? From, string? To, string? Mode, decimal Fare);

/// <summary>
/// Fare legs print in the Particulars cell after the line's own text, as the desktop's
/// "From To To (Fare)" particulars did: "Transportation: base → cgh (Taxi); cgh → office (Jeep ₱40.00)".
/// A leg's fare prints only when it is not 0; the line's amount columns stay the total.
/// </summary>
public static class R47FareLegs
{
    public static string Particulars(string? particulars, IReadOnlyList<R47FareLeg> legs)
    {
        ArgumentNullException.ThrowIfNull(legs);
        var text = particulars?.Trim() ?? string.Empty;
        var printed = legs.Select(Leg).Where(l => l.Length > 0).ToList();
        if (printed.Count == 0)
        {
            return text;
        }

        var route = string.Join("; ", printed);
        return text.Length == 0 ? route : $"{text}: {route}";
    }

    private static string Leg(R47FareLeg leg)
    {
        var from = leg.From?.Trim();
        var to = leg.To?.Trim();
        var route = string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to)
            ? from + to
            : $"{from} → {to}";

        var details = new List<string>(2);
        if (!string.IsNullOrWhiteSpace(leg.Mode))
        {
            details.Add(leg.Mode.Trim());
        }

        if (leg.Fare != 0)
        {
            details.Add("₱" + leg.Fare.ToString("N2", CultureInfo.InvariantCulture));
        }

        var detail = string.Join(" ", details);
        return (route, detail) switch
        {
            ("", "") => string.Empty,
            ("", _) => detail,
            (_, "") => route,
            _ => $"{route} ({detail})",
        };
    }
}
