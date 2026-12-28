using Methi.Services.Notification.Emails;

namespace Methi.Services.Notification.Tests;

public class EmailTextTests
{
    [Fact]
    public void The_code_is_in_the_text_but_not_in_the_subject()
    {
        var email = EmailTexts.Code("012345", TimeSpan.FromMinutes(10));

        Assert.Contains("Your Methi code is 012345", email.Body);
        Assert.Contains("valid for 10 minutes", email.Body);
        Assert.Contains("If you did not ask for a code, you can ignore this email.", email.Body);
        Assert.DoesNotContain("012345", email.Subject);
    }

    [Theory]
    [InlineData(599, "10 minutes")]
    [InlineData(500, "8 minutes")]
    [InlineData(70, "1 minute.")]
    [InlineData(5, "1 minute.")]
    public void A_late_email_says_what_is_left(int seconds, string expected) =>
        Assert.Contains($"valid for {expected}", EmailTexts.Code("012345", TimeSpan.FromSeconds(seconds)).Body);

    [Fact]
    public void Without_an_account_the_email_points_to_signing_up()
    {
        var email = EmailTexts.NoAccount();

        Assert.Contains("has no account", email.Body);
        Assert.Contains("choose Sign up", email.Body);
        Assert.Contains("If this was not you, you can ignore this email.", email.Body);
        Assert.DoesNotMatch("[0-9]", email.Body);
    }
}
