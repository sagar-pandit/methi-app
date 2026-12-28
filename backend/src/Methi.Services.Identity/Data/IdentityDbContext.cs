using System.Data;
using Methi.Messaging.Store;
using Methi.Services.Identity.Accounts;
using Methi.Services.Identity.Codes;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Identity.Data;

/// <summary>The Identity database, <c>methi_identity</c>.</summary>
public class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    private const int LockTimeoutMilliseconds = 10_000;

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<RoleChange> RoleChanges => Set<RoleChange>();
    public DbSet<Attempt> Attempts => Set<Attempt>();
    public DbSet<SentEmail> SentEmails => Set<SentEmail>();

    /// <summary>
    /// Runs the work in a transaction, one after another for the same name. The work ends it with
    /// <see cref="SaveAndCommitAsync"/>. Without that, nothing is saved.
    /// </summary>
    public Task<T> OneAtATimeAsync<T>(
        string name, Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken) =>
        Database.CreateExecutionStrategy().ExecuteAsync(
            async token =>
            {
                // After a lost connection, all of it runs again.
                ChangeTracker.Clear();
                await using var transaction = await Database.BeginTransactionAsync(token);
                await LockAsync(name, token);
                return await work(token);
            },
            cancellationToken);

    public async Task SaveAndCommitAsync(CancellationToken cancellationToken)
    {
        await SaveChangesAsync(cancellationToken);
        await Database.CommitTransactionAsync(cancellationToken);
    }

    // Waits until no other transaction holds this name, and keeps it until this one ends.
    private async Task LockAsync(string name, CancellationToken cancellationToken)
    {
        var result = new SqlParameter("@result", SqlDbType.Int) { Direction = ParameterDirection.Output };
        await Database.ExecuteSqlAsync(
            $"EXEC {result} = sp_getapplock @Resource = {name}, @LockMode = 'Exclusive', @LockTimeout = {LockTimeoutMilliseconds}",
            cancellationToken);
        if ((int)result.Value < 0)
        {
            throw new TimeoutException("Other requests under the same lock took too long.");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        modelBuilder.AddOutbox();
        modelBuilder.UseOpenIddict();
    }
}
