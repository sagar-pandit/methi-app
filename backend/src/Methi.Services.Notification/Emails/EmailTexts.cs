namespace Methi.Services.Notification.Emails;

public sealed record EmailText(string Subject, string Body);

/// <summary>
/// What the emails say: plain text without links. The code is not in the subject, which phones show on a
/// locked screen.
/// </summary>
public static class EmailTexts
{
    public static EmailText Code(string code, TimeSpan timeLeft) => new(
        "Your Methi code",
        $"""
        Your Methi code is {code}

        It is valid for {Minutes(timeLeft)}. Enter it on the page where you asked for it.

        Do not share this code. Nobody from Methi will ask you for it.
        If you did not ask for a code, you can ignore this email.
        """);

    public static EmailText NoAccount() => new(
        "Logging in to Methi",
        """
        Someone tried to log in to Methi with this email address, but it has no account.

        If this was you, open Methi and choose Sign up to create one.
        If this was not you, you can ignore this email.
        """);

    private static string Minutes(TimeSpan timeLeft)
    {
        var minutes = Math.Max(1, (int)Math.Round(timeLeft.TotalMinutes));
        return minutes == 1 ? "1 minute" : $"{minutes} minutes";
    }
}
