using Methi.Messaging.Consuming;
using Methi.Messaging.Contracts;
using Prometheus;

namespace Methi.Services.Notification.Emails;

/// <summary>
/// Sends an email for each command, unless its code has expired by then. A failure is tried again later, for
/// longer than a code is valid.
/// </summary>
public class EmailHandlers(EmailSender sender, TimeProvider clock, ILogger<EmailHandlers> logger)
    : IMessageHandler<SendEmailCode>, IMessageHandler<SendNoAccountEmail>
{
    private static readonly Counter Emails = Metrics.CreateCounter(
        "methi_emails_total", "Emails by kind and what became of them.", "kind", "outcome");

    public Task<HandleResult> HandleAsync(SendEmailCode message, CancellationToken cancellationToken) => SendAsync(
        "code", message.Email, message.ExpiresAt,
        timeLeft => EmailTexts.Code(message.Code, timeLeft), cancellationToken);

    public Task<HandleResult> HandleAsync(SendNoAccountEmail message, CancellationToken cancellationToken) => SendAsync(
        "no-account", message.Email, message.ExpiresAt, _ => EmailTexts.NoAccount(), cancellationToken);

    private async Task<HandleResult> SendAsync(
        string kind, string email, DateTimeOffset expiresAt, Func<TimeSpan, EmailText> write,
        CancellationToken cancellationToken)
    {
        var timeLeft = expiresAt - clock.GetUtcNow();
        if (timeLeft > TimeSpan.Zero)
        {
            await sender.SendAsync(email, write(timeLeft), cancellationToken);
        }

        var outcome = timeLeft > TimeSpan.Zero ? "sent" : "expired";
        Emails.WithLabels(kind, outcome).Inc();
        logger.LogInformation("Email of kind {Kind}: {Outcome}", kind, outcome);
        return HandleResult.Done;
    }
}
