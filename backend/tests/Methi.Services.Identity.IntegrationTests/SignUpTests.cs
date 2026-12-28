using System.Net;
using System.Net.Http.Json;
using Methi.Messaging.Contracts;
using Methi.Services.Identity.Codes;
using Methi.Tests;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Identity.IntegrationTests;

public class SignUpTests(ContainerStack stack)
{
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Signing_up_saves_an_attempt_and_queues_its_code()
    {
        await using var app = await IdentityApp.StartAsync(stack);

        using var response = await app.SignUpAsync("  Vikram@Example.com ", "  Vikram Nair ");

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var answer = await IdentityApp.ReadAsync(response);
        Assert.Equal((600, 60), (answer.ExpiresInSeconds, answer.ResendInSeconds));
        var now = app.Clock.GetUtcNow();
        var attempt = await app.AttemptAsync(answer.AttemptId);
        Assert.Equal(
            (AttemptKind.SignUp, "vikram@example.com", "Vikram Nair", now, now),
            (attempt.Kind, attempt.Email, attempt.Name, attempt.TermsAcceptedAt, attempt.StartedAt));
        Assert.Equal(now.AddMinutes(10), attempt.CodeExpiresAt);
        var message = Assert.Single(await app.CodesAsync());
        Assert.Empty(message.Problems());
        Assert.Equal((attempt.Email, attempt.CodeExpiresAt), (message.Email, message.ExpiresAt));
        Assert.True(await app.FitsAsync(attempt.Id, message.Code));
    }

    [Fact]
    public async Task Every_problem_is_named_and_nothing_is_saved()
    {
        await using var app = await IdentityApp.StartAsync(stack);

        using var nothing = await app.PostAsync("sign-ups", new { });
        using var wrong = await app.PostAsync(
            "sign-ups", new { name = new string('a', 101), email = "asha@example.com, x@example.com", acceptedTerms = false });
        using var login = await app.PostAsync("sign-ins", new { email = "asha" });

        Assert.Equal(["acceptedTerms", "email", "name"], await ProblemsAsync(nothing));
        Assert.Equal(["acceptedTerms", "email", "name"], await ProblemsAsync(wrong));
        Assert.Equal(["email"], await ProblemsAsync(login));
        Assert.Empty(await app.MessagesAsync());
        Assert.Equal(0, await app.QueryAsync(database => database.Attempts.CountAsync(Token)));
    }

    [Fact]
    public async Task A_role_in_the_request_changes_nothing()
    {
        await using var app = await IdentityApp.StartAsync(stack);

        using var response = await app.PostAsync(
            "sign-ups", new { name = "Vikram", email = "vikram@example.com", acceptedTerms = true, role = "admin" });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal([nameof(SendEmailCode)], await app.MessagesAsync());
        // The sample account only: the code has not been entered.
        Assert.Equal(1, await app.QueryAsync(database => database.Accounts.CountAsync(Token)));
    }

    [Fact]
    public async Task A_known_address_gets_the_same_answer_and_email()
    {
        await using var app = await IdentityApp.StartAsync(stack);

        using var known = await app.SignUpAsync(IdentityApp.Known);
        using var unknown = await app.SignUpAsync(IdentityApp.Unknown);

        await Answers.AssertAlikeAsync(known, unknown);
        Assert.Equal([nameof(SendEmailCode), nameof(SendEmailCode)], await app.MessagesAsync());
    }

    private static async Task<IEnumerable<string>> ProblemsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Token);
        return problem!.Errors.Keys.Order();
    }
}
