using ERFWeb.Domain.Notifications;
using Xunit;

namespace ERFWeb.Tests.Domain;

public class VisminCopyRulesTests
{
    [Fact]
    public void CopiesOnlyVisminReportsWhileOn()
    {
        var on = new VisminCopy { Enabled = true, RecipientUserIds = [7, 7, 9] };

        Assert.Equal([7, 9], VisminCopyRules.RecipientsFor(on, isVismin: true));
        Assert.Empty(VisminCopyRules.RecipientsFor(on, isVismin: false));
        Assert.Empty(VisminCopyRules.RecipientsFor(on with { Enabled = false }, isVismin: true));
    }

    [Fact]
    public void Validate_NeedsARecipientWhenOn_AndRealAccounts()
    {
        Assert.Empty(VisminCopyRules.Validate(VisminCopy.Default));
        Assert.Empty(VisminCopyRules.Validate(new VisminCopy { Enabled = true, RecipientUserIds = [7] }));
        Assert.Contains("visminCopy.recipientUserIds", VisminCopyRules.Validate(new VisminCopy { Enabled = true }).Keys);
        Assert.Contains("visminCopy.recipientUserIds", VisminCopyRules.Validate(new VisminCopy { RecipientUserIds = [0] }).Keys);
        Assert.Contains("visminCopy.recipientUserIds",
            VisminCopyRules.Validate(new VisminCopy { RecipientUserIds = Enumerable.Range(1, VisminCopyRules.MaxRecipients + 1).Select(i => (long)i).ToList() }).Keys);
    }

    [Fact]
    public void Normalize_DropsRepeatedAccounts() =>
        Assert.Equal([7, 9], VisminCopyRules.Normalize(new VisminCopy { RecipientUserIds = [7, 9, 7] }).RecipientUserIds);
}
