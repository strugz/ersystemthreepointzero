using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.MdmpiApp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ERFWeb.Infrastructure.MdmpiApp;

/// <summary>
/// Reads one user record from MDMPI.App's Firestore <c>Users</c> collection (the mobile app's sign-in users) through
/// the Firestore REST API, asking only for <c>FirstName</c>, <c>LastName</c>, <c>Email</c> and <c>PhoneNumber</c>.
/// The username must match exactly, as MDMPI.App files Collection activity under it; anything but one match is
/// "not found". Logs only the HTTP status or exception type: never the username, the values or the token.
/// </summary>
public sealed class FirebaseUserDirectory(
    HttpClient http,
    IGoogleAccessTokenSource tokens,
    IOptions<MdmpiAppFirebaseOptions> options,
    ILogger<FirebaseUserDirectory> logger) : IMdmpiAppUserDirectory
{
    private const int MaxUsernameLength = 50;
    private static readonly string[] Fields = ["FirstName", "LastName", "Email", "PhoneNumber"];

    public async Task<MdmpiAppUserProfileDto?> GetAsync(string username, CancellationToken ct = default)
    {
        var settings = options.Value;
        if (!settings.IsConfigured)
        {
            throw new ServiceUnavailableException("MDMPI.App's Firebase is not set up on the server.", "mdmpi_app_firebase_not_configured");
        }

        var name = username?.Trim() ?? string.Empty;
        if (name.Length == 0 || name.Length > MaxUsernameLength)
        {
            return null;
        }

        var token = await tokens.GetTokenAsync(ct);
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://firestore.googleapis.com/v1/projects/{Uri.EscapeDataString(settings.ProjectId)}/databases/(default)/documents:runQuery")
        {
            Content = JsonContent.Create(Query(name)),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Firestore refused the MDMPI.App user lookup (HTTP {Status}).", (int)response.StatusCode);
                throw Unavailable();
            }

            using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            return Map(body.RootElement);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning("Firestore did not answer the MDMPI.App user lookup ({Error}).", ex.GetType().Name);
            throw Unavailable();
        }
    }

    /// <summary>The structured query: Users where Username == <paramref name="username"/>, four fields, at most two.</summary>
    public static object Query(string username) => new
    {
        structuredQuery = new
        {
            select = new { fields = Fields.Select(f => new { fieldPath = f }).ToArray() },
            from = new[] { new { collectionId = "Users" } },
            where = new
            {
                fieldFilter = new
                {
                    field = new { fieldPath = "Username" },
                    op = "EQUAL",
                    value = new { stringValue = username },
                },
            },
            limit = 2,
        },
    };

    /// <summary>
    /// runQuery answers an array of results; those with a <c>document</c> are matches. Exactly one match is a profile.
    /// </summary>
    public static MdmpiAppUserProfileDto? Map(JsonElement results)
    {
        if (results.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("Not a runQuery answer.");
        }

        var documents = results.EnumerateArray()
            .Where(r => r.ValueKind == JsonValueKind.Object && r.TryGetProperty("document", out _))
            .Select(r => r.GetProperty("document"))
            .ToList();
        if (documents.Count != 1 || !documents[0].TryGetProperty("fields", out var fields))
        {
            return null;
        }

        var fullName = string.Join(' ', new[] { Text(fields, "FirstName"), Text(fields, "LastName") }.Where(t => t is not null));
        return new MdmpiAppUserProfileDto(
            fullName.Length > 0 ? fullName : null,
            Text(fields, "PhoneNumber"),
            Text(fields, "Email"));
    }

    /// <summary>A field's text; Firestore may hold a phone number as an integer.</summary>
    private static string? Text(JsonElement fields, string name)
    {
        if (!fields.TryGetProperty(name, out var value))
        {
            return null;
        }

        var text = value.TryGetProperty("stringValue", out var s) ? s.GetString()
            : value.TryGetProperty("integerValue", out var i) ? i.ToString()
            : null;
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static ServiceUnavailableException Unavailable() =>
        new("MDMPI.App's Firebase could not be reached.", "mdmpi_app_firebase_unavailable");
}
