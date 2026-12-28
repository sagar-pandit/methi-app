using Methi.Services.Identity.Cleanup;
using Methi.Tests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenIddict.EntityFrameworkCore.Models;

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

    [Fact]
    public async Task Ended_tokens_go_and_a_login_that_still_works_stays()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var worker = app.Services.GetServices<IHostedService>().OfType<CleanupWorker>().Single();
        var ended = await app.GetTokensAsync(IdentityApp.Known);
        await app.EndAsync(ended.RefreshToken!);
        app.Clock.Advance(TimeSpan.FromMinutes(1));
        var used = await app.GetTokensAsync(IdentityApp.Known);
        Assert.Equal(2, await CountAsync<OpenIddictEntityFrameworkCoreAuthorization>(app));

        app.Clock.Advance(TimeSpan.FromDays(15));
        await worker.DeleteEndedLoginsAsync(Token);

        // Of the second login, the access and ID tokens have expired, and the refresh token has not.
        Assert.Equal(1, await CountAsync<OpenIddictEntityFrameworkCoreAuthorization>(app));
        Assert.Equal(1, await CountAsync<OpenIddictEntityFrameworkCoreToken>(app));
        Assert.NotNull((await app.RenewAsync(used.RefreshToken!)).AccessToken);
    }

    private static Task<int> CountAsync<TRow>(IdentityApp app)
        where TRow : class => app.QueryAsync(database => database.Set<TRow>().CountAsync(Token));
}
