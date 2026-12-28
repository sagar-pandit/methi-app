namespace Methi.Services.Identity.Codes;

public enum AttemptKind
{
    SignUp,
    LogIn,
}

/// <summary>One try to sign up or log in. Its id is what the requester gets, and proves nothing.</summary>
public class Attempt
{
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);

    /// <summary>How long new codes can be requested.</summary>
    public static readonly TimeSpan ResendLimit = TimeSpan.FromHours(1);

    public Guid Id { get; init; } = Guid.NewGuid();
    public AttemptKind Kind { get; init; }
    public required string Email { get; init; }

    /// <summary>Only for signing up, as is the time of accepting the terms.</summary>
    public string? Name { get; init; }

    public DateTimeOffset? TermsAcceptedAt { get; init; }

    /// <summary>Random when the email holds no code, so that no code fits.</summary>
    public byte[] CodeHash { get; private set; } = [];

    public DateTimeOffset CodeExpiresAt { get; private set; }
    public DateTimeOffset StartedAt { get; init; }
    public byte[] RowVersion { get; } = [];

    public static Attempt SignUp(string email, string name, DateTimeOffset now) =>
        new() { Kind = AttemptKind.SignUp, Email = email, Name = name, TermsAcceptedAt = now, StartedAt = now };

    public static Attempt LogIn(string email, DateTimeOffset now) =>
        new() { Kind = AttemptKind.LogIn, Email = email, StartedAt = now };

    /// <summary>The earlier code stops working.</summary>
    public void ReplaceCode(byte[] hash, DateTimeOffset now)
    {
        CodeHash = hash;
        CodeExpiresAt = now + CodeLifetime;
    }
}
