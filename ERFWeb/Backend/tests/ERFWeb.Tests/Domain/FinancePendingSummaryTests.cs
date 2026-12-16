using ERFWeb.Domain.Notifications;
using Xunit;

namespace ERFWeb.Tests.Domain;

public class FinancePendingSummaryTests
{
    private static FinancePendingItem Item(int n, string? link = null) =>
        new($"ERF-2026-{n:000000}", "Dela Cruz", new DateOnly(2026, 12, 16), link);

    [Fact]
    public void Sms_ListsEveryReferenceThatFits()
    {
        var text = FinancePendingSummary.Sms([Item(25), Item(26)]);

        Assert.Equal(
            "2 fully approved reports are waiting for the original receipts: ERF-2026-000025, ERF-2026-000026. See the Finance queue in ERFWeb.",
            text);
    }

    [Fact]
    public void Sms_SaysHowManyMoreWhenTheListIsTooLong()
    {
        var items = Enumerable.Range(1, 40).Select(n => Item(n)).ToList();

        var text = FinancePendingSummary.Sms(items);

        Assert.True(text.Length <= SmsRules.MaxMessageLength);
        Assert.StartsWith("40 fully approved reports are waiting for the original receipts: ERF-2026-000001, ", text);
        Assert.Matches(@" and \d+ more\. See the Finance queue in ERFWeb\.$", text);
    }

    [Fact]
    public void Sms_SingularForOneReport() =>
        Assert.StartsWith("1 fully approved report is waiting", FinancePendingSummary.Sms([Item(1)]));

    [Fact]
    public void Email_ListsEachReportWithItsLink()
    {
        var body = FinancePendingSummary.EmailBody([Item(25, "https://erf.example.test/open/x"), Item(26)]);

        Assert.Contains("\n- ERF-2026-000025 of Dela Cruz, approved 16 Dec 2026\n  https://erf.example.test/open/x", body);
        Assert.Contains("\n- ERF-2026-000026 of Dela Cruz, approved 16 Dec 2026\n\nThis is an automated message", body);
        Assert.Equal("2 fully approved reports are waiting in the Finance queue", FinancePendingSummary.EmailSubject(2));
    }
}
