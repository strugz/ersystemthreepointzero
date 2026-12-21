using System.Text.Json;
using ERFWeb.Domain.Notifications;

namespace ERFWeb.Infrastructure.Administration;

/// <summary>The VISMIN copy as stored in <c>app_settings</c> (<c>Notifications.VisminCopy</c>): camelCase JSON of <see cref="VisminCopy"/>.</summary>
internal static class VisminCopyJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(VisminCopy copy) => JsonSerializer.Serialize(copy, Options);

    /// <summary>The stored copy setting, or the default (off) when none is stored or it cannot be read or no longer passes validation.</summary>
    public static VisminCopy Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return VisminCopy.Default;
        }

        try
        {
            var copy = JsonSerializer.Deserialize<VisminCopy>(json, Options);
            return copy is not null && VisminCopyRules.Validate(copy).Count == 0 ? VisminCopyRules.Normalize(copy) : VisminCopy.Default;
        }
        catch (JsonException)
        {
            return VisminCopy.Default;
        }
    }
}
