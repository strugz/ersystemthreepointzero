using ERFWeb.Domain.Notifications;
using ERFWeb.Domain.Support;
using Xunit;

namespace ERFWeb.Tests.Domain;

public class SupportConcernRulesTests
{
    private static readonly SupportConcernRouting Routing = new()
    {
        Enabled = true,
        Recipients =
        [
            new SupportRecipient { UserId = 1 },
            new SupportRecipient { UserId = 2, Sms = false, Categories = [ConcernCategory.RatesAndRules] },
        ],
    };

    [Fact]
    public void Routing_DefaultIsOffAndValid()
    {
        Assert.False(SupportConcernRouting.Default.Enabled);
        Assert.Empty(SupportConcernRoutingRules.Validate(SupportConcernRouting.Default));
        Assert.Empty(SupportConcernRoutingRules.Validate(Routing));
    }

    [Fact]
    public void Routing_OnNeedsARecipient()
    {
        var errors = SupportConcernRoutingRules.Validate(SupportConcernRouting.Default with { Enabled = true });
        Assert.Contains("supportConcerns.recipients", errors.Keys);
    }

    [Fact]
    public void Routing_RefusesDuplicatesAndRecipientsWithoutAChannel()
    {
        Assert.Contains("supportConcerns.recipients", SupportConcernRoutingRules.Validate(Routing with
        {
            Recipients = [new SupportRecipient { UserId = 1 }, new SupportRecipient { UserId = 1 }],
        }).Keys);
        Assert.Contains("supportConcerns.recipients", SupportConcernRoutingRules.Validate(Routing with
        {
            Recipients = [new SupportRecipient { UserId = 1, Sms = false, Email = false }],
        }).Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void Routing_DailyLimitMustBeInRange(int limit)
    {
        Assert.Contains("supportConcerns.dailyLimitPerUser", SupportConcernRoutingRules.Validate(Routing with { DailyLimitPerUser = limit }).Keys);
    }

    [Fact]
    public void RecipientsFor_FollowsTheCategories()
    {
        Assert.Equal([1L], SupportConcernRoutingRules.RecipientsFor(Routing, ConcernCategory.SignIn).Select(r => r.UserId));
        Assert.Equal([1L, 2L], SupportConcernRoutingRules.RecipientsFor(Routing, ConcernCategory.RatesAndRules).Select(r => r.UserId));
    }

    [Fact]
    public void CategoriesOf_AllForAnEmptyListAndNullForOthers()
    {
        Assert.Equal(Enum.GetValues<ConcernCategory>(), SupportConcernRoutingRules.CategoriesOf(Routing, 1));
        Assert.Equal([ConcernCategory.RatesAndRules], SupportConcernRoutingRules.CategoriesOf(Routing, 2));
        Assert.Null(SupportConcernRoutingRules.CategoriesOf(Routing, 3));
    }

    [Fact]
    public void Normalize_EveryCategoryPickedMeansAll()
    {
        var routing = SupportConcernRoutingRules.Normalize(Routing with
        {
            Recipients = [new SupportRecipient { UserId = 1, Categories = Enum.GetValues<ConcernCategory>() }],
            OfficePhone = "  (02) 8123 4567 ",
        });
        Assert.Empty(routing.Recipients[0].Categories);
        Assert.Equal("(02) 8123 4567", routing.OfficePhone);
    }

    [Fact]
    public void ReferenceNo_IsYearAndPaddedId()
    {
        Assert.Equal("SUP-2026-000012", SupportConcernRules.ReferenceNo(12, 2026));
    }

    [Fact]
    public void Validate_NeedsSubjectAndMessage()
    {
        var errors = SupportConcernRules.Validate(ConcernCategory.Error, " ", null);
        Assert.Contains("subject", errors.Keys);
        Assert.Contains("message", errors.Keys);
        Assert.Empty(SupportConcernRules.Validate(ConcernCategory.Error, "Cannot file", "The File button does nothing."));
        Assert.Contains("message", SupportConcernRules.Validate(ConcernCategory.Error, "x", new string('m', SupportConcernRules.MaxMessageLength + 1)).Keys);
    }

    [Fact]
    public void CanSubmit_StopsAtTheLimit()
    {
        Assert.True(SupportConcernRules.CanSubmit(4, 5));
        Assert.False(SupportConcernRules.CanSubmit(5, 5));
    }

    [Fact]
    public void Texts_FitOneSmsWithLongNamesAndSubjects()
    {
        var facts = new ConcernFacts("SUP-2026-000012", ConcernCategory.ReportStuck, new string('S', 120), new string('M', 2000),
            new string('N', 90), "ERF-2026-000142", "/reports/1", "0.29.0");

        Assert.True(SupportConcernTexts.NewConcern(facts, null).Sms.Length <= SmsRules.MaxMessageLength);
        Assert.True(SupportConcernTexts.Reply("SUP-2026-000012", new string('N', 90), new string('R', 2000), fromSender: false, closed: false, null).Sms.Length <= SmsRules.MaxMessageLength);
        Assert.True(SupportConcernTexts.Reply("SUP-2026-000012", new string('N', 90), new string('R', 2000), fromSender: true, closed: false, null).Sms.Length <= SmsRules.MaxMessageLength);
        Assert.True(SupportConcernTexts.Closed("SUP-2026-000012", new string('N', 90)).Sms.Length <= SmsRules.MaxMessageLength);
    }

    [Fact]
    public void Screenshots_TypeComesFromTheBytes()
    {
        Assert.Equal("image/png", SupportScreenshotRules.ContentTypeOf([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0]));
        Assert.Equal("image/jpeg", SupportScreenshotRules.ContentTypeOf([0xFF, 0xD8, 0xFF, 0xE0]));
        Assert.Equal("image/webp", SupportScreenshotRules.ContentTypeOf("RIFF\0\0\0\0WEBPVP8 "u8.ToArray()));
        Assert.Null(SupportScreenshotRules.ContentTypeOf("%PDF-1.7"u8.ToArray()));
        Assert.Null(SupportScreenshotRules.ContentTypeOf([]));
    }

    [Fact]
    public void Screenshots_CountSizeAndTypeAreChecked()
    {
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 0xE0];
        Assert.Null(SupportScreenshotRules.Error([]));
        Assert.Null(SupportScreenshotRules.Error([jpeg, jpeg, jpeg]));
        Assert.Equal(SupportScreenshotRules.TooManyMessage, SupportScreenshotRules.Error([jpeg, jpeg, jpeg, jpeg]));
        Assert.Equal(SupportScreenshotRules.TooLargeMessage, SupportScreenshotRules.Error([new byte[SupportScreenshotRules.MaxBytes + 1]]));
        Assert.NotNull(SupportScreenshotRules.Error(["GIF89a"u8.ToArray()]));
        Assert.Equal("SUP-2026-000012-screenshot-2.png", SupportScreenshotRules.FileName("SUP-2026-000012", 2, "image/png"));
    }

    [Fact]
    public void Texts_NameTheScreenshotsAndStillFitOneSms()
    {
        var facts = new ConcernFacts("SUP-2026-000012", ConcernCategory.ReportStuck, new string('S', 120), "m",
            new string('N', 90), null, null, null, ScreenshotCount: 3);

        var message = SupportConcernTexts.NewConcern(facts, null);

        Assert.True(message.Sms.Length <= SmsRules.MaxMessageLength);
        Assert.Contains("(3 screenshots by email)", message.Sms, StringComparison.Ordinal);
        Assert.Contains("Screenshots: 3 attached", message.EmailBody, StringComparison.Ordinal);
        Assert.DoesNotContain("screenshot", SupportConcernTexts.NewConcern(facts with { ScreenshotCount = 0 }, null).Sms, StringComparison.Ordinal);
    }

    [Fact]
    public void Texts_EmailCarriesTheWholeMessageAndTheLinkWhenSet()
    {
        var facts = new ConcernFacts("SUP-2026-000012", ConcernCategory.Error, "Cannot file", "The File button does nothing.",
            "Juan Dela Cruz", null, null, null);
        var link = SupportConcernTexts.ConcernUrl("https://ers.example.com/", 12);

        Assert.Equal("https://ers.example.com/concerns?id=12", link);
        Assert.Null(SupportConcernTexts.ConcernUrl("ftp://ers.example.com", 12));
        var message = SupportConcernTexts.NewConcern(facts, link);
        Assert.Contains("The File button does nothing.", message.EmailBody, StringComparison.Ordinal);
        Assert.Contains(link!, message.EmailBody, StringComparison.Ordinal);
        Assert.DoesNotContain("concerns?id", SupportConcernTexts.NewConcern(facts, null).EmailBody, StringComparison.Ordinal);
    }
}
