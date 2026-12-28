using System.Text.RegularExpressions;
using Methi.Messaging.Contracts;
using Methi.Tests;

namespace Methi.Services.Notification.IntegrationTests;

public class LogSafetyTests(ContainerStack stack, Mailpit mailpit)
{
    [Fact]
    public async Task No_code_or_address_is_logged_not_even_when_the_mail_server_refuses()
    {
        await using var app = await NotificationApp.StartAsync(stack, mailpit);
        var expiry = DateTimeOffset.UtcNow.AddMinutes(10);

        await app.PublishAsync(new SendEmailCode("private@example.com", "918273", expiry));
        await app.PublishAsync(new SendNoAccountEmail("private@example.com", expiry));
        await app.PublishAsync(new SendEmailCode("private@example.com", "918273", expiry.AddHours(-1)));
        await app.PublishAsync(new SendEmailCode("private@example.com", "91827x", expiry));
        await app.PublishAsync(new SendEmailCode("private@refused.test", "918273", expiry));

        await app.HandledAsync(3);
        await app.LoggedAsync("The mail server answered");
        await app.LoggedAsync("Code is not valid");
        var secrets = new Regex(@"(?<![\d.])91827|private@|refused\.test");
        Assert.DoesNotContain(app.Logs.Entries, entry => secrets.IsMatch(entry.Text));
    }
}
