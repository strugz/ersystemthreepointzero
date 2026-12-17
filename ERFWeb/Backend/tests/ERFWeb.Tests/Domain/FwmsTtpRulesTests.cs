using ERFWeb.Domain.Support;
using Xunit;

namespace ERFWeb.Tests.Domain;

public class FwmsTtpRulesTests
{
    private static readonly TimeSpan Manila = TimeSpan.FromHours(8);
    private static readonly DateTimeOffset Created = new(2026, 12, 17, 1, 10, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Closed = new(2026, 12, 17, 2, 5, 0, TimeSpan.Zero);

    [Fact]
    public void Build_FillsEveryFieldInPhilippineTime()
    {
        var payload = FwmsTtpRules.Build("SUP-2026-000012", " E-1 ", "E-2", ConcernCategory.Error, "Cannot file", "Error on File", " Fixed ", Created, Closed, Manila);

        Assert.NotNull(payload);
        Assert.Equal("SUP-2026-000012", payload.Reference);
        Assert.Equal("E-1", payload.EngineerId);
        Assert.Equal("E-2", payload.RequesterId);
        Assert.Equal("Error", payload.Category);
        Assert.Equal("Cannot file - Error on File", payload.Concern);
        Assert.Equal("Fixed", payload.ActionTaken);
        Assert.Equal("2026-12-17T09:10:00+08:00", payload.StartedAt);
        Assert.Equal("2026-12-17T10:05:00+08:00", payload.ClosedAt);
    }

    [Fact]
    public void Build_NoCloseNoteSendsEmptyActionTaken()
    {
        var payload = FwmsTtpRules.Build("SUP-2026-000012", "E-1", "E-2", ConcernCategory.Other, "s", "m", null, Created, Closed, Manila);

        Assert.Equal(string.Empty, payload!.ActionTaken);
    }

    [Theory]
    [InlineData(null, "E-2")]
    [InlineData("E-1", null)]
    [InlineData(" ", "E-2")]
    public void Build_SkipsWhenSomeoneIsNotLinkedToTheCrm(string? engineer, string? requester)
    {
        Assert.Null(FwmsTtpRules.Build("SUP-2026-000012", engineer, requester, ConcernCategory.Error, "s", "m", null, Created, Closed, Manila));
    }

    [Fact]
    public void Build_ClipsTheConcernToTheFwmsLimit()
    {
        var payload = FwmsTtpRules.Build("SUP-2026-000012", "E-1", "E-2", ConcernCategory.Error, "s", new string('x', 9000), null, Created, Closed, Manila);

        Assert.Equal(FwmsTtpRules.MaxConcernLength, payload!.Concern.Length);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(FwmsTtpRules.NoAnswer, true)]
    [InlineData("401", true)]
    [InlineData("500", true)]
    [InlineData("502", true)]
    [InlineData("503", true)]
    [InlineData("400", false)]
    [InlineData("422", false)]
    [InlineData(FwmsTtpRules.NoCrmEmployeeId, false)]
    public void ShouldRetry_OnlyWhenAnotherTryCanSucceed(string? code, bool expected)
    {
        Assert.Equal(expected, FwmsTtpRules.ShouldRetry(code));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(401, true)]
    [InlineData(503, true)]
    [InlineData(400, false)]
    [InlineData(422, false)]
    public void IsUnavailable_OnlyWhenTryingLaterCanHelp(int? status, bool expected)
    {
        Assert.Equal(expected, FwmsTtpRules.IsUnavailable(status));
    }

    [Theory]
    [InlineData(null, null, null, "FWMS did not answer")]
    [InlineData(502, null, null, "FWMS did not answer")]
    [InlineData(401, null, null, "API key")]
    [InlineData(422, "ENGINEER_NOT_IMS", null, "not an IMS engineer")]
    [InlineData(422, "REQUESTER_NOT_FOUND", null, "sender was not found")]
    [InlineData(400, null, "concern", "field concern")]
    [InlineData(400, null, "<b>x</b>", "HTTP 400")]
    [InlineData(422, "OTHER", null, "HTTP 422")]
    public void RefusalMessage_NamesTheCause(int? status, string? code, string? field, string expected)
    {
        Assert.Contains(expected, FwmsTtpRules.RefusalMessage(status, code, field), StringComparison.Ordinal);
    }

    [Fact]
    public void RetryDue_HourlyForThreeDays()
    {
        Assert.False(FwmsTtpRules.RetryDue(Closed, Closed, Closed.AddMinutes(59)));
        Assert.True(FwmsTtpRules.RetryDue(Closed, Closed, Closed.AddHours(1)));
        Assert.True(FwmsTtpRules.RetryDue(Closed, Closed.AddDays(2), Closed.AddDays(3)));
        Assert.False(FwmsTtpRules.RetryDue(Closed, Closed.AddDays(2), Closed.AddDays(3).AddMinutes(1)));
    }
}
