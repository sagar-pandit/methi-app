using Methi.Services.Identity.Data;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Identity.Accounts;

public enum ChangeResult
{
    Done,
    NotAdmin,
    NoAccount,
    LastAdmin,
}

/// <summary>
/// What administrators do with accounts. Whether the caller is one is read from the database: a token still has
/// the role for some minutes after it was taken away, long enough to give it back to oneself.
/// </summary>
public class AccountAdmin(IdentityDbContext database, TimeProvider clock, ILogger<AccountAdmin> logger)
{
    // An address always has an @, so this is never the lock of one.
    private const string RolesLock = "roles";

    public Task<bool> IsAdminAsync(Guid accountId, CancellationToken cancellationToken) =>
        database.Set<AccountRole>().AnyAsync(
            row => row.AccountId == accountId && row.Role == Role.Admin, cancellationToken);

    public Task<Account?> FindAsync(string email, CancellationToken cancellationToken) =>
        database.Accounts.AsNoTracking().Include(row => row.Roles)
            .SingleOrDefaultAsync(row => row.Email == email, cancellationToken);

    /// <summary>Gives or takes away a role. Changes run one after another, so that one administrator always stays.</summary>
    /// <returns>The account as it is now, only when the result is <see cref="ChangeResult.Done"/>.</returns>
    public Task<(ChangeResult Result, Account? Account)> ChangeAsync(
        Guid adminId, Guid accountId, string role, bool give, CancellationToken cancellationToken) =>
        database.OneAtATimeAsync(
            RolesLock, token => ChangeInTurnAsync(adminId, accountId, role, give, token), cancellationToken);

    private async Task<(ChangeResult Result, Account? Account)> ChangeInTurnAsync(
        Guid adminId, Guid accountId, string role, bool give, CancellationToken cancellationToken)
    {
        if (!await IsAdminAsync(adminId, cancellationToken))
        {
            return (ChangeResult.NotAdmin, null);
        }

        var account = await database.Accounts.Include(row => row.Roles)
            .SingleOrDefaultAsync(row => row.Id == accountId, cancellationToken);
        if (account is null)
        {
            return (ChangeResult.NoAccount, null);
        }

        var saved = account.Roles.Find(row => row.Role == role);
        if (saved is not null == give)
        {
            return (ChangeResult.Done, account);
        }

        if (!give && role == Role.Admin && !await HasOtherAdminAsync(accountId, cancellationToken))
        {
            return (ChangeResult.LastAdmin, null);
        }

        await SaveAsync(account, saved, role, adminId, cancellationToken);
        return (ChangeResult.Done, account);
    }

    private Task<bool> HasOtherAdminAsync(Guid accountId, CancellationToken cancellationToken) =>
        database.Set<AccountRole>().AnyAsync(
            row => row.AccountId != accountId && row.Role == Role.Admin, cancellationToken);

    private async Task SaveAsync(
        Account account, AccountRole? saved, string role, Guid adminId, CancellationToken cancellationToken)
    {
        if (saved is null)
        {
            account.Roles.Add(new AccountRole { AccountId = account.Id, Role = role });
        }
        else
        {
            account.Roles.Remove(saved);
        }

        var given = saved is null;
        database.Add(new RoleChange
        {
            AccountId = account.Id,
            Role = role,
            Given = given,
            ChangedBy = adminId,
            ChangedAt = clock.GetUtcNow(),
        });
        await database.SaveAndCommitAsync(cancellationToken);
        logger.LogInformation(
            "Role {Role} of account {AccountId}, given {Given}, by {AdminId}", role, account.Id, given, adminId);
    }
}
