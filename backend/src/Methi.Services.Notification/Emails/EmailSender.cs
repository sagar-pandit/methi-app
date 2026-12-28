using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Methi.Services.Notification.Emails;

/// <summary>The mail server refused. Without its own words, which can contain the address.</summary>
public sealed class EmailRefusedException(SmtpStatusCode status) : Exception($"The mail server answered {status}.");

/// <summary>Hands an email to the mail server.</summary>
public class EmailSender(IOptions<EmailOptions> options)
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    public async Task SendAsync(string to, EmailText text, CancellationToken cancellationToken)
    {
        using var message = new MimeMessage();
        message.From.Add(new MailboxAddress("Methi", options.Value.From));
        message.To.Add(new MailboxAddress(null, to));
        message.Subject = text.Subject;
        message.Body = new TextPart("plain") { Text = text.Body };

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(Limit);
        try
        {
            await SendAsync(message, limit.Token);
        }
        catch (SmtpCommandException exception)
        {
            throw new EmailRefusedException(exception.StatusCode);
        }
    }

    // Unencrypted: it never leaves this machine.
    private async Task SendAsync(MimeMessage message, CancellationToken cancellationToken)
    {
        using var client = new SmtpClient();
        await client.ConnectAsync(
            options.Value.Host, options.Value.Port, SecureSocketOptions.None, cancellationToken);
        await client.SendAsync(new SendRequest(message), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
    }
}
