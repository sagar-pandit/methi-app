using Methi.Messaging.Contracts;
using Methi.Services.Identity.Codes;
using Methi.Tests;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Identity.IntegrationTests;

public class SampleAccountTests(ContainerStack stack)
{
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_sample_accounts_can_be_loaded_twice_and_get_codes()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var script = await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "identity-sample-data.sql"), Token);

        await app.QueryAsync(database => database.Database.ExecuteSqlRawAsync(script, Token));
        await app.QueryAsync(database => database.Database.ExecuteSqlRawAsync(script, Token));

        var accounts = await app.QueryAsync(database => database.Accounts.AsNoTracking()
            .Include(account => account.Roles).Where(account => account.TermsVersion == "sample").ToListAsync(Token));
        Assert.Equal(5, accounts.Count);
        Assert.All(accounts, account =>
        {
            Assert.True(EmailAddress.TryRead(account.Email, out var email));
            Assert.Equal(account.Email, email);
        });
        // Catalog's sample data refers to this id.
        Assert.Equal(
            "staff@methi.local", accounts.Single(account => account.Id.ToString().EndsWith("0001")).Email);
        // As in infra/docker/keycloak.
        Assert.Equal(
            [
                "admin@methi.local: admin", "customer@methi.local: customer", "driver@methi.local: driver",
                "multi@methi.local: customer, driver", "staff@methi.local: restaurant-staff",
            ],
            accounts.Select(account => $"{account.Email}: {string.Join(", ", account.Roles.Select(row => row.Role).Order())}")
                .Order());
        await app.LogInAsync("staff@methi.local");
        Assert.Equal([nameof(SendEmailCode)], await app.MessagesAsync());
    }

    [Fact]
    public async Task Loading_them_again_keeps_what_an_admin_changed()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var script = await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "identity-sample-data.sql"), Token);
        await app.QueryAsync(database => database.Database.ExecuteSqlRawAsync(script, Token));
        var admin = await app.GetTokensAsync("admin@methi.local");
        var driver = await app.AccountAsync("driver@methi.local");
        await app.SendAsync(HttpMethod.Delete, $"{driver.Id}/roles/driver", admin.AccessToken);

        await app.QueryAsync(database => database.Database.ExecuteSqlRawAsync(script, Token));

        Assert.Empty((await app.AccountAsync("driver@methi.local")).Roles);
    }
}
