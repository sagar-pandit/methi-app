using Methi.Services.Identity.Accounts;
using Methi.Services.Identity.Data;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Identity.Codes;

/// <summary>
/// Checks a code, and creates the account when a sign-up's code is right. Codes for one address are checked one
/// after another, so many tries at once count as many tries.
/// </summary>
public class CodeChecker(IdentityDbContext database, CodeMaker codes, TimeProvider clock, ILogger<CodeChecker> logger)
{
    /// <returns>The account, only when the result is <see cref="CodeResult.Right"/>.</returns>
    public async Task<(CodeResult Result, Account? Account)> CheckAsync(
        Guid attemptId, string code, CancellationToken cancellationToken)
    {
        var email = await database.Attempts.Where(row => row.Id == attemptId)
            .Select(row => row.Email).SingleOrDefaultAsync(cancellationToken);
        var (result, account) = email is null
            ? (CodeResult.Ended, null)
            : await database.OneAtATimeAsync(
                email, token => CheckInTurnAsync(attemptId, code.Trim(), token), cancellationToken);
        logger.LogInformation("Code for attempt {AttemptId}: {Result}", attemptId, result);
        return (result, account);
    }

    private async Task<(CodeResult Result, Account? Account)> CheckInTurnAsync(
        Guid attemptId, string code, CancellationToken cancellationToken)
    {
        var attempt = await database.Attempts.SingleAsync(row => row.Id == attemptId, cancellationToken);
        var result = attempt.Try(codes.Hash(attemptId, code), clock.GetUtcNow());
        var account = result == CodeResult.Right ? await FindOrCreateAsync(attempt, cancellationToken) : null;
        await database.SaveAndCommitAsync(cancellationToken);
        return (result, account);
    }

    private async Task<Account> FindOrCreateAsync(Attempt attempt, CancellationToken cancellationToken)
    {
        var account = await database.Accounts.Include(row => row.Roles)
            .SingleOrDefaultAsync(row => row.Email == attempt.Email, cancellationToken);
        if (account is null)
        {
            account = Account.From(attempt, clock.GetUtcNow());
            database.Add(account);
            logger.LogInformation("Creating account {AccountId} for attempt {AttemptId}", account.Id, attempt.Id);
        }

        return account;
    }
}
