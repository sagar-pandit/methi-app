using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Methi.Services.Identity.Tokens;

/// <summary>The gateway, the only one that may exchange codes and renew or end logins.</summary>
public static class GatewayClient
{
    /// <summary>Run the service with this argument to register the gateway instead of serving.</summary>
    public const string Argument = "--register-gateway";

    public const string Id = "methi-gateway";

    /// <summary>The grant type for exchanging a code.</summary>
    public const string CodeGrant = "urn:methi:grant:email-code";

    /// <summary>Creates the client, or gives it the secret and rights it should have now.</summary>
    public static async Task RegisterAsync(
        IOpenIddictApplicationManager manager, string? secret, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);
        var client = new OpenIddictApplicationDescriptor
        {
            ClientId = Id,
            ClientSecret = secret,
            ClientType = ClientTypes.Confidential,
            Permissions =
            {
                Permissions.Endpoints.Token,
                Permissions.Endpoints.Revocation,
                Permissions.Prefixes.GrantType + CodeGrant,
                Permissions.GrantTypes.RefreshToken,
                Permissions.Scopes.Profile,
                Permissions.Scopes.Email,
            },
        };
        if (await manager.FindByClientIdAsync(Id, cancellationToken) is { } registered)
        {
            await manager.UpdateAsync(registered, client, cancellationToken);
        }
        else
        {
            await manager.CreateAsync(client, cancellationToken);
        }
    }
}
