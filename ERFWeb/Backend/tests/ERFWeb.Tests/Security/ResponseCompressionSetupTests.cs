using ERFWeb.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.ResponseCompression;
using Xunit;

namespace ERFWeb.Tests.Security;

public class ResponseCompressionSetupTests
{
    [Theory]
    [InlineData("/api/auth/antiforgery")]
    [InlineData("/api/auth/login")]
    [InlineData("/api/auth/me")]
    [InlineData("/API/Auth/me")]
    public void Auth_endpoints_are_never_compressed(string path) =>
        Assert.False(ResponseCompressionSetup.ShouldCompress(new PathString(path)));

    [Theory]
    [InlineData("/api/reports")]
    [InlineData("/api/lookups/fare-modes")]
    [InlineData("/api/authority")]
    public void Other_endpoints_are_compressed(string path) =>
        Assert.True(ResponseCompressionSetup.ShouldCompress(new PathString(path)));

    [Fact]
    public void Compresses_json_problems_and_csv_over_https_but_not_pdfs()
    {
        var options = new ResponseCompressionOptions();
        ResponseCompressionSetup.Configure(options);

        Assert.True(options.EnableForHttps);
        Assert.Contains("application/json", options.MimeTypes);
        Assert.Contains("application/problem+json", options.MimeTypes);
        Assert.Contains("text/csv", options.MimeTypes);
        Assert.DoesNotContain("application/pdf", options.MimeTypes);
    }
}
