using Methi.Messaging.Contracts;
using Methi.Messaging.Store;
using Methi.Services.Identity.Data;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Identity.Codes;

/// <summary>What became of a request for a code.</summary>
public abstract record SendResult
{
    public sealed record Sent(Guid AttemptId, int ResendInSeconds) : SendResult;

    public sealed record TooSoon(int SecondsToWait) : SendResult;

    /// <summary>The attempt is unknown or too old for a new code.</summary>
    public sealed record StartAgain : SendResult;
}

/// <summary>
/// Saves an attempt with its new code and queues the email, all in one transaction. Requests for one address
/// run one after another, so that none passes the limits.
/// </summary>
public class CodeSender(IdentityDbContext database, CodeMaker codes, TimeProvider clock, ILogger<CodeSender> logger)
{
    public Task<SendResult> SignUpAsync(string email, string name, CancellationToken cancellationToken) =>
        StartAsync(email, now => Attempt.SignUp(email, name, now), cancellationToken);

    public Task<SendResult> LogInAsync(string email, CancellationToken cancellationToken) =>
        StartAsync(email, now => Attempt.LogIn(email, now), cancellationToken);

    /// <summary>Only the new code counts from then on, for this attempt.</summary>
    public async Task<SendResult> ResendAsync(Guid attemptId, CancellationToken cancellationToken)
    {
        var oldest = clock.GetUtcNow() - Attempt.ResendLimit;
        var recent = database.Attempts.Where(row => row.Id == attemptId && row.StartedAt > oldest);
        var email = await recent.Select(row => row.Email).SingleOrDefaultAsync(cancellationToken);
        if (email is null)
        {
            CodeMetrics.CountUnknownAttempt();
            logger.LogInformation("Attempt {AttemptId} is unknown or too old for a new code", attemptId);
            return new SendResult.StartAgain();
        }

        return await OneAtATimeAsync(
            email,
            async token => await SendAsync(await recent.SingleAsync(token), clock.GetUtcNow(), token),
            cancellationToken);
    }

    private Task<SendResult> StartAsync(
        string email, Func<DateTimeOffset, Attempt> start, CancellationToken cancellationToken) =>
        OneAtATimeAsync(
            email,
            token =>
            {
                var now = clock.GetUtcNow();
                return SendAsync(database.Add(start(now)).Entity, now, token);
            },
            cancellationToken);

    // Saved only when the email is allowed. A refusal leaves nothing behind.
    private async Task<SendResult> SendAsync(Attempt attempt, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var sent = await database.SentEmails.Where(row => row.Email == attempt.Email)
            .OrderByDescending(row => row.SentAt).Take(SendLimit.MaxPerHour).Select(row => row.SentAt)
            .ToListAsync(cancellationToken);
        if (SendLimit.SecondsToWait(sent, now) is > 0 and var wait)
        {
            Record(attempt, "too-soon");
            return new SendResult.TooSoon(wait);
        }

        var outcome = await QueueEmailAsync(attempt, now, cancellationToken);
        database.Add(new SentEmail { Email = attempt.Email, SentAt = now });
        await database.SaveChangesAsync(cancellationToken);
        await database.Database.CommitTransactionAsync(cancellationToken);
        Record(attempt, outcome);
        return new SendResult.Sent(attempt.Id, SendLimit.SecondsToWait([now, .. sent], now));
    }

    // Looked up at every email, because an account may have been made since the last one.
    private async Task<string> QueueEmailAsync(
        Attempt attempt, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (attempt.Kind == AttemptKind.LogIn
            && !await database.Accounts.AnyAsync(row => row.Email == attempt.Email, cancellationToken))
        {
            attempt.ReplaceCode(CodeMaker.HashOfNothing(), now);
            database.AddToOutbox(new SendNoAccountEmail(attempt.Email, attempt.CodeExpiresAt));
            return "no-account";
        }

        var code = CodeMaker.NewCode();
        attempt.ReplaceCode(codes.Hash(attempt.Id, code), now);
        database.AddToOutbox(new SendEmailCode(attempt.Email, code, attempt.CodeExpiresAt));
        return "code";
    }

    private Task<SendResult> OneAtATimeAsync(
        string email, Func<CancellationToken, Task<SendResult>> work, CancellationToken cancellationToken) =>
        database.Database.CreateExecutionStrategy().ExecuteAsync(
            async token =>
            {
                // After a lost connection, all of it runs again.
                database.ChangeTracker.Clear();
                await using var transaction = await database.Database.BeginTransactionAsync(token);
                await database.LockAsync(email, token);
                return await work(token);
            },
            cancellationToken);

    private void Record(Attempt attempt, string outcome)
    {
        CodeMetrics.Count(attempt.Kind, outcome);
        logger.LogInformation("{Kind} attempt {AttemptId}: {Outcome}", attempt.Kind, attempt.Id, outcome);
    }
}
