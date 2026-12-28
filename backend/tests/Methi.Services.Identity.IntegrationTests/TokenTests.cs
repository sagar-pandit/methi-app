using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Methi.Services.Identity.Accounts;
using Methi.Tests;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Identity.IntegrationTests;

public class TokenTests(ContainerStack stack)
{
    private const string New = "vikram@example.com";
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_right_code_of_a_sign_up_creates_a_customer()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var acceptedAt = app.Clock.GetUtcNow();
        var started = await IdentityApp.ReadAsync(await app.PostAsync(
            "sign-ups", new { name = " Vikram Nair ", email = "Vikram@example.com", acceptedTerms = true, roles = new[] { "admin" } }));
        app.Clock.Advance(TimeSpan.FromMinutes(5));

        // Spaces come from copying.
        var answer = await app.ExchangeAsync(started.AttemptId, $" {await app.LastCodeAsync()} ");

        var account = await app.AccountAsync(New);
        Assert.Equal(("Vikram Nair", Account.CurrentTermsVersion), (account.Name, account.TermsVersion));
        Assert.Equal((acceptedAt, app.Clock.GetUtcNow()), (account.TermsAcceptedAt, account.CreatedAt));
        Assert.Equal([Role.Customer], account.Roles.Select(row => row.Role));
        Assert.Equal([account.Id.ToString()], answer.Claims("sub"));
        Assert.Equal(["customer"], answer.Claims("roles"));
    }

    [Fact]
    public async Task Tokens_say_who_someone_is_and_what_they_may_do()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        await app.QueryAsync(async database =>
        {
            database.Add(new AccountRole { AccountId = app.KnownId, Role = Role.Driver });
            return await database.SaveChangesAsync(Token);
        });

        var answer = await app.GetTokensAsync(IdentityApp.Known);

        Assert.Equal(270, answer.ExpiresIn);
        Assert.NotNull(answer.RefreshToken);
        Assert.Equal(["methi-api"], answer.Claims("aud"));
        Assert.Equal(["http://localhost:5007/"], answer.Claims("iss"));
        foreach (var token in new[] { answer.AccessToken!, answer.IdToken! })
        {
            Assert.Equal([app.KnownId.ToString()], TokenAnswer.ValuesOf(token, "sub"));
            Assert.Equal(["Asha Rao"], TokenAnswer.ValuesOf(token, "name"));
            Assert.Equal([IdentityApp.Known], TokenAnswer.ValuesOf(token, "email"));
            Assert.Equal(["customer", "driver"], TokenAnswer.ValuesOf(token, "roles").Order());
        }
    }

    [Fact]
    public async Task Signing_up_with_a_known_address_logs_in_and_changes_nothing()
    {
        await using var app = await IdentityApp.StartAsync(stack);

        var answer = await app.GetTokensAsync(IdentityApp.Known, isNew: true);

        Assert.Equal([app.KnownId.ToString()], answer.Claims("sub"));
        Assert.Equal(["Asha Rao"], answer.Claims("name"));
        Assert.Equal("1", (await app.AccountAsync(IdentityApp.Known)).TermsVersion);
        Assert.Equal(1, await app.QueryAsync(database => database.Accounts.CountAsync(Token)));
    }

    [Fact]
    public async Task Only_the_gateway_with_its_secret_gets_tokens()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var started = await IdentityApp.ReadAsync(await app.LogInAsync(IdentityApp.Known));
        var fields = Gateway.CodeFields(started.AttemptId, await app.LastCodeAsync());

        var wrongSecret = await app.PostFormAsync("/connect/token", fields, "wrong");
        var noClient = await app.Client.PostAsync("/connect/token", new FormUrlEncodedContent(fields), Token);
        var password = await app.PostFormAsync("/connect/token", new(fields) { ["grant_type"] = "client_credentials" });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongSecret.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, noClient.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, password.StatusCode);
        // None of them used up the code.
        Assert.Equal(HttpStatusCode.OK, (await app.PostFormAsync("/connect/token", fields)).StatusCode);
    }

    [Fact]
    public async Task The_public_keys_and_nothing_more_can_be_fetched()
    {
        await using var app = await IdentityApp.StartAsync(stack);

        var keys = await app.Client.GetFromJsonAsync<JsonElement>("/.well-known/jwks", Token);

        var key = Assert.Single(keys.GetProperty("keys").EnumerateArray());
        Assert.Equal("RS256", key.GetProperty("alg").GetString());
        Assert.False(key.TryGetProperty("d", out _));
    }
}
