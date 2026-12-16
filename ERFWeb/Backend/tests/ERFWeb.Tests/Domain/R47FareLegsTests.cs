using ERFWeb.Domain;
using ERFWeb.Domain.Reporting;
using Xunit;

namespace ERFWeb.Tests.Domain;

public class R47FareLegsTests
{
    [Theory]
    [InlineData("base", "LRT Gil Puyat", "Taxi", 200, "Taxi: base → LRT Gil Puyat (₱200.00)")]
    [InlineData(" cgh ", "office", "Jeep", 1040.5, "Jeep: cgh → office (₱1,040.50)")]
    [InlineData("base", "cgh", "Taxi", 0, "Taxi: base → cgh")]
    [InlineData(null, "cgh", null, 0, "cgh")]
    [InlineData(" ", null, "Bus", 50, "Bus (₱50.00)")]
    [InlineData(null, null, null, 0, "")]
    public void Text_ModeRouteAndFareWhenNotZero(string? from, string? to, string? mode, double fare, string expected) =>
        Assert.Equal(expected, R47FareLegs.Text(new R47FareLeg(from, to, mode, (decimal)fare)));

    [Fact]
    public void BuildRows_OneTextRowPerLegUnderItsLine_TotalsUnchanged()
    {
        var line = new R47Line(new DateOnly(2026, 12, 16), "Transportation", null, ExpenseType.Local, ExpenseCategory.Transportation,
            250m, 0m, 250m, "CGH", null, null, null, null, 1, ["Taxi: base → LRT Gil Puyat (₱200.00)", "Pedicab: LRT Gil Puyat → cgh (₱50.00)"]);

        var rows = R47Layout.BuildRows([line]);

        Assert.Collection(rows,
            r => Assert.IsType<R47GroupHeaderRow>(r),
            r => Assert.Equal("Transportation", Assert.IsType<R47DetailRow>(r).Particulars),
            r => Assert.Equal("Taxi: base → LRT Gil Puyat (₱200.00)", Assert.IsType<R47FareLegRow>(r).Text),
            r => Assert.Equal("Pedicab: LRT Gil Puyat → cgh (₱50.00)", Assert.IsType<R47FareLegRow>(r).Text));
        Assert.Equal(250m, R47Layout.Paginate(rows, 0m).Single().PageTotals.GrandTotal);
    }

    [Fact]
    public void Paginate_LegsThatOverflow_ContinueUnderTheRepeatedHeader()
    {
        var legs = Enumerable.Range(1, 30).Select(i => $"Jeep: stop {i} → stop {i + 1}").ToList();
        var line = new R47Line(new DateOnly(2026, 12, 16), "Transportation", null, ExpenseType.Local, ExpenseCategory.Transportation,
            300m, 0m, 300m, "CGH", null, null, null, null, 1, legs);

        var pages = R47Layout.Paginate(R47Layout.BuildRows([line]), 0m);

        Assert.Equal(2, pages.Count);
        Assert.IsType<R47GroupHeaderRow>(pages[1].Rows[0]);
        Assert.Equal(30, pages.Sum(p => p.Rows.OfType<R47FareLegRow>().Count()));
        Assert.Equal(300m, pages.Sum(p => p.PageTotals.GrandTotal));
    }
}
