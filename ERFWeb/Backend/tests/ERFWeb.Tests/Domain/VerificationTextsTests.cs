using ERFWeb.Domain;
using ERFWeb.Domain.Verification;
using Xunit;

namespace ERFWeb.Tests.Domain;

public class VerificationTextsTests
{
    private static readonly VerifiedLine Vehicle =
        new(ExpenseCategory.VehicleEmergency, new DateOnly(2026, 12, 18), "Flat tire - Vios - ABC 1234", 2500m);

    [Fact]
    public void Not_verified_names_the_line_the_next_step_and_the_remarks()
    {
        var text = VerificationTexts.Finding(VerificationFinding.NotVerified, "Vic Santos", Vehicle, " No official receipt from the shop. ");

        Assert.Equal(
            "Not verified by Vic Santos: Vehicle emergency purchase \"Flat tire - Vios - ABC 1234\" (18 Dec 2026, PHP 2,500.00). "
            + "Finance will refer it to the Level 2 Signatory. Remarks: \"No official receipt from the shop.\"",
            text);
    }

    [Fact]
    public void Verified_without_remarks_has_no_next_step()
    {
        var gas = new VerifiedLine(ExpenseCategory.Gas, new DateOnly(2026, 12, 1), null, 1000m);

        Assert.Equal("Verified by Vic Santos: Gas (1 Dec 2026, PHP 1,000.00).",
            VerificationTexts.Finding(VerificationFinding.Verified, "Vic Santos", gas, null));
    }

    [Fact]
    public void Verified_with_note_quotes_the_remarks()
    {
        var text = VerificationTexts.Finding(VerificationFinding.VerifiedWithNote, "Vic Santos", Vehicle, "Receipt is a photocopy.");

        Assert.StartsWith("Verified with a note by Vic Santos: Vehicle emergency purchase", text);
        Assert.EndsWith("Remarks: \"Receipt is a photocopy.\"", text);
    }

    [Fact]
    public void Long_particulars_are_shortened_with_plain_dots()
    {
        var line = Vehicle with { Particulars = new string('x', 80) };

        var text = VerificationTexts.Finding(VerificationFinding.NotVerified, "Vic Santos", line, null);

        Assert.Contains($"\"{new string('x', VerificationTexts.MaxParticularsLength - 3)}...\"", text);
    }
}
