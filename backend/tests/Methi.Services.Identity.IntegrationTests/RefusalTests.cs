using System.Net;
using Methi.Tests;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Identity.IntegrationTests;

public class RefusalTests(ContainerStack stack)
{
    private const string New = "vikram@example.com";
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_wrong_code_creates_nothing_and_can_be_corrected()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var started = await IdentityApp.ReadAsync(await app.SignUpAsync(New));

        foreach (var code in new[] { await WrongAsync(app), "12345", "code", "１２３４５６" })
        {
            Assert.Equal((HttpStatusCode.BadRequest, "code_wrong"), await TryAsync(app, started.AttemptId, code));
        }

        Assert.Equal(1, await app.QueryAsync(database => database.Accounts.CountAsync(Token)));
        Assert.Equal(HttpStatusCode.OK, (await TryAsync(app, started.AttemptId, await app.LastCodeAsync())).Status);
    }

    [Fact]
    public async Task Used_expired_replaced_and_unknown_codes_are_refused()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var used = await IdentityApp.ReadAsync(await app.SignUpAsync("used@example.com"));
        var usedCode = await app.LastCodeAsync();
        await app.ExchangeAsync(used.AttemptId, usedCode);
        var replaced = await IdentityApp.ReadAsync(await app.SignUpAsync("replaced@example.com"));
        var oldCode = await app.LastCodeAsync();
        app.Clock.Advance(TimeSpan.FromMinutes(1));
        await app.ResendAsync(replaced.AttemptId);
        var newCode = await app.LastCodeAsync();

        Assert.Equal("code_ended", (await TryAsync(app, used.AttemptId, usedCode)).Error);
        Assert.Equal("code_ended", (await TryAsync(app, Guid.NewGuid(), usedCode)).Error);
        // One time in a million, both codes are equal.
        Assert.True(oldCode == newCode || (await TryAsync(app, replaced.AttemptId, oldCode)).Error == "code_wrong");
        app.Clock.Advance(TimeSpan.FromMinutes(10));
        Assert.Equal("code_ended", (await TryAsync(app, replaced.AttemptId, newCode)).Error);
    }

    [Theory]
    [InlineData("attempt_id")]
    [InlineData("email_code")]
    public async Task A_request_without_a_value_is_invalid(string missing)
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var fields = Gateway.CodeFields(Guid.NewGuid(), "123456");
        fields.Remove(missing);

        var answer = await Gateway.ReadAsync(await app.PostFormAsync("/connect/token", fields));

        Assert.Equal((HttpStatusCode.BadRequest, "invalid_request"), (answer.Status, answer.Error));
    }

    [Fact]
    public async Task Without_an_account_every_refusal_is_the_same()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var known = await IdentityApp.ReadAsync(await app.LogInAsync(IdentityApp.Known));
        var wrong = await WrongAsync(app);
        var unknown = await IdentityApp.ReadAsync(await app.LogInAsync(IdentityApp.Unknown));

        for (var tries = 1; tries <= 6; tries++)
        {
            await Answers.AssertAlikeAsync(
                await app.TryCodeAsync(known.AttemptId, wrong), await app.TryCodeAsync(unknown.AttemptId, wrong));
        }
    }

    [Fact]
    public async Task An_account_made_meanwhile_does_not_make_an_old_attempt_work()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var before = await IdentityApp.ReadAsync(await app.LogInAsync(New));
        app.Clock.Advance(TimeSpan.FromMinutes(1));
        await app.GetTokensAsync(New, isNew: true);

        Assert.Equal("code_wrong", (await TryAsync(app, before.AttemptId, await app.LastCodeAsync())).Error);

        app.Clock.Advance(TimeSpan.FromMinutes(1));
        await app.ResendAsync(before.AttemptId);
        Assert.Equal(HttpStatusCode.OK, (await TryAsync(app, before.AttemptId, await app.LastCodeAsync())).Status);
    }

    [Fact]
    public async Task Of_twenty_wrong_tries_at_once_five_count()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var started = await IdentityApp.ReadAsync(await app.LogInAsync(IdentityApp.Known));
        var wrong = await WrongAsync(app);

        var answers = await Task.WhenAll(
            Enumerable.Range(0, 20).Select(_ => TryAsync(app, started.AttemptId, wrong)));

        Assert.Equal(4, answers.Count(answer => answer.Error == "code_wrong"));
        Assert.Equal(16, answers.Count(answer => answer.Error == "code_ended"));
        Assert.Equal(5, (await app.AttemptAsync(started.AttemptId)).WrongTries);
        Assert.Equal("code_ended", (await TryAsync(app, started.AttemptId, await app.LastCodeAsync())).Error);
    }

    [Fact]
    public async Task Of_twenty_right_tries_at_once_one_succeeds()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var started = await IdentityApp.ReadAsync(await app.SignUpAsync(New));
        var code = await app.LastCodeAsync();

        var answers = await Task.WhenAll(
            Enumerable.Range(0, 20).Select(_ => TryAsync(app, started.AttemptId, code)));

        Assert.Single(answers, answer => answer.Status == HttpStatusCode.OK);
        Assert.Equal(19, answers.Count(answer => answer.Error == "code_ended"));
        await app.AccountAsync(New);
    }

    [Fact]
    public async Task Two_sign_ups_for_one_address_at_once_make_one_account()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var first = await IdentityApp.ReadAsync(await app.SignUpAsync(New));
        app.Clock.Advance(TimeSpan.FromMinutes(1));
        var second = await IdentityApp.ReadAsync(await app.SignUpAsync(New));
        var codes = await app.CodesAsync();

        var answers = await Task.WhenAll(
            app.ExchangeAsync(first.AttemptId, codes[0].Code), app.ExchangeAsync(second.AttemptId, codes[1].Code));

        var id = (await app.AccountAsync(New)).Id.ToString();
        Assert.All(answers, answer => Assert.Equal([id], answer.Claims("sub")));
    }

    private static async Task<(HttpStatusCode Status, string? Error)> TryAsync(IdentityApp app, Guid attemptId, string code)
    {
        var answer = await app.ExchangeAsync(attemptId, code);
        return (answer.Status, answer.Error);
    }

    private static async Task<string> WrongAsync(IdentityApp app) =>
        await app.LastCodeAsync() == "000000" ? "000001" : "000000";
}
