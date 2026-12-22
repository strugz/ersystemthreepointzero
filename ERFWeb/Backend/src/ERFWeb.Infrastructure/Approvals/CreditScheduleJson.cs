using System.Text.Json;
using System.Text.Json.Serialization;
using ERFWeb.Domain.Expenses;

namespace ERFWeb.Infrastructure.Approvals;

/// <summary>
/// The credit schedule as stored in <c>app_settings</c> (<c>Finance.CreditSchedule</c>): camelCase JSON of
/// <see cref="CreditSchedule"/>, enums by name. A property missing from the stored JSON keeps its default.
/// </summary>
internal static class CreditScheduleJson
{
    public const string Key = "Finance.CreditSchedule";

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Serialize(CreditSchedule schedule) => JsonSerializer.Serialize(schedule, Options);

    /// <summary>The stored schedule, or null when it cannot be read or no longer passes validation.</summary>
    public static CreditSchedule? Parse(string json)
    {
        try
        {
            var schedule = JsonSerializer.Deserialize<CreditSchedule>(json, Options);
            return schedule is not null && CreditScheduleRules.Validate(schedule).Count == 0 ? schedule : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
