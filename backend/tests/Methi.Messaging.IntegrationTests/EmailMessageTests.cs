using Methi.Messaging.Contracts;

namespace Methi.Messaging.IntegrationTests;

public class EmailMessageTests
{
    private const string Email = "asha@example.com";
    private static readonly DateTimeOffset Later = DateTimeOffset.UtcNow.AddMinutes(10);

    [Fact]
    public void Complete_messages_have_no_problems()
    {
        Assert.Empty(new SendEmailCode(Email, "012345", Later).Problems());
        Assert.Empty(new SendNoAccountEmail(Email, Later).Problems());
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("12345a")]
    [InlineData("123456\n")]
    [InlineData("१२३४५६")]
    [InlineData(null)]
    public void A_code_has_six_digits(string? code) =>
        Assert.Equal(["Code is not valid"], new SendEmailCode(Email, code!, Later).Problems());

    [Fact]
    public void Every_field_is_checked()
    {
        Assert.Equal(3, new SendEmailCode("asha", "", default).Problems().Count());
        Assert.Equal(2, new SendNoAccountEmail("asha@example.com\r\nBcc: vikram@example.com", default).Problems().Count());
    }

    [Fact]
    public void Printing_a_message_shows_nothing_private()
    {
        Assert.Equal("SendEmailCode", new SendEmailCode(Email, "012345", Later).ToString());
        Assert.Equal("SendNoAccountEmail", new SendNoAccountEmail(Email, Later).ToString());
    }
}
