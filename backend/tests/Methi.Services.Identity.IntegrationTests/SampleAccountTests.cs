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
            .Where(account => account.TermsVersion == "sample").ToListAsync(Token));
        Assert.Equal(5, accounts.Count);
        Assert.All(accounts, account =>
        {
            Assert.True(EmailAddress.TryRead(account.Email, out var email));
            Assert.Equal(account.Email, email);
        });
        // Catalog's sample data refers to this id.
        Assert.Equal(
            "staff@methi.local", accounts.Single(account => account.Id.ToString().EndsWith("0001")).Email);
        await app.LogInAsync("staff@methi.local");
        Assert.Equal([nameof(SendEmailCode)], await app.MessagesAsync());
    }
}
