using System.Net;
using Methi.Messaging.Contracts;
using Methi.Services.Identity.Codes;
using Methi.Tests;

namespace Methi.Services.Identity.IntegrationTests;

public class LogInTests(ContainerStack stack)
{
    [Fact]
    public async Task An_account_gets_a_code()
    {
        await using var app = await IdentityApp.StartAsync(stack);

        using var response = await app.LogInAsync("Asha@example.com");

        var answer = await IdentityApp.ReadAsync(response);
        var message = Assert.Single(await app.CodesAsync());
        Assert.Equal(IdentityApp.Known, message.Email);
        Assert.True(await app.FitsAsync(answer.AttemptId, message.Code));
        var attempt = await app.AttemptAsync(answer.AttemptId);
        Assert.Equal((AttemptKind.LogIn, null, null), (attempt.Kind, attempt.Name, attempt.TermsAcceptedAt));
    }

    [Fact]
    public async Task Without_an_account_the_answer_is_the_same_and_the_email_differs()
    {
        await using var app = await IdentityApp.StartAsync(stack);

        using var known = await app.LogInAsync(IdentityApp.Known);
        using var unknown = await app.LogInAsync(IdentityApp.Unknown);

        Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);
        await Answers.AssertAlikeAsync(known, unknown);
        Assert.Equal([nameof(SendEmailCode), nameof(SendNoAccountEmail)], await app.MessagesAsync());
    }

    [Fact]
    public async Task Refusals_and_new_codes_are_the_same_too()
    {
        await using var app = await IdentityApp.StartAsync(stack);
        var known = await IdentityApp.ReadAsync(await app.LogInAsync(IdentityApp.Known));
        var unknown = await IdentityApp.ReadAsync(await app.LogInAsync(IdentityApp.Unknown));

        await Answers.AssertAlikeAsync(
            await app.LogInAsync(IdentityApp.Known), await app.LogInAsync(IdentityApp.Unknown));
        for (var sent = 1; sent <= SendLimit.MaxPerHour; sent++)
        {
            app.Clock.Advance(TimeSpan.FromSeconds(60));
            await Answers.AssertAlikeAsync(
                await app.ResendAsync(known.AttemptId), await app.ResendAsync(unknown.AttemptId));
        }

        Assert.Equal(SendLimit.MaxPerHour, (await app.MessagesAsync()).Count(type => type == nameof(SendNoAccountEmail)));
        Assert.Equal(SendLimit.MaxPerHour, (await app.CodesAsync()).Count);
    }
}
