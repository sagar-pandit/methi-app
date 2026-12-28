using System.Security.Cryptography;
using Methi.Services.Identity.Accounts;

namespace Methi.Services.Identity.Codes;

public enum AttemptKind
{
    SignUp,
    LogIn,
}

public enum CodeResult
{
    Right,

    /// <summary>Another try is possible.</summary>
    Wrong,

    /// <summary>Only a new code helps: expired, used or tried too often.</summary>
    Ended,
}

/// <summary>One try to sign up or log in. Its id is what the requester gets, and proves nothing.</summary>
public class Attempt
{
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);

    public const int MaxWrongTries = 5;

    /// <summary>How long new codes can be requested.</summary>
    public static readonly TimeSpan ResendLimit = TimeSpan.FromHours(1);

    public Guid Id { get; init; } = Guid.NewGuid();
    public AttemptKind Kind { get; init; }
    public required string Email { get; init; }

    /// <summary>Only for signing up, as are the accepted terms.</summary>
    public string? Name { get; init; }

    public string? TermsVersion { get; init; }
    public DateTimeOffset? TermsAcceptedAt { get; init; }

    /// <summary>Random when the email holds no code, so that no code fits.</summary>
    public byte[] CodeHash { get; private set; } = [];

    public DateTimeOffset CodeExpiresAt { get; private set; }
    public int WrongTries { get; private set; }
    public DateTimeOffset? UsedAt { get; private set; }
    public DateTimeOffset StartedAt { get; init; }
    public byte[] RowVersion { get; } = [];

    public static Attempt SignUp(string email, string name, DateTimeOffset now) =>
        new()
        {
            Kind = AttemptKind.SignUp,
            Email = email,
            Name = name,
            TermsVersion = Account.CurrentTermsVersion,
            TermsAcceptedAt = now,
            StartedAt = now,
        };

    public static Attempt LogIn(string email, DateTimeOffset now) =>
        new() { Kind = AttemptKind.LogIn, Email = email, StartedAt = now };

    /// <summary>The earlier code stops working.</summary>
    public void ReplaceCode(byte[] hash, DateTimeOffset now)
    {
        CodeHash = hash;
        CodeExpiresAt = now + CodeLifetime;
        WrongTries = 0;
    }

    /// <summary>Uses up the code when it is right, and one of the tries when it is wrong.</summary>
    public CodeResult Try(byte[] hash, DateTimeOffset now)
    {
        if (UsedAt is not null || WrongTries >= MaxWrongTries || now >= CodeExpiresAt)
        {
            return CodeResult.Ended;
        }

        if (CryptographicOperations.FixedTimeEquals(hash, CodeHash))
        {
            UsedAt = now;
            return CodeResult.Right;
        }

        WrongTries++;
        return WrongTries < MaxWrongTries ? CodeResult.Wrong : CodeResult.Ended;
    }
}
