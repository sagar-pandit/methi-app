using Methi.Services.Identity.Codes;

namespace Methi.Services.Identity.Tests;

public class EmailAddressTests
{
    [Theory]
    [InlineData("asha@example.com", "asha@example.com")]
    [InlineData("  Asha.Rao@Example.COM ", "asha.rao@example.com")]
    [InlineData("asha+methi@mail.example.co.in", "asha+methi@mail.example.co.in")]
    [InlineData("customer@methi.local", "customer@methi.local")]
    public void A_valid_address_is_written_in_one_way(string text, string expected)
    {
        Assert.True(EmailAddress.TryRead(text, out var email));
        Assert.Equal(expected, email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("asha")]
    [InlineData("asha@")]
    [InlineData("@example.com")]
    [InlineData("asha@example..com")]
    [InlineData("asha..rao@example.com")]
    [InlineData(".asha@example.com")]
    [InlineData("asha@-example.com")]
    [InlineData("asha rao@example.com")]
    public void Something_else_is_refused(string? text) => Assert.False(EmailAddress.TryRead(text, out _));

    [Theory]
    [InlineData("asha@example.com,vikram@example.com")]
    [InlineData("asha@example.com;vikram@example.com")]
    [InlineData("asha@example.com\r\nBcc: vikram@example.com")]
    [InlineData("<asha@example.com>")]
    [InlineData("\"asha\"@example.com")]
    public void Extra_recipients_and_headers_are_refused(string text) =>
        Assert.False(EmailAddress.TryRead(text, out _));

    // SQL Server or a change of case would make these equal to asha@ and kiran@example.com.
    [Theory]
    [InlineData("\uFF41sha@example.com")]
    [InlineData("\u212Airan@example.com")]
    [InlineData("ásha@example.com")]
    [InlineData("asha@ex\u0430mple.com")]
    public void Letters_that_only_look_alike_are_refused(string text) =>
        Assert.False(EmailAddress.TryRead(text, out _));

    [Fact]
    public void The_length_is_limited()
    {
        var domain = string.Join('.', Enumerable.Repeat(new string('d', 60), 3)) + ".com";
        var longest = new string('a', 64) + "@" + domain;

        Assert.True(EmailAddress.TryRead(longest, out _));
        Assert.False(EmailAddress.TryRead("a" + longest, out _));
        Assert.False(EmailAddress.TryRead(longest + ".example", out _));
    }
}
