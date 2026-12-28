using Methi.Services.Identity.Cleanup;
using Methi.Tests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Methi.Services.Identity.IntegrationTests;

public class CleanupTests(ContainerStack stack)
{
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Only_what_is_older_than_a_day_is_deleted()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        await app.SignUpAsync("old@example.com");
        app.Clock.Advance(TimeSpan.FromMinutes(1));
        await app.SignUpAsync("newer@example.com");
        app.Clock.Advance(TimeSpan.FromHours(24));
        var worker = app.Services.GetServices<IHostedService>().OfType<CleanupWorker>().Single();

        await worker.DeleteOldAsync(Token);

        Assert.Equal(
            ["newer@example.com"], await app.QueryAsync(db => db.Attempts.Select(row => row.Email).ToListAsync(Token)));
        Assert.Equal(
            ["newer@example.com"], await app.QueryAsync(db => db.SentEmails.Select(row => row.Email).ToListAsync(Token)));
        Assert.Equal(1, await app.QueryAsync(db => db.Accounts.CountAsync(Token)));
    }
}
