using ERFWeb.Domain.Expenses;
using Xunit;

namespace ERFWeb.Tests.Domain;

public class CollectionCalendarRulesTests
{
    [Fact]
    public void Range_StartsOnTheFirstDay_AndStopsBeforeTheDayAfterTheLast()
    {
        Assert.Equal("2026-11-30", CollectionCalendarRules.RangeStart(new DateOnly(2026, 11, 30)));
        Assert.Equal("2026-12-01", CollectionCalendarRules.RangeEnd(new DateOnly(2026, 11, 30)));
        Assert.Equal("2027-01-01", CollectionCalendarRules.RangeEnd(new DateOnly(2026, 12, 31)));
    }

    [Theory]
    [InlineData("2026-12-09T23:59:59.999999")]
    [InlineData("2026-12-09T00:00:00")]
    [InlineData("2026-12-09")]
    public void EveryTimeOnTheLastDay_FallsInsideTheTextRange(string stored)
    {
        var day = new DateOnly(2026, 12, 9);
        Assert.True(string.CompareOrdinal(stored, CollectionCalendarRules.RangeStart(day)) >= 0);
        Assert.True(string.CompareOrdinal(stored, CollectionCalendarRules.RangeEnd(day)) < 0);
    }

    [Fact]
    public void TryParseLocal_ReadsMdmpiAppTextAsPhilippineTime()
    {
        var at = CollectionCalendarRules.TryParseLocal("2026-12-09T13:26:30.097596");

        Assert.NotNull(at);
        Assert.Equal(new DateTime(2026, 12, 9, 13, 26, 30), at.Value.DateTime.AddTicks(-(at.Value.Ticks % TimeSpan.TicksPerSecond)));
        Assert.Equal(TimeSpan.FromHours(8), at.Value.Offset);
    }

    [Theory]
    [InlineData("2026-12-09", 0, 0)]
    [InlineData("2026-12-09T08:05", 8, 5)]
    [InlineData("2026-12-09 17:30:00", 17, 30)]
    public void TryParseLocal_AcceptsDateOnlyAndShorterTimes(string stored, int hour, int minute)
    {
        var at = CollectionCalendarRules.TryParseLocal(stored);

        Assert.NotNull(at);
        Assert.Equal(new DateTime(2026, 12, 9, hour, minute, 0), at.Value.DateTime);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("09/12/2026")]
    [InlineData("not a date")]
    public void TryParseLocal_IsNull_ForAnythingElse(string? stored) =>
        Assert.Null(CollectionCalendarRules.TryParseLocal(stored));

    [Fact]
    public void HasTime_IsFalse_ForADateOnly()
    {
        Assert.False(CollectionCalendarRules.HasTime("2026-12-09"));
        Assert.True(CollectionCalendarRules.HasTime("2026-12-09T08:05"));
    }
}
