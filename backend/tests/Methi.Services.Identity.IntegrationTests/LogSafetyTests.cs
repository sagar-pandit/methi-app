using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Methi.Services.Identity.Tokens;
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
        var tokens = await UseEveryTokenRequestAsync(app, attempt.AttemptId);
        await BreakDatabaseAsync(app);
        Assert.Equal(
            HttpStatusCode.InternalServerError, (await app.SignUpAsync("private@example.com", "Private Person")).StatusCode);

        // A code on its own, not digits within the duration of a query.
        var codes = (await app.CodesAsync()).Select(message => $@"(?<![\d.]){message.Code}(?!\d)").ToList();
        Assert.Equal(3, codes.Count);
        var secrets = new Regex(string.Join('|', [.. codes, .. tokens, Gateway.Secret, "@example.com", "Private Person", "Asha Rao"]));

        Assert.Contains(app.Logs.Entries, entry => entry.Text.Contains(attempt.AttemptId.ToString()));
        Assert.Contains(app.Logs.Entries, entry => entry.Text.Contains("SqlException"));
        Assert.Equal(
            ["code: code_wrong", "code: ok", "renewal: ok", "renewal: invalid_grant"],
            app.Logs.Entries.Where(entry => entry.Category == typeof(TokenOutcomes).FullName)
                .Select(entry => $"{entry.Values["Grant"]}: {entry.Values["Outcome"]}"));
        Assert.DoesNotContain(app.Logs.Entries, entry => secrets.IsMatch(entry.Text));
    }

    // Right, wrong and refused. Returns a part of each token, which is enough to recognise it.
    private static async Task<IEnumerable<string>> UseEveryTokenRequestAsync(IdentityApp app, Guid attemptId)
    {
        await app.ExchangeAsync(attemptId, "000000");
        var login = await app.ExchangeAsync(attemptId, await app.LastCodeAsync());
        var renewed = await app.RenewAsync(login.RefreshToken!);
        await app.EndAsync(renewed.RefreshToken!);
        await app.RenewAsync(renewed.RefreshToken!);
        await app.SendAsync(HttpMethod.Post, "search", login.AccessToken, JsonContent.Create(new { email = IdentityApp.Known }));
        await app.SendAsync(HttpMethod.Post, "search", "not-a-token", JsonContent.Create(new { email = IdentityApp.Known }));
        return new[] { login, renewed }
            .SelectMany(answer => new[] { answer.AccessToken!, answer.IdToken!, answer.RefreshToken! })
            .Select(token => Regex.Escape(token[^40..]));
    }

    // Errors are where values slip into logs.
    private static Task<int> BreakDatabaseAsync(IdentityApp app) => app.QueryAsync(database =>
        database.Database.ExecuteSqlAsync($"DROP TABLE SentEmails", TestContext.Current.CancellationToken));
}
