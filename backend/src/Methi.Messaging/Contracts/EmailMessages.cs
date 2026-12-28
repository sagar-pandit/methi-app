using System.Text.RegularExpressions;

namespace Methi.Messaging.Contracts;

/// <summary>Command: email a code. The only message with a code.</summary>
public sealed partial record SendEmailCode(string Email, string Code, DateTimeOffset ExpiresAt)
    : IMessage, ISensitiveMessage
{
    public static MessageRoute Route => new(MessageRoute.Commands, "notification.send-email-code");

    public IEnumerable<string> Problems() =>
    [
        .. Rules.Email(Email, nameof(Email)),
        .. Code is not null && SixDigits().IsMatch(Code) ? Array.Empty<string>() : [$"{nameof(Code)} is not valid"],
        .. Rules.Time(ExpiresAt, nameof(ExpiresAt)),
    ];

    // Never prints the code or address, in case a whole message is ever logged.
    public override string ToString() => nameof(SendEmailCode);

    [GeneratedRegex(@"^[0-9]{6}\z")]
    private static partial Regex SixDigits();
}

/// <summary>Command: tell someone who tried to log in that there is no account. Sensitive because of the address.</summary>
public sealed record SendNoAccountEmail(string Email, DateTimeOffset ExpiresAt) : IMessage, ISensitiveMessage
{
    public static MessageRoute Route => new(MessageRoute.Commands, "notification.send-no-account-email");

    public IEnumerable<string> Problems() =>
        [.. Rules.Email(Email, nameof(Email)), .. Rules.Time(ExpiresAt, nameof(ExpiresAt))];

    public override string ToString() => nameof(SendNoAccountEmail);
}
