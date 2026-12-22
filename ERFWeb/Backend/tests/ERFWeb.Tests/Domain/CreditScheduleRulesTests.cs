using ERFWeb.Domain.Expenses;
using Xunit;

namespace ERFWeb.Tests.Domain;

public class CreditScheduleRulesTests
{
    private static readonly TimeSpan Manila = TimeSpan.FromHours(8);

    // 2026-11-13 is a Friday; the week runs Saturday 7 to Friday 13 November.
    private static readonly DateOnly ThisFriday = new(2026, 11, 13);
    private static readonly DateOnly NextFriday = new(2026, 11, 20);

    private static DateTimeOffset Local(int day, int hour, int minute = 0) => new(2026, 11, day, hour, minute, 0, Manila);

    [Theory]
    [InlineData(9, 8, 0, false)]     // Monday
    [InlineData(11, 11, 59, false)]  // Wednesday, a minute before
    [InlineData(11, 12, 0, true)]    // Wednesday, at the cutoff
    [InlineData(12, 9, 0, true)]     // Thursday
    [InlineData(13, 23, 59, true)]   // Friday night
    public void Default_ApprovedByWednesdayNoon_CreditedThisFriday(int day, int hour, int minute, bool nextWeek)
    {
        Assert.Equal(nextWeek ? NextFriday : ThisFriday, CreditScheduleRules.CreditDateFor(Local(day, hour, minute), Manila, CreditSchedule.Default));
    }

    [Theory]
    [InlineData(7)] // Saturday
    [InlineData(8)] // Sunday
    public void Weekend_GoesIntoTheComingFriday(int day)
    {
        Assert.Equal(ThisFriday, CreditScheduleRules.CreditDateFor(Local(day, 10), Manila, CreditSchedule.Default));
    }

    [Fact]
    public void UsesBusinessLocalTime()
    {
        // 04:30 UTC on Wednesday is 12:30 in Manila: past the noon cutoff.
        Assert.Equal(NextFriday, CreditScheduleRules.CreditDateFor(new DateTimeOffset(2026, 11, 11, 4, 30, 0, TimeSpan.Zero), Manila, CreditSchedule.Default));
    }

    [Fact]
    public void HolidayWeek_EarlierCutoff_OnlyForThatWeek()
    {
        var schedule = CreditSchedule.Default with { Overrides = [new CutoffOverride(ThisFriday, new DateOnly(2026, 11, 10), "17:00", "Holiday on Wednesday")] };

        Assert.Equal(ThisFriday, CreditScheduleRules.CreditDateFor(Local(10, 16, 59), Manila, schedule));
        Assert.Equal(NextFriday, CreditScheduleRules.CreditDateFor(Local(10, 17, 0), Manila, schedule));

        var weeks = CreditScheduleRules.UpcomingWeeks(Local(9, 8), Manila, schedule, 2);
        Assert.True(weeks[0].IsOverride);
        Assert.Equal("Holiday on Wednesday", weeks[0].Note);
        Assert.Equal(Local(18, 12), weeks[1].CutoffAt);
        Assert.False(weeks[1].IsOverride);
    }

    [Fact]
    public void OtherCreditDay_ThursdayWithTuesdayCutoff()
    {
        var schedule = CreditSchedule.Default with { CreditWeekday = DayOfWeek.Thursday, CutoffWeekday = DayOfWeek.Tuesday, CutoffTime = "17:00" };

        Assert.Equal(new DateOnly(2026, 11, 12), CreditScheduleRules.CreditDateFor(Local(10, 16, 59), Manila, schedule));
        Assert.Equal(new DateOnly(2026, 11, 19), CreditScheduleRules.CreditDateFor(Local(10, 17, 0), Manila, schedule));
        Assert.Equal("Tuesday 5:00 PM", CreditScheduleRules.RegularCutoffText(schedule));
    }

    [Fact]
    public void UpcomingWeeks_SkipsWeeksWhoseCutoffPassed()
    {
        var weeks = CreditScheduleRules.UpcomingWeeks(Local(12, 9), Manila, CreditSchedule.Default, 3);

        Assert.Equal([NextFriday, NextFriday.AddDays(7), NextFriday.AddDays(14)], weeks.Select(w => w.CreditDate));
    }

    [Fact]
    public void Disabled_HasNoCreditDate()
    {
        var off = CreditSchedule.Default with { Enabled = false };

        Assert.Null(CreditScheduleRules.CreditDateFor(Local(9, 8), Manila, off));
        Assert.Empty(CreditScheduleRules.UpcomingWeeks(Local(9, 8), Manila, off, 4));
    }

    [Fact]
    public void FromLegacy_KeepsTheRulesPageCutoff()
    {
        var legacy = CreditScheduleRules.FromLegacy(FinanceRuleSet.Default with { CutoffWeekday = DayOfWeek.Tuesday, CutoffTime = "15:00", CutoffEnabled = false });

        Assert.Equal(DayOfWeek.Friday, legacy.CreditWeekday);
        Assert.Equal(DayOfWeek.Tuesday, legacy.CutoffWeekday);
        Assert.Equal("15:00", legacy.CutoffTime);
        Assert.False(legacy.Enabled);
    }

    [Fact]
    public void Validate_RejectsBadValues()
    {
        var bad = CreditSchedule.Default with
        {
            CreditWeekday = DayOfWeek.Tuesday,
            CutoffWeekday = DayOfWeek.Wednesday,
            CutoffTime = "noon",
            Overrides =
            [
                new CutoffOverride(new DateOnly(2026, 11, 12), new DateOnly(2026, 11, 13), "25:00"),
                new CutoffOverride(new DateOnly(2026, 11, 17), new DateOnly(2026, 11, 10), "12:00", new string('x', 121)),
            ],
        };

        var errors = CreditScheduleRules.Validate(bad);

        Assert.Contains("cutoffWeekday", errors.Keys);
        Assert.Contains("cutoffTime", errors.Keys);
        Assert.Contains("overrides[0].creditDate", errors.Keys);
        Assert.Contains("overrides[0].cutoffDate", errors.Keys);
        Assert.Contains("overrides[0].cutoffTime", errors.Keys);
        Assert.Contains("overrides[1].cutoffDate", errors.Keys);
        Assert.Contains("overrides[1].note", errors.Keys);
        Assert.Empty(CreditScheduleRules.Validate(CreditSchedule.Default));
    }

    [Fact]
    public void Normalize_SortsTrimsAndDropsOldWeeks()
    {
        var schedule = CreditSchedule.Default with
        {
            Overrides =
            [
                new CutoffOverride(NextFriday, NextFriday.AddDays(-3), " 12:00 ", "  "),
                new CutoffOverride(ThisFriday, ThisFriday.AddDays(-3), "12:00", " Holiday "),
                new CutoffOverride(new DateOnly(2026, 8, 7), new DateOnly(2026, 8, 5), "12:00"),
            ],
        };

        var normalized = CreditScheduleRules.Normalize(schedule, ThisFriday);

        Assert.Equal([ThisFriday, NextFriday], normalized.Overrides.Select(o => o.CreditDate));
        Assert.Equal("Holiday", normalized.Overrides[0].Note);
        Assert.Null(normalized.Overrides[1].Note);
        Assert.Equal("12:00", normalized.Overrides[1].CutoffTime);
    }
}
