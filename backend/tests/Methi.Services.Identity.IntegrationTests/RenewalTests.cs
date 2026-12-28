using System.Net;
using Methi.Services.Identity.Accounts;
using Methi.Services.Identity.Tests;
using Methi.Tests;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Identity.IntegrationTests;

public class RenewalTests(ContainerStack stack)
{
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    [Fact]
    public async Task New_tokens_hold_the_roles_and_name_of_now()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var login = await app.GetTokensAsync(IdentityApp.Known);
        await app.QueryAsync(async database =>
        {
            await database.Set<AccountRole>().ExecuteDeleteAsync(Token);
            await database.Accounts.ExecuteUpdateAsync(row => row.SetProperty(account => account.Name, "Asha Nair"), Token);
            database.Add(new AccountRole { AccountId = app.KnownId, Role = Role.Staff });
            return await database.SaveChangesAsync(Token);
        });

        var renewed = await app.RenewAsync(login.RefreshToken!);

        Assert.Equal(["restaurant-staff"], renewed.Claims("roles"));
        Assert.Equal(["Asha Nair"], renewed.Claims("name"));
        Assert.Equal(login.Claims("sub"), renewed.Claims("sub"));
        Assert.Equal(["restaurant-staff"], TokenAnswer.ValuesOf(renewed.IdToken!, "roles"));
        Assert.NotEqual(login.RefreshToken, renewed.RefreshToken);
        // With the 30 seconds that services add, a change shows within 5 minutes.
        Assert.InRange(login.ExpiresIn + 30, 1, 300);
    }

    [Fact]
    public async Task Without_roles_someone_stays_logged_in_and_may_do_nothing()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var login = await app.GetTokensAsync(IdentityApp.Known);
        await app.QueryAsync(database => database.Set<AccountRole>().ExecuteDeleteAsync(Token));

        var renewed = await app.RenewAsync(login.RefreshToken!);

        Assert.Equal(HttpStatusCode.OK, renewed.Status);
        Assert.Empty(renewed.Claims("roles"));
    }

    [Fact]
    public async Task A_renewal_used_again_later_ends_the_whole_login()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var login = await app.GetTokensAsync(IdentityApp.Known);
        app.Clock.Advance(TimeSpan.FromMinutes(1));
        var otherBrowser = await app.GetTokensAsync(IdentityApp.Known);
        var renewed = await app.RenewAsync(login.RefreshToken!);

        // At once, it is most likely a repeated request.
        app.Clock.Advance(TimeSpan.FromSeconds(20));
        Assert.Equal(HttpStatusCode.OK, (await app.RenewAsync(login.RefreshToken!)).Status);

        app.Clock.Advance(TimeSpan.FromSeconds(20));
        Assert.Equal("invalid_grant", (await app.RenewAsync(login.RefreshToken!)).Error);
        Assert.Equal("invalid_grant", (await app.RenewAsync(renewed.RefreshToken!)).Error);
        Assert.Equal(HttpStatusCode.OK, (await app.RenewAsync(otherBrowser.RefreshToken!)).Status);
    }

    [Fact]
    public async Task A_login_ends_after_30_days_however_often_it_was_renewed()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var login = await app.GetTokensAsync(IdentityApp.Known);

        app.Clock.Advance(TimeSpan.FromDays(20));
        login = await app.RenewAsync(login.RefreshToken!);
        app.Clock.Advance(TimeSpan.FromDays(9.9));
        login = await app.RenewAsync(login.RefreshToken!);
        Assert.Equal(HttpStatusCode.OK, login.Status);

        app.Clock.Advance(TimeSpan.FromDays(0.2));
        Assert.Equal("invalid_grant", (await app.RenewAsync(login.RefreshToken!)).Error);
    }

    [Fact]
    public async Task An_ended_login_cannot_be_renewed_and_an_unknown_one_gets_the_same_answer()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var login = await app.GetTokensAsync(IdentityApp.Known);

        await app.EndAsync(login.RefreshToken!);
        await app.EndAsync("unknown");

        Assert.Equal("invalid_grant", (await app.RenewAsync(login.RefreshToken!)).Error);
        Assert.Equal("invalid_grant", (await app.RenewAsync("unknown")).Error);
    }

    [Fact]
    public async Task Only_the_gateway_can_renew_or_end_a_login()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var login = await app.GetTokensAsync(IdentityApp.Known);

        var renewing = await app.PostFormAsync("/connect/token", new()
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = login.RefreshToken!,
        }, "wrong");
        var ending = await app.PostFormAsync("/connect/revoke", new() { ["token"] = login.RefreshToken! }, "wrong");

        Assert.Equal(HttpStatusCode.Unauthorized, renewing.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, ending.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await app.RenewAsync(login.RefreshToken!)).Status);
    }

    [Fact]
    public async Task Ending_a_login_ends_every_renewal_of_it()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var login = await app.GetTokensAsync(IdentityApp.Known);
        var first = await app.RenewAsync(login.RefreshToken!);
        var second = await app.RenewAsync(login.RefreshToken!);
        Assert.Equal(HttpStatusCode.OK, second.Status);

        await app.EndAsync(first.RefreshToken!);

        Assert.Equal("invalid_grant", (await app.RenewAsync(second.RefreshToken!)).Error);
    }

    [Fact]
    public async Task A_login_survives_a_restart()
    {
        using var keys = new TestKeys();
        await using var app = await IdentityApp.StartAsync(stack, keys.Settings);
        var login = await app.GetTokensAsync(IdentityApp.Known);
        Assert.Equal(["http://methi-identity:8080/"], login.Claims("iss"));

        await using var restarted = app.StartAgain();

        Assert.Equal(HttpStatusCode.OK, (await restarted.RenewAsync(login.RefreshToken!)).Status);
    }
}
