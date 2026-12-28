using System.Security.Claims;
using Methi.Services.Identity.Codes;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Methi.Services.Identity.Accounts;

public record FindAccountRequest(string? Email);

public record AccountAnswer(Guid Id, string Email, string Name, IReadOnlyList<string> Roles)
{
    public static AccountAnswer From(Account account) =>
        new(account.Id, account.Email, account.Name, [.. account.Roles.Select(row => row.Role).Order()]);
}

/// <summary>Finding accounts and changing roles, for administrators (api/identity-service.openapi.yml).</summary>
public static class AdminEndpoints
{
    public static void MapAccountAdmin(this IEndpointRouteBuilder app)
    {
        var accounts = app.MapGroup("/api/v1/admin/accounts").RequireAuthorization();
        accounts.MapPost("/search", FindAsync);
        accounts.MapPut("/{accountId:guid}/roles/{role}", GiveAsync);
        accounts.MapDelete("/{accountId:guid}/roles/{role}", TakeAsync);
    }

    // A POST, so that the address does not end up in logs.
    private static async Task<IResult> FindAsync(
        FindAccountRequest request, ClaimsPrincipal caller, AccountAdmin admin, CancellationToken cancellationToken)
    {
        if (!await admin.IsAdminAsync(IdOf(caller), cancellationToken))
        {
            return NotAdmin();
        }

        if (!EmailAddress.TryRead(request.Email, out var email))
        {
            return Invalid("email", "Enter a valid email address.");
        }

        var account = await admin.FindAsync(email, cancellationToken);
        return account is null ? NoAccount() : TypedResults.Ok(AccountAnswer.From(account));
    }

    private static Task<IResult> GiveAsync(
        Guid accountId, string role, ClaimsPrincipal caller, AccountAdmin admin, CancellationToken cancellationToken) =>
        ChangeAsync(accountId, role, give: true, caller, admin, cancellationToken);

    private static Task<IResult> TakeAsync(
        Guid accountId, string role, ClaimsPrincipal caller, AccountAdmin admin, CancellationToken cancellationToken) =>
        ChangeAsync(accountId, role, give: false, caller, admin, cancellationToken);

    private static async Task<IResult> ChangeAsync(
        Guid accountId, string role, bool give, ClaimsPrincipal caller, AccountAdmin admin,
        CancellationToken cancellationToken)
    {
        if (!Role.All.Contains(role))
        {
            return Invalid("role", $"Use one of: {string.Join(", ", Role.All)}.");
        }

        var (result, account) = await admin.ChangeAsync(IdOf(caller), accountId, role, give, cancellationToken);
        return result switch
        {
            ChangeResult.Done => TypedResults.Ok(AccountAnswer.From(account!)),
            ChangeResult.NotAdmin => NotAdmin(),
            ChangeResult.NoAccount => NoAccount(),
            _ => TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "This is the last administrator.",
                extensions: new Dictionary<string, object?> { ["code"] = "last-admin" }),
        };
    }

    private static Guid IdOf(ClaimsPrincipal caller) => Guid.Parse(caller.FindFirstValue(Claims.Subject)!);

    private static IResult NotAdmin() =>
        TypedResults.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Only for administrators.");

    private static IResult NoAccount() =>
        TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "There is no such account.");

    private static IResult Invalid(string field, string problem) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [problem] });
}
