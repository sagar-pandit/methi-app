namespace Methi.Services.Identity.Codes;

/// <summary>How often one address can be sent an email.</summary>
public static class SendLimit
{
    public const int MaxPerHour = 5;
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan Hour = TimeSpan.FromHours(1);

    /// <summary>The whole seconds until another email is allowed. Zero means now.</summary>
    /// <param name="sent">The times of the latest emails, newest first.</param>
    /// <param name="now">The time to count from.</param>
    public static int SecondsToWait(IReadOnlyList<DateTimeOffset> sent, DateTimeOffset now)
    {
        if (sent.Count == 0)
        {
            return 0;
        }

        var allowedAt = sent[0] + Pause;
        if (sent.Count >= MaxPerHour && sent[MaxPerHour - 1] + Hour > allowedAt)
        {
            allowedAt = sent[MaxPerHour - 1] + Hour;
        }

        return Math.Max(0, (int)Math.Ceiling((allowedAt - now).TotalSeconds));
    }
}
