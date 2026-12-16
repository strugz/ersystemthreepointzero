using ERFWeb.Domain.Reporting;
using Xunit;

namespace ERFWeb.Tests.Domain;

public class R47FareLegsTests
{
    [Fact]
    public void NoLegs_KeepsParticulars() =>
        Assert.Equal("Transportation", R47FareLegs.Particulars(" Transportation ", []));

    [Fact]
    public void Legs_FollowParticulars_FareOnlyWhenNotZero() =>
        Assert.Equal(
            "Transportation: base → cgh (Taxi); cgh → office (Jeep ₱1,040.50)",
            R47FareLegs.Particulars("Transportation",
            [
                new R47FareLeg("base", "cgh", "Taxi", 0m),
                new R47FareLeg(" cgh ", "office", "Jeep", 1040.50m),
            ]));

    [Fact]
    public void LegsWithoutParticulars_PrintAlone() =>
        Assert.Equal("base → cgh", R47FareLegs.Particulars(null, [new R47FareLeg("base", "cgh", null, 0m)]));

    [Fact]
    public void PartialLeg_PrintsWhatItHas()
    {
        Assert.Equal("Taxi: cgh (Taxi)", R47FareLegs.Particulars("Taxi", [new R47FareLeg(null, "cgh", "Taxi", 0m)]));
        Assert.Equal("Fare: Bus ₱50.00", R47FareLegs.Particulars("Fare", [new R47FareLeg(" ", null, "Bus", 50m)]));
        Assert.Equal("Fare", R47FareLegs.Particulars("Fare", [new R47FareLeg(null, null, null, 0m)]));
    }
}
