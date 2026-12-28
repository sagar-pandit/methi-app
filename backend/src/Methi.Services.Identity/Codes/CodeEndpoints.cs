using Methi.Services.Identity.Accounts;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Methi.Services.Identity.Codes;

public record SignUpRequest(string? Name, string? Email, bool? AcceptedTerms);

public record LogInRequest(string? Email);

public record CodeSent(Guid AttemptId, int ExpiresInSeconds, int ResendInSeconds);

/// <summary>
/// Starting to sign up or log in, and new codes. No answer tells whether an address has an account
/// (api/identity-service.openapi.yml).
/// </summary>
public static class CodeEndpoints
{
    private const string EmailProblem = "Enter a valid email address.";

    public static void MapCodes(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/sign-ups", SignUpAsync);
        app.MapPost("/api/v1/sign-ins", LogInAsync);
        app.MapPost("/api/v1/email-codes/{attemptId:guid}/resend", ResendAsync);
    }

    private static async Task<Results<Accepted<CodeSent>, ValidationProblem, ProblemHttpResult>> SignUpAsync(
        SignUpRequest request, CodeSender sender, HttpResponse response, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? "";
        var problems = new Dictionary<string, string[]>();
        if (name.Length is 0 or > Account.NameMaxLength)
        {
            problems["name"] = [$"Enter a name of 1 to {Account.NameMaxLength} characters."];
        }

        if (!EmailAddress.TryRead(request.Email, out var email))
        {
            problems["email"] = [EmailProblem];
        }

        if (request.AcceptedTerms is not true)
        {
            problems["acceptedTerms"] = ["Accept the terms to sign up."];
        }

        return problems.Count > 0
            ? TypedResults.ValidationProblem(problems)
            : Answer(await sender.SignUpAsync(email!, name, cancellationToken), response);
    }

    private static async Task<Results<Accepted<CodeSent>, ValidationProblem, ProblemHttpResult>> LogInAsync(
        LogInRequest request, CodeSender sender, HttpResponse response, CancellationToken cancellationToken) =>
        EmailAddress.TryRead(request.Email, out var email)
            ? Answer(await sender.LogInAsync(email, cancellationToken), response)
            : TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["email"] = [EmailProblem] });

    private static async Task<Results<Accepted<CodeSent>, ValidationProblem, ProblemHttpResult>> ResendAsync(
        Guid attemptId, CodeSender sender, HttpResponse response, CancellationToken cancellationToken) =>
        Answer(await sender.ResendAsync(attemptId, cancellationToken), response);

    private static Results<Accepted<CodeSent>, ValidationProblem, ProblemHttpResult> Answer(
        SendResult result, HttpResponse response)
    {
        switch (result)
        {
            case SendResult.Sent sent:
                return TypedResults.Accepted(
                    (string?)null,
                    new CodeSent(sent.AttemptId, (int)Attempt.CodeLifetime.TotalSeconds, sent.ResendInSeconds));
            case SendResult.TooSoon refused:
                response.Headers.RetryAfter = $"{refused.SecondsToWait}";
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status429TooManyRequests, title: "Wait before asking for another email.");
            default:
                return TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "Start again.");
        }
    }
}
