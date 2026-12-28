using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Methi.Services.Identity.Accounts;
using Methi.Tests;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Identity.IntegrationTests;

public class RoleTests(ContainerStack stack)
{
    private const string Admin = "meera@example.com";
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_admin_finds_an_account_by_its_address()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var admin = await LogInAdminAsync(app, Admin);

        var found = await FindAsync(app, admin, " ASHA@example.com");
        var body = await found.Content.ReadFromJsonAsync<JsonElement>(Token);

        Assert.Equal(app.KnownId, body.GetProperty("id").GetGuid());
        Assert.Equal("Asha Rao", body.GetProperty("name").GetString());
        Assert.Equal(IdentityApp.Known, body.GetProperty("email").GetString());
        Assert.Equal(["customer"], RolesIn(body));
        Assert.Equal(HttpStatusCode.NotFound, (await FindAsync(app, admin, IdentityApp.Unknown)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await FindAsync(app, admin, "asha")).StatusCode);
    }

    [Fact]
    public async Task Each_change_is_made_once_and_recorded()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var admin = await LogInAdminAsync(app, Admin);

        Assert.Equal(["customer", "driver"], await RolesAfterAsync(app, HttpMethod.Put, "driver", admin));
        Assert.Equal(["customer", "driver"], await RolesAfterAsync(app, HttpMethod.Put, "driver", admin));
        Assert.Equal(["driver"], await RolesAfterAsync(app, HttpMethod.Delete, "customer", admin));
        Assert.Equal(["driver"], await RolesAfterAsync(app, HttpMethod.Delete, "customer", admin));

        var adminId = (await app.AccountAsync(Admin)).Id;
        var changes = await app.QueryAsync(database =>
            database.RoleChanges.AsNoTracking().OrderBy(row => row.Id).ToListAsync(Token));
        Assert.Equal([("driver", true), ("customer", false)], changes.Select(row => (row.Role, row.Given)));
        Assert.All(changes, change => Assert.Equal(
            (app.KnownId, adminId, app.Clock.GetUtcNow()), (change.AccountId, change.ChangedBy, change.ChangedAt)));
    }

    [Fact]
    public async Task Unknown_roles_and_accounts_are_refused()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var admin = await LogInAdminAsync(app, Admin);

        Assert.Equal(HttpStatusCode.BadRequest, (await ChangeAsync(app, HttpMethod.Put, app.KnownId, "Admin", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ChangeAsync(app, HttpMethod.Put, Guid.NewGuid(), "driver", admin)).StatusCode);
    }

    [Fact]
    public async Task Others_are_refused()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        await LogInAdminAsync(app, Admin);
        var customer = await app.GetTokensAsync(IdentityApp.Known);

        foreach (var (token, expected) in new[]
        {
            (null, HttpStatusCode.Unauthorized),
            ("nonsense", HttpStatusCode.Unauthorized),
            // Neither of these is meant for requests.
            (customer.IdToken, HttpStatusCode.Unauthorized),
            (customer.RefreshToken, HttpStatusCode.Unauthorized),
            (customer.AccessToken, HttpStatusCode.Forbidden),
        })
        {
            Assert.Equal(expected, (await FindAsync(app, token, Admin)).StatusCode);
            Assert.Equal(expected, (await ChangeAsync(app, HttpMethod.Put, app.KnownId, "admin", token)).StatusCode);
            Assert.Equal(expected, (await ChangeAsync(app, HttpMethod.Delete, app.KnownId, "customer", token)).StatusCode);
        }

        Assert.Equal(["customer"], (await app.AccountAsync(IdentityApp.Known)).Roles.Select(row => row.Role));
    }

    [Fact]
    public async Task An_expired_token_is_refused()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var admin = await LogInAdminAsync(app, Admin);

        app.Clock.Advance(TimeSpan.FromMinutes(6));

        Assert.Equal(HttpStatusCode.Unauthorized, (await FindAsync(app, admin, Admin)).StatusCode);
    }

    [Fact]
    public async Task A_removed_admin_cannot_take_the_role_back_with_an_old_token()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var admin = await LogInAdminAsync(app, Admin);
        var removed = await LogInAdminAsync(app, "farid@example.com");
        var removedId = (await app.AccountAsync("farid@example.com")).Id;

        Assert.Equal(HttpStatusCode.OK, (await ChangeAsync(app, HttpMethod.Delete, removedId, "admin", admin)).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await ChangeAsync(app, HttpMethod.Put, removedId, "admin", removed)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await FindAsync(app, removed, Admin)).StatusCode);
    }

    [Fact]
    public async Task The_last_admin_stays_also_when_two_remove_each_other_at_once()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var one = await LogInAdminAsync(app, Admin);
        var oneId = (await app.AccountAsync(Admin)).Id;
        var refused = await ChangeAsync(app, HttpMethod.Delete, oneId, "admin", one);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("last-admin", (await refused.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("code").GetString());

        for (var round = 1; round <= 5; round++)
        {
            var email = $"admin{round}@example.com";
            var other = await LogInAdminAsync(app, email);
            var otherId = (await app.AccountAsync(email)).Id;

            var answers = await Task.WhenAll(
                ChangeAsync(app, HttpMethod.Delete, otherId, "admin", one),
                ChangeAsync(app, HttpMethod.Delete, oneId, "admin", other));

            Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Forbidden], answers.Select(answer => answer.StatusCode).Order());
            (one, oneId) = answers[0].StatusCode == HttpStatusCode.OK ? (one, oneId) : (other, otherId);
        }
    }

    // Signs up, and gets the role from the database, as the sample accounts do.
    private static async Task<string> LogInAdminAsync(IdentityApp app, string email)
    {
        var tokens = await app.GetTokensAsync(email, isNew: true);
        var id = (await app.AccountAsync(email)).Id;
        await app.QueryAsync(async database =>
        {
            database.Add(new AccountRole { AccountId = id, Role = Role.Admin });
            return await database.SaveChangesAsync(Token);
        });
        return tokens.AccessToken!;
    }

    private static Task<HttpResponseMessage> FindAsync(IdentityApp app, string? token, string email) =>
        app.SendAsync(HttpMethod.Post, "search", token, JsonContent.Create(new { email }));

    private static Task<HttpResponseMessage> ChangeAsync(
        IdentityApp app, HttpMethod method, Guid accountId, string role, string? token) =>
        app.SendAsync(method, $"{accountId}/roles/{role}", token);

    private static async Task<string[]> RolesAfterAsync(IdentityApp app, HttpMethod method, string role, string token)
    {
        var response = await ChangeAsync(app, method, app.KnownId, role, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return RolesIn(await response.Content.ReadFromJsonAsync<JsonElement>(Token));
    }

    private static string[] RolesIn(JsonElement account) =>
        [.. account.GetProperty("roles").EnumerateArray().Select(role => role.GetString()!)];
}
