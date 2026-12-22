using System.Text.Json;
using ERFWeb.Domain.Notifications;
using Xunit;

namespace ERFWeb.Tests.Domain;

public class VisminCopyRulesTests
{
    private const long Employee = 5;

    private static readonly VisminCopy On = new() { Enabled = true, SenderUserIds = [Employee] };

    private static List<long> Ids(int count) => Enumerable.Range(100, count).Select(i => (long)i).ToList();

    [Fact]
    public void CopiesAVisminReportToThePeopleItsEmployeePicked()
    {
        Assert.Equal([7, 9], VisminCopyRules.RecipientsFor(On, Employee, isVismin: true, [7, 7, 9]));
        Assert.Empty(VisminCopyRules.RecipientsFor(On, Employee, isVismin: true, []));
        Assert.Empty(VisminCopyRules.RecipientsFor(On, Employee, isVismin: false, [7]));
    }

    [Fact]
    public void CopiesNothingWhileOffOrForAnEmployeeNotListed()
    {
        Assert.Empty(VisminCopyRules.RecipientsFor(On with { Enabled = false }, Employee, isVismin: true, [7]));
        Assert.Empty(VisminCopyRules.RecipientsFor(On, 6, isVismin: true, [7]));
        Assert.True(VisminCopyRules.CanSend(On, Employee));
        Assert.False(VisminCopyRules.CanSend(On with { Enabled = false }, Employee));
        Assert.False(VisminCopyRules.CanSend(On, 6));
    }

    [Fact]
    public void Validate_NeedsAnEmployeeWhenOn_AndRealAccounts()
    {
        Assert.Empty(VisminCopyRules.Validate(VisminCopy.Default));
        Assert.Empty(VisminCopyRules.Validate(On));
        Assert.Contains("visminCopy.senderUserIds", VisminCopyRules.Validate(new VisminCopy { Enabled = true }).Keys);
        Assert.Contains("visminCopy.senderUserIds", VisminCopyRules.Validate(new VisminCopy { SenderUserIds = [0] }).Keys);
        Assert.Contains("visminCopy.senderUserIds",
            VisminCopyRules.Validate(new VisminCopy { SenderUserIds = Ids(VisminCopyRules.MaxSenders + 1) }).Keys);
    }

    [Fact]
    public void RecipientsProblem_NeedsOneToTenOtherPeople()
    {
        Assert.Null(VisminCopyRules.RecipientsProblem(Employee, [7]));
        Assert.Null(VisminCopyRules.RecipientsProblem(Employee, Ids(VisminCopyRules.MaxRecipients)));
        Assert.NotNull(VisminCopyRules.RecipientsProblem(Employee, []));
        Assert.NotNull(VisminCopyRules.RecipientsProblem(Employee, [7, Employee]));
        Assert.NotNull(VisminCopyRules.RecipientsProblem(Employee, Ids(VisminCopyRules.MaxRecipients + 1)));
    }

    [Fact]
    public void ASettingSavedWithTheOldRecipientList_ListsNoEmployees()
    {
        var old = JsonSerializer.Deserialize<VisminCopy>("""{"enabled":true,"recipientUserIds":[7]}""", JsonSerializerOptions.Web)!;

        Assert.Empty(old.SenderUserIds);
        Assert.NotEmpty(VisminCopyRules.Validate(old));
    }

    [Fact]
    public void Normalize_DropsRepeatedAccounts() =>
        Assert.Equal([7, 9], VisminCopyRules.Normalize(new VisminCopy { SenderUserIds = [7, 9, 7] }).SenderUserIds);
}
