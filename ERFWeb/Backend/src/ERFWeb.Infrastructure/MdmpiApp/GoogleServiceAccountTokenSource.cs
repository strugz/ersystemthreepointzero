using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ERFWeb.Application.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ERFWeb.Infrastructure.MdmpiApp;

/// <summary>
/// <c>MdmpiAppFirebase</c> in appsettings.json: optional. <see cref="CredentialFile"/> is the path of a Google
/// service-account JSON key (role Cloud Datastore Viewer on the <see cref="ProjectId"/> project), kept on the server
/// outside the release folder and never in git. Without it the user form simply does not prefill from Firebase.
/// </summary>
public sealed class MdmpiAppFirebaseOptions
{
    public const string SectionName = "MdmpiAppFirebase";

    public string ProjectId { get; set; } = "mdmpi-app";

    public string? CredentialFile { get; set; }

    public int TimeoutSeconds { get; set; } = 10;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(CredentialFile) && !string.IsNullOrWhiteSpace(ProjectId);
}

/// <summary>An OAuth access token for Google APIs (Firestore, read-only scope).</summary>
public interface IGoogleAccessTokenSource
{
    Task<string> GetTokenAsync(CancellationToken ct);
}

/// <summary>
/// Gets a Firestore access token from a service-account key with the standard OAuth 2.0 JWT-bearer grant: an RS256
/// assertion signed with the key's private key, exchanged at the key's <c>token_uri</c>. Built on .NET's own RSA, so
/// no Google package is needed. The token is cached until 5 minutes before it expires. Logs only the step and the
/// HTTP status or exception type: never the key, the assertion or the token.
/// </summary>
public sealed class GoogleServiceAccountTokenSource(
    IHttpClientFactory httpFactory,
    IOptions<MdmpiAppFirebaseOptions> options,
    TimeProvider time,
    ILogger<GoogleServiceAccountTokenSource> logger) : IGoogleAccessTokenSource, IDisposable
{
    public const string HttpClientName = "google-oauth";
    public const string Scope = "https://www.googleapis.com/auth/datastore";

    private static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan AssertionLifetime = TimeSpan.FromHours(1);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private ServiceAccountKey? _key;
    private string? _token;
    private DateTimeOffset _expiresAt;

    public async Task<string> GetTokenAsync(CancellationToken ct)
    {
        if (_token is { } cached && time.GetUtcNow() < _expiresAt - RefreshMargin)
        {
            return cached;
        }

        await _gate.WaitAsync(ct);
        try
        {
            if (_token is { } fresh && time.GetUtcNow() < _expiresAt - RefreshMargin)
            {
                return fresh;
            }

            var key = _key ??= LoadKey();
            var now = time.GetUtcNow();
            string assertion;
            try
            {
                assertion = CreateAssertion(key, now);
            }
            catch (Exception ex) when (ex is CryptographicException or ArgumentException)
            {
                _key = null;
                logger.LogWarning("The MDMPI.App Firebase key could not sign ({Error}).", ex.GetType().Name);
                throw new ServiceUnavailableException("MDMPI.App's Firebase is not set up on the server.", "mdmpi_app_firebase_not_configured");
            }

            using var http = httpFactory.CreateClient(HttpClientName);
            http.Timeout = TimeSpan.FromSeconds(Math.Max(1, options.Value.TimeoutSeconds));
            TokenResponse? response;
            try
            {
                using var result = await http.PostAsync(
                    key.TokenUri,
                    new FormUrlEncodedContent(new Dictionary<string, string>
                    {
                        ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                        ["assertion"] = assertion,
                    }),
                    ct);
                if (!result.IsSuccessStatusCode)
                {
                    logger.LogWarning("Google refused the Firestore token request (HTTP {Status}).", (int)result.StatusCode);
                    throw Unavailable();
                }

                response = await result.Content.ReadFromJsonAsync<TokenResponse>(ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
            {
                logger.LogWarning("Google did not answer the Firestore token request ({Error}).", ex.GetType().Name);
                throw Unavailable();
            }

            if (string.IsNullOrEmpty(response?.AccessToken))
            {
                logger.LogWarning("Google answered the Firestore token request without a token.");
                throw Unavailable();
            }

            _token = response.AccessToken;
            _expiresAt = now.AddSeconds(response.ExpiresIn > 0 ? response.ExpiresIn : 3600);
            return _token;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>The signed JWT-bearer assertion: header.claims.signature, each base64url.</summary>
    public static string CreateAssertion(ServiceAccountKey key, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(key);
        var header = new Dictionary<string, string> { ["alg"] = "RS256", ["typ"] = "JWT" };
        if (!string.IsNullOrEmpty(key.PrivateKeyId))
        {
            header["kid"] = key.PrivateKeyId;
        }

        var claims = new Dictionary<string, object>
        {
            ["iss"] = key.ClientEmail,
            ["scope"] = Scope,
            ["aud"] = key.TokenUri,
            ["iat"] = now.ToUnixTimeSeconds(),
            ["exp"] = now.Add(AssertionLifetime).ToUnixTimeSeconds(),
        };

        var unsigned = $"{Base64Url(JsonSerializer.SerializeToUtf8Bytes(header))}.{Base64Url(JsonSerializer.SerializeToUtf8Bytes(claims))}";
        using var rsa = RSA.Create();
        rsa.ImportFromPem(key.PrivateKey);
        var signature = rsa.SignData(Encoding.ASCII.GetBytes(unsigned), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{unsigned}.{Base64Url(signature)}";
    }

    public void Dispose() => _gate.Dispose();

    private ServiceAccountKey LoadKey()
    {
        var path = options.Value.CredentialFile;
        try
        {
            var key = JsonSerializer.Deserialize<ServiceAccountKey>(File.ReadAllText(path!));
            if (key is null
                || string.IsNullOrWhiteSpace(key.ClientEmail)
                || string.IsNullOrWhiteSpace(key.PrivateKey)
                || !Uri.TryCreate(key.TokenUri, UriKind.Absolute, out var tokenUri)
                || tokenUri.Scheme != Uri.UriSchemeHttps)
            {
                throw new JsonException("Not a service-account key.");
            }

            return key;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            // Only the type: the message can carry the path.
            logger.LogWarning("The MDMPI.App Firebase key file could not be read ({Error}).", ex.GetType().Name);
            throw new ServiceUnavailableException("MDMPI.App's Firebase is not set up on the server.", "mdmpi_app_firebase_not_configured");
        }
    }

    private static ServiceUnavailableException Unavailable() =>
        new("MDMPI.App's Firebase could not be reached.", "mdmpi_app_firebase_unavailable");

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);
}

/// <summary>The fields ERFWeb uses from a Google service-account JSON key.</summary>
public sealed record ServiceAccountKey(
    [property: JsonPropertyName("client_email")] string ClientEmail,
    [property: JsonPropertyName("private_key")] string PrivateKey,
    [property: JsonPropertyName("private_key_id")] string? PrivateKeyId,
    [property: JsonPropertyName("token_uri")] string TokenUri);
