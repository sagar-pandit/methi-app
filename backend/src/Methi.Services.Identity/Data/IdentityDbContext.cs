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
    public DbSet<Attempt> Attempts => Set<Attempt>();
    public DbSet<SentEmail> SentEmails => Set<SentEmail>();

    /// <summary>Waits until no other transaction holds this name, and keeps it until this one ends.</summary>
    public async Task LockAsync(string name, CancellationToken cancellationToken)
    {
        var result = new SqlParameter("@result", SqlDbType.Int) { Direction = ParameterDirection.Output };
        await Database.ExecuteSqlAsync(
            $"EXEC {result} = sp_getapplock @Resource = {name}, @LockMode = 'Exclusive', @LockTimeout = {LockTimeoutMilliseconds}",
            cancellationToken);
        if ((int)result.Value < 0)
        {
            throw new TimeoutException("Other requests for the same address took too long.");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        modelBuilder.AddOutbox();
    }
}
