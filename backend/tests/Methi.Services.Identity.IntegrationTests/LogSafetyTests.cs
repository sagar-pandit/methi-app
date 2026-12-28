using System.Net;
using System.Text.RegularExpressions;
using Methi.Tests;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Identity.IntegrationTests;

public class LogSafetyTests(ContainerStack stack)
{
    [Fact]
    public async Task No_code_name_or_address_is_logged()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var attempt = await IdentityApp.ReadAsync(await app.SignUpAsync("private@example.com", "Private Person"));
        await app.LogInAsync(IdentityApp.Known);
        await app.LogInAsync(IdentityApp.Unknown);
        await app.LogInAsync("private@example.com");
        await app.LogInAsync("private@example.com, two");
        await app.PostAsync("sign-ups", new { name = 5, email = "private@example.com" });
        app.Clock.Advance(TimeSpan.FromMinutes(1));
        await app.ResendAsync(attempt.AttemptId);
        await BreakDatabaseAsync(app);
        Assert.Equal(
            HttpStatusCode.InternalServerError, (await app.SignUpAsync("private@example.com", "Private Person")).StatusCode);

        // A code on its own, not digits within the duration of a query.
        var codes = (await app.CodesAsync()).Select(message => $@"(?<![\d.]){message.Code}(?!\d)").ToList();
        Assert.Equal(3, codes.Count);
        var secrets = new Regex(string.Join('|', [.. codes, "@example.com", "Private Person", "Asha Rao"]));

        Assert.Contains(app.Logs.Entries, entry => entry.Text.Contains(attempt.AttemptId.ToString()));
        Assert.Contains(app.Logs.Entries, entry => entry.Text.Contains("SqlException"));
        Assert.DoesNotContain(app.Logs.Entries, entry => secrets.IsMatch(entry.Text));
    }

    // Errors are where values slip into logs.
    private static Task<int> BreakDatabaseAsync(IdentityApp app) => app.QueryAsync(database =>
        database.Database.ExecuteSqlAsync($"DROP TABLE SentEmails", TestContext.Current.CancellationToken));
}
