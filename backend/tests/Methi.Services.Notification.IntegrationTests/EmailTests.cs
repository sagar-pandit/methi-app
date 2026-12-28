using Methi.Messaging.Contracts;
using Methi.Messaging.Rabbit;
using Methi.Tests;

namespace Methi.Services.Notification.IntegrationTests;

public class EmailTests(ContainerStack stack, Mailpit mailpit)
{
    // One inbox for all tests, so each has its own address.
    private readonly string _email = $"{Guid.NewGuid():N}@example.com";

    [Fact]
    public async Task A_code_arrives_as_plain_text()
    {
        await using var app = await NotificationApp.StartAsync(stack, mailpit);

        await app.PublishAsync(Code("012345"));

        await app.HandledAsync(1);
        var mail = Assert.Single(await mailpit.ReadAsync(_email));
        Assert.Equal(new MailAddress("Methi", "no-reply@methi.local"), mail.From);
        Assert.Equal([new MailAddress("", _email)], mail.To);
        Assert.Empty(mail.Bcc);
        Assert.Equal("Your Methi code", mail.Subject);
        Assert.Contains("Your Methi code is 012345", mail.Text);
        Assert.Contains("valid for 10 minutes", mail.Text);
        Assert.Equal("", mail.HTML);
    }

    [Fact]
    public async Task Without_an_account_the_email_says_so()
    {
        await using var app = await NotificationApp.StartAsync(stack, mailpit);

        await app.PublishAsync(new SendNoAccountEmail(_email, DateTimeOffset.UtcNow.AddMinutes(10)));

        await app.HandledAsync(1);
        Assert.Contains("choose Sign up", Assert.Single(await mailpit.ReadAsync(_email)).Text);
    }

    [Fact]
    public async Task An_expired_email_is_not_sent()
    {
        await using var app = await NotificationApp.StartAsync(stack, mailpit);
        var expired = DateTimeOffset.UtcNow.AddSeconds(-1);

        await app.PublishAsync(Code("012345") with { ExpiresAt = expired });
        await app.PublishAsync(new SendNoAccountEmail(_email, expired));

        await app.HandledAsync(2);
        Assert.Empty(await mailpit.ReadAsync(_email));
        Assert.Equal(0u, await app.CountAsync(Topology.DeadLetterQueue(Topology.Email)));
    }

    [Fact]
    public async Task A_message_that_arrives_twice_gives_one_email()
    {
        await using var app = await NotificationApp.StartAsync(stack, mailpit);
        var id = Guid.NewGuid();

        await app.PublishAsync(Code("012345"), id);
        await app.PublishAsync(Code("012345"), id);
        await app.PublishAsync(Code("543210"));

        // Read in order, so the copy has been read by now.
        await app.HandledAsync(2);
        Assert.Equal(2, (await mailpit.ReadAsync(_email)).Count);
    }

    [Fact]
    public async Task An_email_follows_once_the_mail_server_is_back()
    {
        // Nothing listens on port 1.
        await using var app = await NotificationApp.StartAsync(stack, mailpit, smtpPort: 1);
        await app.PublishAsync(Code("012345"));
        await app.LoggedAsync("Failed to handle");

        app.Email.Port = mailpit.SmtpPort;

        await app.HandledAsync(1);
        Assert.Single(await mailpit.ReadAsync(_email));
    }

    private SendEmailCode Code(string code) => new(_email, code, DateTimeOffset.UtcNow.AddMinutes(10));
}
