using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ERFWeb.Application.Common;
using ERFWeb.Infrastructure.MdmpiApp;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ERFWeb.Tests.MdmpiApp;

/// <summary>Uses a throwaway RSA key made in the test; no real Google key is involved.</summary>
public sealed class GoogleServiceAccountTokenSourceTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 1, 0, 0, TimeSpan.Zero);
    private readonly RSA _rsa = RSA.Create(2048);
    private readonly string _keyFile = Path.Combine(Path.GetTempPath(), $"erfweb-test-key-{Guid.NewGuid():N}.json");

    public GoogleServiceAccountTokenSourceTests()
    {
        File.WriteAllText(_keyFile, JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["type"] = "service_account",
            ["client_email"] = "erfweb-reader@example.iam.gserviceaccount.com",
            ["private_key"] = _rsa.ExportPkcs8PrivateKeyPem(),
            ["private_key_id"] = "kid-1",
            ["token_uri"] = "https://oauth2.example.test/token",
        }));
    }

    [Fact]
    public void CreateAssertion_HasTheGoogleClaims_AndVerifiesWithThePublicKey()
    {
        var key = new ServiceAccountKey("svc@example.test", _rsa.ExportPkcs8PrivateKeyPem(), "kid-1", "https://oauth2.example.test/token");

        var parts = GoogleServiceAccountTokenSource.CreateAssertion(key, Now).Split('.');

        Assert.Equal(3, parts.Length);
        using var header = JsonDocument.Parse(FromBase64Url(parts[0]));
        Assert.Equal("RS256", header.RootElement.GetProperty("alg").GetString());
        Assert.Equal("kid-1", header.RootElement.GetProperty("kid").GetString());
        using var claims = JsonDocument.Parse(FromBase64Url(parts[1]));
        Assert.Equal("svc@example.test", claims.RootElement.GetProperty("iss").GetString());
        Assert.Equal(GoogleServiceAccountTokenSource.Scope, claims.RootElement.GetProperty("scope").GetString());
        Assert.Equal("https://oauth2.example.test/token", claims.RootElement.GetProperty("aud").GetString());
        Assert.Equal(Now.ToUnixTimeSeconds(), claims.RootElement.GetProperty("iat").GetInt64());
        Assert.Equal(Now.AddHours(1).ToUnixTimeSeconds(), claims.RootElement.GetProperty("exp").GetInt64());
        Assert.True(_rsa.VerifyData(
            Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"), FromBase64Url(parts[2]), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
    }

    [Fact]
    public async Task GetTokenAsync_PostsTheJwtBearerGrant_AndCachesTheToken()
    {
        var handler = new TokenHandler(HttpStatusCode.OK, """{"access_token":"tok-1","expires_in":3600,"token_type":"Bearer"}""");
        var clock = new FixedClock { UtcNow = Now };
        using var source = Create(handler, clock);

        Assert.Equal("tok-1", await source.GetTokenAsync(CancellationToken.None));
        clock.UtcNow = Now.AddMinutes(50);
        Assert.Equal("tok-1", await source.GetTokenAsync(CancellationToken.None));

        Assert.Equal(1, handler.Calls);
        Assert.Equal("https://oauth2.example.test/token", handler.Uri?.AbsoluteUri);
        Assert.Contains("grant_type=urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Ajwt-bearer", handler.Body);
        Assert.Contains("assertion=", handler.Body);
    }

    [Fact]
    public async Task GetTokenAsync_AsksAgain_WithinFiveMinutesOfExpiry()
    {
        var handler = new TokenHandler(HttpStatusCode.OK, """{"access_token":"tok-1","expires_in":3600}""");
        var clock = new FixedClock { UtcNow = Now };
        using var source = Create(handler, clock);

        await source.GetTokenAsync(CancellationToken.None);
        clock.UtcNow = Now.AddMinutes(56);
        await source.GetTokenAsync(CancellationToken.None);

        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task GetTokenAsync_Answers503_WhenGoogleRefuses()
    {
        using var source = Create(new TokenHandler(HttpStatusCode.BadRequest, """{"error":"invalid_grant"}"""), new FixedClock { UtcNow = Now });

        var ex = await Assert.ThrowsAsync<ServiceUnavailableException>(() => source.GetTokenAsync(CancellationToken.None));
        Assert.Equal("mdmpi_app_firebase_unavailable", ex.Code);
    }

    [Fact]
    public async Task GetTokenAsync_SaysNotConfigured_WhenTheKeyFileIsMissing()
    {
        using var source = new GoogleServiceAccountTokenSource(
            new Factory(new TokenHandler(HttpStatusCode.OK, "{}")),
            Options.Create(new MdmpiAppFirebaseOptions { CredentialFile = _keyFile + ".missing" }),
            new FixedClock { UtcNow = Now },
            NullLogger<GoogleServiceAccountTokenSource>.Instance);

        var ex = await Assert.ThrowsAsync<ServiceUnavailableException>(() => source.GetTokenAsync(CancellationToken.None));
        Assert.Equal("mdmpi_app_firebase_not_configured", ex.Code);
    }

    public void Dispose()
    {
        _rsa.Dispose();
        File.Delete(_keyFile);
    }

    private GoogleServiceAccountTokenSource Create(TokenHandler handler, TimeProvider clock) =>
        new(new Factory(handler), Options.Create(new MdmpiAppFirebaseOptions { CredentialFile = _keyFile }), clock, NullLogger<GoogleServiceAccountTokenSource>.Instance);

    private static byte[] FromBase64Url(string value)
    {
        var s = value.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(s.PadRight(s.Length + ((4 - (s.Length % 4)) % 4), '='));
    }

    private sealed class FixedClock : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; }

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }

    private sealed class Factory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class TokenHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public Uri? Uri { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Uri = request.RequestUri;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
}
