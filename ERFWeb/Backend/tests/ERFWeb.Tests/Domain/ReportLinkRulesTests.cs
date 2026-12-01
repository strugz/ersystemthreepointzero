using ERFWeb.Domain.Notifications;
using Xunit;

namespace ERFWeb.Tests.Domain;

public class ReportLinkRulesTests
{
    private static readonly Guid ReportId = Guid.Parse("3f2b8c1e-6a4d-4f0e-9b7a-2c1d5e6f7a8b");

    [Theory]
    [InlineData("https://erf.example.test", "https://erf.example.test/open/3f2b8c1e-6a4d-4f0e-9b7a-2c1d5e6f7a8b")]
    [InlineData(" https://erf.example.test/ ", "https://erf.example.test/open/3f2b8c1e-6a4d-4f0e-9b7a-2c1d5e6f7a8b")]
    [InlineData("https://host.example.test/erfweb/", "https://host.example.test/erfweb/open/3f2b8c1e-6a4d-4f0e-9b7a-2c1d5e6f7a8b")]
    [InlineData("http://localhost:5179", "http://localhost:5179/open/3f2b8c1e-6a4d-4f0e-9b7a-2c1d5e6f7a8b")]
    public void OpenUrl_PointsAtTheOpenPage(string appUrl, string expected) =>
        Assert.Equal(expected, ReportLinkRules.OpenUrl(appUrl, ReportId));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("erf.example.test")]
    [InlineData("http://erf.example.test")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://erf.example.test/?a=1")]
    [InlineData("https://erf.example.test/#x")]
    [InlineData("https://user:pass@erf.example.test")]
    public void OpenUrl_IsNullWithoutAUsableAddress(string? appUrl) =>
        Assert.Null(ReportLinkRules.OpenUrl(appUrl, ReportId));

    [Fact]
    public void OpenUrl_IsNullForAnEmptyReportId() =>
        Assert.Null(ReportLinkRules.OpenUrl("https://erf.example.test", Guid.Empty));
}
