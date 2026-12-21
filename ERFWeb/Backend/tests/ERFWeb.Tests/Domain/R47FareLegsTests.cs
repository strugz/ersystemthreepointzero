using ERFWeb.Domain;
using ERFWeb.Domain.Reporting;
using Xunit;

namespace ERFWeb.Tests.Domain;

public class R47FareLegsTests
{
    private static readonly R47FareLeg Taxi = new("base", "LRT Gil Puyat", "Taxi", 200m);
    private static readonly R47FareLeg Pedicab = new("LRT Gil Puyat", "cgh", "Pedicab", 50m);

    private static R47Line Line(decimal total, IReadOnlyList<R47FareLeg> legs, decimal vat = 0m) =>
        new(new DateOnly(2026, 12, 16), "Transportation", "OR-1", ExpenseType.Local, ExpenseCategory.Transportation,
            total, vat, total, "CGH", null, null, null, null, 1, legs);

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
    public void Text_WithoutFare_LeavesItForTheAmountColumn() =>
        Assert.Equal("Taxi: base → LRT Gil Puyat", R47FareLegs.Text(Taxi, withFare: false));

    [Fact]
    public void SplitsTotal_OnlyWhenFaresAddUpWithoutVatOrZeroFares()
    {
        Assert.True(R47FareLegs.SplitsTotal(Line(250m, [Taxi, Pedicab])));
        Assert.False(R47FareLegs.SplitsTotal(Line(300m, [Taxi, Pedicab])));
        Assert.False(R47FareLegs.SplitsTotal(Line(250m, [Taxi, Pedicab], vat: 10m)));
        Assert.False(R47FareLegs.SplitsTotal(Line(200m, [Taxi, Pedicab with { Fare = 0m }])));
        Assert.False(R47FareLegs.SplitsTotal(Line(250m, [])));
    }

    [Fact]
    public void BuildRows_LegsThatSplitTheTotal_EachGetTheirFare()
    {
        var rows = R47Layout.BuildRows([Line(250m, [Taxi, Pedicab])]);

        Assert.Collection(rows,
            r => Assert.IsType<R47GroupHeaderRow>(r),
            r =>
            {
                var d = Assert.IsType<R47DetailRow>(r);
                Assert.Equal(("Taxi: base → LRT Gil Puyat", "OR-1", 200m), (d.Particulars, d.InvoiceOrNo, d.Buckets.Transportation));
            },
            r =>
            {
                var d = Assert.IsType<R47DetailRow>(r);
                Assert.Equal(("Pedicab: LRT Gil Puyat → cgh", (string?)null, 50m), (d.Particulars, d.InvoiceOrNo, d.Buckets.Transportation));
            });
        Assert.Equal(250m, R47Layout.Paginate(rows, 0m).Single().PageTotals.GrandTotal);
    }

    [Fact]
    public void BuildRows_LegsThatDoNotAddUp_AreTextRowsUnderTheLine()
    {
        var rows = R47Layout.BuildRows([Line(300m, [Taxi, Pedicab])]);

        Assert.Collection(rows,
            r => Assert.IsType<R47GroupHeaderRow>(r),
            r => Assert.Equal(300m, Assert.IsType<R47DetailRow>(r).Buckets.Transportation),
            r => Assert.Equal("Taxi: base → LRT Gil Puyat (₱200.00)", Assert.IsType<R47FareLegRow>(r).Text),
            r => Assert.Equal("Pedicab: LRT Gil Puyat → cgh (₱50.00)", Assert.IsType<R47FareLegRow>(r).Text));
        Assert.Equal(300m, R47Layout.Paginate(rows, 0m).Single().PageTotals.GrandTotal);
    }

    [Fact]
    public void BuildRows_TollTrips_EachPrintTheirOwnInvoice()
    {
        R47FareLeg nlex = new("Balintawak", "Tipo / SFEX (Subic)", "NLEX → SCTEX", 857m, "NLEX-001");
        R47FareLeg slex = new("Magallanes", "Alabang", "SLEX", 118m, "SLEX-002");
        var toll = Line(975m, [nlex, slex]) with { Category = ExpenseCategory.Toll };

        var split = R47Layout.BuildRows([toll]).OfType<R47DetailRow>();
        Assert.Equal(
            [("NLEX → SCTEX: Balintawak → Tipo / SFEX (Subic)", "NLEX-001", 857m), ("SLEX: Magallanes → Alabang", "SLEX-002", 118m)],
            split.Select(d => (d.Particulars, d.InvoiceOrNo, d.Buckets.Toll)));

        var text = R47Layout.BuildRows([toll with { Amount = 1000m, TotalAmount = 1000m }]).OfType<R47FareLegRow>();
        Assert.Equal(["NLEX-001", "SLEX-002"], text.Select(r => r.InvoiceOrNo));
    }

    [Fact]
    public void Paginate_LegsThatOverflow_ContinueUnderTheRepeatedHeader()
    {
        var legs = Enumerable.Range(1, 30).Select(i => new R47FareLeg($"stop {i}", $"stop {i + 1}", "Jeep", 10m)).ToList();

        var pages = R47Layout.Paginate(R47Layout.BuildRows([Line(300m, legs)]), 0m);

        Assert.Equal(2, pages.Count);
        Assert.IsType<R47GroupHeaderRow>(pages[1].Rows[0]);
        Assert.Equal(30, pages.Sum(p => p.Rows.OfType<R47DetailRow>().Count()));
        Assert.Equal(300m, pages.Sum(p => p.PageTotals.GrandTotal));
    }
}
