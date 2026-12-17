using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ERFWeb.Domain.Support;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ERFWeb.Infrastructure.Support;

/// <summary>
/// FWMS's IMS Internal Support TTP endpoint, bound from the <c>FwmsTtp</c> section of appsettings.json (gitignored,
/// so the key never reaches a tracked file). Optional: without a URL and key nothing is sent to FWMS.
/// </summary>
public sealed class FwmsTtpOptions
{
    public const string SectionName = "FwmsTtp";

    /// <summary>Full endpoint URL, e.g. https://host/sr/servicettp/internal.</summary>
    public string? Url { get; set; }

    public string? ApiKey { get; set; }

    public string ApiKeyHeaderName { get; set; } = "X-Api-Key";

    /// <summary>The close request waits for this call, so keep it short; a timeout is retried by the hourly job.</summary>
    public int TimeoutSeconds { get; set; } = 10;

    public bool IsConfigured =>
        Uri.TryCreate(Url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && !string.IsNullOrWhiteSpace(ApiKey)
        && !string.IsNullOrWhiteSpace(ApiKeyHeaderName);
}

/// <summary>FWMS's answer: the HTTP status (null when there was none), on 200 the TTP no., on 400/422 its code and field.</summary>
public sealed record FwmsTtpResult(int? HttpStatus, string? TtpNo, string? Code = null, string? Field = null)
{
    public bool Recorded => HttpStatus == (int)HttpStatusCode.OK && !string.IsNullOrWhiteSpace(TtpNo);
}

/// <summary>Posts one closed concern to FWMS. Never throws; logs only the HTTP status, never the body or the key.</summary>
public sealed class FwmsTtpClient(HttpClient http, IOptions<FwmsTtpOptions> options, ILogger<FwmsTtpClient> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public bool IsConfigured => options.Value.IsConfigured;

    public async Task<FwmsTtpResult> SendAsync(FwmsTtpPayload payload, CancellationToken ct)
    {
        var o = options.Value;
        using var request = new HttpRequestMessage(HttpMethod.Post, o.Url) { Content = JsonContent.Create(payload, options: Json) };
        request.Headers.TryAddWithoutValidation(o.ApiKeyHeaderName, o.ApiKey);
        request.Headers.Accept.ParseAdd("application/json");
        try
        {
            using var response = await http.SendAsync(request, ct);
            var status = (int)response.StatusCode;
            if (response.StatusCode != HttpStatusCode.OK)
            {
                logger.LogWarning("FWMS refused the TTP (HTTP {Status}).", status);
                if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity)
                {
                    var refusal = await ReadRefusalAsync(response, ct);
                    return new FwmsTtpResult(status, null, refusal?.Code, refusal?.Field);
                }

                return new FwmsTtpResult(status, null);
            }

            var body = await response.Content.ReadFromJsonAsync<TtpAnswer>(Json, ct);
            return new FwmsTtpResult(status, body?.TtpNo?.Trim());
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            // Only the exception type is logged; its message can carry the request URL.
            logger.LogWarning("FWMS did not answer the TTP call ({Error}).", ex.GetType().Name);
            return new FwmsTtpResult(null, null);
        }
    }

    private static async Task<Refusal?> ReadRefusalAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<Refusal>(Json, ct);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return null;
        }
    }

    private sealed record TtpAnswer(string? TtpNo);

    private sealed record Refusal(string? Code, string? Field);
}
