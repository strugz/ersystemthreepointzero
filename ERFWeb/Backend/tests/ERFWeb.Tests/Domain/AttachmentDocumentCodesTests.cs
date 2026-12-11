using ERFWeb.Domain;
using ERFWeb.Domain.Expenses;
using Xunit;

namespace ERFWeb.Tests.Domain;

public sealed class AttachmentDocumentCodesTests
{
    [Theory]
    [InlineData(null, AttachmentDocumentType.Receipt)]
    [InlineData("Receipt", AttachmentDocumentType.Receipt)]
    [InlineData("IsoAttendanceSheet", AttachmentDocumentType.IsoAttendanceSheet)]
    [InlineData("JobOrder", AttachmentDocumentType.JobOrder)]
    public void BuiltIn_maps_the_rule_types(string? code, AttachmentDocumentType expected) =>
        Assert.Equal(expected, AttachmentDocumentCodes.BuiltIn(code));

    [Theory]
    [InlineData("PurchaseRequestForm")]
    [InlineData("TollReceipt")]
    [InlineData("jobOrder")]
    [InlineData("3")]
    public void BuiltIn_is_null_for_added_types(string code) =>
        Assert.Null(AttachmentDocumentCodes.BuiltIn(code));

    [Fact]
    public void Counted_leaves_added_types_out() =>
        Assert.Equal(
            [AttachmentDocumentType.Receipt, AttachmentDocumentType.GasReceipt],
            AttachmentDocumentCodes.Counted([null, "GasReceipt", "TollReceipt", "Receipt"]));
}
