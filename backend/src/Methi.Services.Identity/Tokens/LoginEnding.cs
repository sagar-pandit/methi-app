using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Methi.Services.Identity.Tokens;

/// <summary>
/// Ends the whole login when the gateway ends one of its tokens. OpenIddict alone ends only that token, and a
/// login can have two that work, when one was renewed twice at the same moment.
/// </summary>
public class LoginEnding(IOpenIddictAuthorizationManager logins) : IOpenIddictServerHandler<HandleRevocationRequestContext>
{
    public async ValueTask HandleAsync(HandleRevocationRequestContext context)
    {
        if (context.GenericTokenPrincipal?.GetAuthorizationId() is { } id
            && await logins.FindByIdAsync(id, context.CancellationToken) is { } login)
        {
            await logins.TryRevokeAsync(login, context.CancellationToken);
        }
    }
}
