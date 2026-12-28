using System.Net;
using Methi.Services.Identity.Codes;
using Methi.Tests;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Identity.IntegrationTests;

public class LimitTests(ContainerStack stack)
{
    private const string Email = "vikram@example.com";
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Another_email_has_to_wait_a_minute_however_it_is_asked_for()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var first = await IdentityApp.ReadAsync(await app.SignUpAsync(Email));
        app.Clock.Advance(TimeSpan.FromSeconds(20));

        foreach (var response in new[]
        {
            await app.SignUpAsync("VIKRAM@example.com"), await app.LogInAsync(Email), await app.ResendAsync(first.AttemptId),
        })
        {
            AssertRefused(40, response);
        }

        // Other addresses are not affected, and a refusal does not make the wait longer.
        Assert.Equal(HttpStatusCode.Accepted, (await app.SignUpAsync("kiran@example.com")).StatusCode);
        app.Clock.Advance(TimeSpan.FromSeconds(40));
        Assert.Equal(HttpStatusCode.Accepted, (await app.LogInAsync(Email)).StatusCode);
        Assert.Equal(3, await app.QueryAsync(database => database.Attempts.CountAsync(Token)));
    }

    [Fact]
    public async Task A_new_code_replaces_only_that_of_its_own_attempt()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var other = await IdentityApp.ReadAsync(await app.SignUpAsync(Email));
        app.Clock.Advance(TimeSpan.FromSeconds(60));
        var attempt = await IdentityApp.ReadAsync(await app.SignUpAsync(Email));
        app.Clock.Advance(TimeSpan.FromSeconds(60));

        var answer = await IdentityApp.ReadAsync(await app.ResendAsync(attempt.AttemptId));

        Assert.Equal(attempt.AttemptId, answer.AttemptId);
        var codes = (await app.CodesAsync()).ConvertAll(message => message.Code);
        Assert.Equal(3, codes.Count);
        Assert.True(await app.FitsAsync(other.AttemptId, codes[0]));
        Assert.True(await app.FitsAsync(attempt.AttemptId, codes[2]));
        // One time in a million, both codes are equal.
        Assert.True(codes[1] == codes[2] || !await app.FitsAsync(attempt.AttemptId, codes[1]));
        Assert.Equal(app.Clock.GetUtcNow().AddMinutes(10), (await app.AttemptAsync(attempt.AttemptId)).CodeExpiresAt);
    }

    [Fact]
    public async Task After_five_emails_in_an_hour_the_sixth_has_to_wait()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        CodeSent answer = null!;
        for (var sent = 1; sent <= 5; sent++)
        {
            app.Clock.Advance(TimeSpan.FromMinutes(2));
            answer = await IdentityApp.ReadAsync(await app.SignUpAsync(Email));
        }

        // The first one was 8 minutes ago. The answer to the fifth already said so.
        Assert.Equal(52 * 60, answer.ResendInSeconds);
        AssertRefused(52 * 60, await app.SignUpAsync(Email));
        app.Clock.Advance(TimeSpan.FromMinutes(52));
        Assert.Equal(HttpStatusCode.Accepted, (await app.SignUpAsync(Email)).StatusCode);
        AssertRefused(120, await app.SignUpAsync(Email));
    }

    [Fact]
    public async Task Of_twenty_requests_at_once_one_leads_to_an_email()
    {
        await using var app = await IdentityApp.StartAsync(stack);

        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(number =>
            number % 2 == 0 ? app.SignUpAsync(Email) : app.LogInAsync(Email)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Accepted);
        Assert.Equal(19, responses.Count(response => response.StatusCode == HttpStatusCode.TooManyRequests));
        Assert.Single(await app.MessagesAsync());
    }

    [Fact]
    public async Task An_unknown_or_old_attempt_has_to_start_again()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var attempt = await IdentityApp.ReadAsync(await app.SignUpAsync(Email));
        app.Clock.Advance(TimeSpan.FromHours(1));

        Assert.Equal(HttpStatusCode.NotFound, (await app.ResendAsync(attempt.AttemptId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.ResendAsync(Guid.NewGuid())).StatusCode);
        Assert.Single(await app.MessagesAsync());
    }

    [Fact]
    public async Task After_the_code_was_used_a_new_one_needs_a_new_start()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var attempt = await IdentityApp.ReadAsync(await app.SignUpAsync(Email));
        await app.ExchangeAsync(attempt.AttemptId, await app.LastCodeAsync());
        app.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(HttpStatusCode.NotFound, (await app.ResendAsync(attempt.AttemptId)).StatusCode);
    }

    private static void AssertRefused(int seconds, HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(TimeSpan.FromSeconds(seconds), response.Headers.RetryAfter!.Delta);
    }
}
