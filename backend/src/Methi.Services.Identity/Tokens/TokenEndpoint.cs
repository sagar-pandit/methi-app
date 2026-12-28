using System.Security.Claims;
using Methi.Services.Identity.Accounts;
using Methi.Services.Identity.Codes;
using Methi.Services.Identity.Data;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Methi.Services.Identity.Tokens;

/// <summary>
/// <c>POST /connect/token</c>. OpenIddict has already checked the gateway's secret and the refresh token. What is
/// left is whose tokens these are.
/// </summary>
public static class TokenEndpoint
{
    private const string Scheme = OpenIddictServerAspNetCoreDefaults.AuthenticationScheme;

    public static void MapTokens(this IEndpointRouteBuilder app) => app.MapPost("/connect/token", HandleAsync);

    private static Task<IResult> HandleAsync(
        HttpContext context, CodeChecker checker, IdentityDbContext database, CancellationToken cancellationToken)
    {
        var request = context.GetOpenIddictServerRequest()!;
        return request.IsRefreshTokenGrantType()
            ? RenewAsync(context, database, cancellationToken)
            : ExchangeCodeAsync(request, checker, cancellationToken);
    }

    private static async Task<IResult> ExchangeCodeAsync(
        OpenIddictRequest request, CodeChecker checker, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse((string?)request["attempt_id"], out var attemptId)
            || (string?)request["email_code"] is not { Length: > 0 } code)
        {
            return Refuse(Errors.InvalidRequest);
        }

        var (result, account) = await checker.CheckAsync(attemptId, code, cancellationToken);
        if (account is null)
        {
            return Refuse(result == CodeResult.Wrong ? "code_wrong" : "code_ended");
        }

        var identity = new ClaimsIdentity(Scheme);
        identity.SetScopes(request.GetScopes());
        return Issue(identity, account);
    }

    // The account is read again, so that new tokens hold the roles of now.
    private static async Task<IResult> RenewAsync(
        HttpContext context, IdentityDbContext database, CancellationToken cancellationToken)
    {
        var login = (await context.AuthenticateAsync(Scheme)).Principal!;
        var id = Guid.Parse(login.GetClaim(Claims.Subject)!);
        var account = await database.Accounts.AsNoTracking().Include(row => row.Roles)
            .SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        return account is null
            ? Refuse(Errors.InvalidGrant)
            : Issue(new ClaimsIdentity(login.Claims, Scheme), account);
    }

    private static IResult Issue(ClaimsIdentity identity, Account account)
    {
        identity.SetClaim(Claims.Subject, account.Id.ToString())
            .SetClaim(Claims.Name, account.Name)
            .SetClaim(Claims.Email, account.Email)
            .SetClaims(TokenSetup.RolesClaim, [.. account.Roles.Select(role => role.Role)]);
        identity.SetResources(TokenSetup.Audience);
        identity.SetDestinations(_ => [Destinations.AccessToken, Destinations.IdentityToken]);
        return Results.SignIn(new ClaimsPrincipal(identity), authenticationScheme: Scheme);
    }

    private static IResult Refuse(string error) => Results.Forbid(
        new AuthenticationProperties(new Dictionary<string, string?>
        {
            [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
        }),
        [Scheme]);
}
