using Methi.Services.Identity.Codes;

namespace Methi.Services.Identity.Accounts;

/// <summary>Someone who can log in.</summary>
public class Account
{
    public const int NameMaxLength = 100;
    public const int TermsVersionMaxLength = 20;

    /// <summary>A placeholder until the pages with the terms exist.</summary>
    public const string CurrentTermsVersion = "draft-1";

    public Guid Id { get; init; }

    /// <summary>As <see cref="EmailAddress"/> writes it, so that each address has one account.</summary>
    public required string Email { get; init; }

    public required string Name { get; init; }
    public required string TermsVersion { get; init; }
    public DateTimeOffset TermsAcceptedAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public List<AccountRole> Roles { get; init; } = [];

    /// <summary>A new customer, once the code of their sign-up was right.</summary>
    public static Account From(Attempt signUp, DateTimeOffset now)
    {
        var id = Guid.NewGuid();
        return new Account
        {
            Id = id,
            Email = signUp.Email,
            Name = signUp.Name!,
            TermsVersion = signUp.TermsVersion!,
            TermsAcceptedAt = signUp.TermsAcceptedAt!.Value,
            CreatedAt = now,
            Roles = [new AccountRole { AccountId = id, Role = Role.Customer }],
        };
    }
}
