using System.Net;
using System.Text;
using System.Text.Json;
using ERFWeb.Application.Common;
using ERFWeb.Infrastructure.MdmpiApp;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ERFWeb.Tests.MdmpiApp;

public class FirebaseUserDirectoryTests
{
    private static readonly MdmpiAppFirebaseOptions Configured = new() { ProjectId = "mdmpi-app", CredentialFile = "key.json" };

    private const string OneUser = """
        [{"document":{"name":"projects/mdmpi-app/databases/(default)/documents/Users/u1",
          "fields":{"FirstName":{"stringValue":" Juan "},"LastName":{"stringValue":"Dela Cruz"},
                    "Email":{"stringValue":"juan@example.test"},"PhoneNumber":{"stringValue":"+639170000000"}}},
          "readTime":"2026-12-10T00:00:00Z"}]
        """;

    [Fact]
    public async Task GetAsync_AsksForTheExactUsernameAndFourFields_WithTheToken()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, OneUser);

        var profile = await Create(handler, Configured).GetAsync(" jdcruz ");

        Assert.Equal("https://firestore.googleapis.com/v1/projects/mdmpi-app/databases/(default)/documents:runQuery", handler.Uri?.AbsoluteUri);
        Assert.Equal("Bearer test-token", handler.Authorization);
        using var body = JsonDocument.Parse(handler.Body!);
        var query = body.RootElement.GetProperty("structuredQuery");
        Assert.Equal("Users", query.GetProperty("from")[0].GetProperty("collectionId").GetString());
        var filter = query.GetProperty("where").GetProperty("fieldFilter");
        Assert.Equal("Username", filter.GetProperty("field").GetProperty("fieldPath").GetString());
        Assert.Equal("EQUAL", filter.GetProperty("op").GetString());
        Assert.Equal("jdcruz", filter.GetProperty("value").GetProperty("stringValue").GetString());
        Assert.Equal(
            ["FirstName", "LastName", "Email", "PhoneNumber"],
            query.GetProperty("select").GetProperty("fields").EnumerateArray().Select(f => f.GetProperty("fieldPath").GetString()));
        Assert.Equal(2, query.GetProperty("limit").GetInt32());

        Assert.NotNull(profile);
        Assert.Equal("Juan Dela Cruz", profile.FullName);
        Assert.Equal("+639170000000", profile.MobileNo);
        Assert.Equal("juan@example.test", profile.Email);
    }

    [Fact]
    public void Map_ReadsAPhoneStoredAsANumber_AndLeavesMissingFieldsNull()
    {
        using var json = JsonDocument.Parse("""[{"document":{"fields":{"FirstName":{"stringValue":"Ana"},"PhoneNumber":{"integerValue":"9170000000"}}}}]""");

        var profile = FirebaseUserDirectory.Map(json.RootElement);

        Assert.NotNull(profile);
        Assert.Equal("Ana", profile.FullName);
        Assert.Equal("9170000000", profile.MobileNo);
        Assert.Null(profile.Email);
    }

    [Theory]
    [InlineData("""[{"readTime":"2026-12-10T00:00:00Z"}]""")]
    [InlineData("""[{"document":{"fields":{}}},{"document":{"fields":{}}}]""")]
    public async Task GetAsync_IsNull_UnlessExactlyOneUserMatches(string answer)
    {
        Assert.Null(await Create(new RecordingHandler(HttpStatusCode.OK, answer), Configured).GetAsync("jdcruz"));
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task GetAsync_Answers503_WhenFirestoreRefuses(HttpStatusCode status)
    {
        var ex = await Assert.ThrowsAsync<ServiceUnavailableException>(() => Create(new RecordingHandler(status), Configured).GetAsync("jdcruz"));
        Assert.Equal("mdmpi_app_firebase_unavailable", ex.Code);
    }

    [Fact]
    public async Task GetAsync_Answers503_WhenNotConfigured_WithoutCallingAnything()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, OneUser);

        var ex = await Assert.ThrowsAsync<ServiceUnavailableException>(() => Create(handler, new MdmpiAppFirebaseOptions()).GetAsync("jdcruz"));

        Assert.Equal("mdmpi_app_firebase_not_configured", ex.Code);
        Assert.Null(handler.Uri);
    }

    private static FirebaseUserDirectory Create(RecordingHandler handler, MdmpiAppFirebaseOptions options) =>
        new(new HttpClient(handler), new FixedToken(), Options.Create(options), NullLogger<FirebaseUserDirectory>.Instance);

    private sealed class FixedToken : IGoogleAccessTokenSource
    {
        public Task<string> GetTokenAsync(CancellationToken ct) => Task.FromResult("test-token");
    }

    private sealed class RecordingHandler(HttpStatusCode status = HttpStatusCode.OK, string body = "") : HttpMessageHandler
    {
        public Uri? Uri { get; private set; }
        public string? Authorization { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Uri = request.RequestUri;
            Authorization = request.Headers.Authorization?.ToString();
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
}
