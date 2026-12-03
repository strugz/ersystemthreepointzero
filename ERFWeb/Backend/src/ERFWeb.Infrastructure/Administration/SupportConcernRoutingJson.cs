using System.Text.Json;
using System.Text.Json.Serialization;
using ERFWeb.Domain.Support;

namespace ERFWeb.Infrastructure.Administration;

/// <summary>
/// Contact IMS as stored in <c>app_settings</c> (<c>Support.ConcernRouting</c>): camelCase JSON of
/// <see cref="SupportConcernRouting"/>, enums by name. A property missing from the stored JSON keeps its default.
/// </summary>
internal static class SupportConcernRoutingJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Serialize(SupportConcernRouting routing) => JsonSerializer.Serialize(routing, Options);

    /// <summary>The stored routing, or the default (off) when none is stored or it cannot be read or no longer passes validation.</summary>
    public static SupportConcernRouting Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return SupportConcernRouting.Default;
        }

        try
        {
            var routing = JsonSerializer.Deserialize<SupportConcernRouting>(json, Options);
            return routing is not null && SupportConcernRoutingRules.Validate(routing).Count == 0
                ? SupportConcernRoutingRules.Normalize(routing)
                : SupportConcernRouting.Default;
        }
        catch (JsonException)
        {
            return SupportConcernRouting.Default;
        }
    }
}
