namespace Methi.Services.Identity.Accounts;

/// <summary>Someone who can log in. Only the sample accounts exist until codes can be checked (spec 012).</summary>
public class Account
{
    public const int NameMaxLength = 100;

    public Guid Id { get; init; }

    /// <summary>As <see cref="Codes.EmailAddress"/> writes it, so that each address has one account.</summary>
    public required string Email { get; init; }

    public required string Name { get; init; }
    public required string TermsVersion { get; init; }
    public DateTimeOffset TermsAcceptedAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
