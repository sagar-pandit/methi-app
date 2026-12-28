namespace Methi.Services.Identity.Accounts;

/// <summary>What an account may do. The names are those in the tokens, which the services check.</summary>
public static class Role
{
    public const string Customer = "customer";
    public const string Staff = "restaurant-staff";
    public const string Driver = "driver";
    public const string Admin = "admin";
    public const int MaxLength = 20;

    public static readonly IReadOnlyList<string> All = [Customer, Staff, Driver, Admin];
}

/// <summary>One role that an account has.</summary>
public class AccountRole
{
    public Guid AccountId { get; init; }
    public required string Role { get; init; }
}

/// <summary>Who gave or took away a role, and when. Only ever added.</summary>
public class RoleChange
{
    public long Id { get; init; }
    public Guid AccountId { get; init; }
    public required string Role { get; init; }

    /// <summary>False when it was taken away.</summary>
    public bool Given { get; init; }

    public Guid ChangedBy { get; init; }
    public DateTimeOffset ChangedAt { get; init; }
}
