using Methi.Messaging.Rabbit;
using Methi.Services.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;

namespace Methi.Services.Identity.Cleanup;

/// <summary>
/// Deletes attempts and email counts after a day, until when they help to look into problems, and tokens some time
/// after they ended.
/// </summary>
public class CleanupWorker(
    IServiceScopeFactory scopes, TimeProvider clock, IOptions<RabbitOptions> rabbit, ILogger<CleanupWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan KeptFor = TimeSpan.FromHours(24);
    // Until then, a refresh token that is used again is still recognised.
    private static readonly TimeSpan TokensKeptFor = TimeSpan.FromDays(14);

    private static readonly TimeSpan Every = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // No broker means no background work, as in tests of the web side alone.
        if (!rabbit.Value.IsEnabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(Every, clock);
        do
        {
            try
            {
                await DeleteOldAsync(stoppingToken);
                await DeleteEndedLoginsAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "Could not delete everything that is old");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task DeleteOldAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var before = clock.GetUtcNow() - KeptFor;
        var attempts = await database.Attempts.Where(row => row.StartedAt < before)
            .ExecuteDeleteAsync(cancellationToken);
        var emails = await database.SentEmails.Where(row => row.SentAt < before)
            .ExecuteDeleteAsync(cancellationToken);
        logger.LogInformation("Deleted {Attempts} old attempts and {Emails} email counts", attempts, emails);
    }

    public async Task DeleteEndedLoginsAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var before = clock.GetUtcNow() - TokensKeptFor;
        // A login goes once it has no tokens left.
        var tokens = await scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>()
            .PruneAsync(before, cancellationToken);
        var logins = await scope.ServiceProvider.GetRequiredService<IOpenIddictAuthorizationManager>()
            .PruneAsync(before, cancellationToken);
        logger.LogInformation("Deleted {Tokens} ended tokens and {Logins} ended logins", tokens, logins);
    }
}
