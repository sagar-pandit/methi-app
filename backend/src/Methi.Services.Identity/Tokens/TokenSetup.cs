using System.Security.Cryptography;
using Methi.Services.Identity.Codes;
using Methi.Services.Identity.Data;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Server;
using OpenIddict.Validation.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Methi.Services.Identity.Tokens;

/// <summary>Sets up OpenIddict, which signs, renews and ends the tokens.</summary>
public static class TokenSetup
{
    /// <summary>For whom access tokens are: Methi's services.</summary>
    public const string Audience = "methi-api";

    public const string RolesClaim = "roles";

    // Services accept a token for 30 seconds longer. Together, a changed role shows within 5 minutes.
    private static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromSeconds(270);
    private static readonly TimeSpan LoginLifetime = TimeSpan.FromDays(30);

    public static void AddTokens(this WebApplicationBuilder builder)
    {
        // Below Warning, OpenIddict writes codes to the log. Set here, so that no general setting changes it.
        builder.Logging.AddFilter("OpenIddict", LogLevel.Warning);
        AddOptions(builder);
        builder.Services.AddScoped<CodeChecker>();
        builder.Services.AddOpenIddict()
            .AddCore(core => core.UseEntityFrameworkCore().UseDbContext<IdentityDbContext>())
            .AddServer(AddServer)
            .AddValidation(validation =>
            {
                validation.UseLocalServer();
                validation.UseAspNetCore();
                validation.AddAudiences(Audience);
            });
        builder.Services.AddAuthentication(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
        builder.Services.AddAuthorization();
    }

    private static void AddServer(OpenIddictServerBuilder server)
    {
        server.SetTokenEndpointUris("connect/token").SetRevocationEndpointUris("connect/revoke");
        server.AllowCustomFlow(GatewayClient.CodeGrant).AllowRefreshTokenFlow();
        server.RegisterScopes(Scopes.Profile, Scopes.Email);
        server.SetAccessTokenLifetime(AccessTokenLifetime);
        // Counted from the code. Renewing does not start 30 new days.
        server.SetRefreshTokenLifetime(LoginLifetime).DisableSlidingRefreshTokenExpiration();
        // Services read the access token themselves. Refresh tokens stay encrypted.
        server.DisableAccessTokenEncryption();
        // Right after OpenIddict has put its own error names into the standard ones.
        server.AddEventHandler<ApplyTokenResponseContext>(handler => handler.UseSingletonHandler<TokenOutcomes>()
            .SetOrder(OpenIddictServerHandlers.Exchange.NormalizeErrorResponse.Descriptor.Order + 1));
        server.AddEventHandler<HandleRevocationRequestContext>(handler => handler.UseScopedHandler<LoginEnding>()
            .SetOrder(OpenIddictServerHandlers.Revocation.RevokeToken.Descriptor.Order + 1));
        // Requests stay inside the local stack, where the constitution allows plain HTTP.
        server.UseAspNetCore().EnableTokenEndpointPassthrough().DisableTransportSecurityRequirement();
    }

    private static void AddOptions(WebApplicationBuilder builder)
    {
        var isDevelopment = builder.Environment.IsDevelopment();
        builder.Services.AddOptions<TokenOptions>()
            .Bind(builder.Configuration.GetSection(TokenOptions.Section))
            .Validate(
                options => options.IsComplete || (isDevelopment && options.SigningKeyPath.Length == 0),
                "Tokens needs Issuer, SigningKeyPath and EncryptionKeyPath. Run scripts/setup-sign-in.ps1.")
            .ValidateOnStart();
        builder.Services.AddOptions<OpenIddictServerOptions>()
            .Configure<IOptions<TokenOptions>>((server, tokens) => UseKeys(server, tokens.Value));
    }

    private static void UseKeys(OpenIddictServerOptions server, TokenOptions tokens)
    {
        server.Issuer = tokens.Issuer.Length > 0 ? new Uri(tokens.Issuer) : null;
        server.SigningCredentials.Add(new SigningCredentials(
            ReadKey(tokens.SigningKeyPath), SecurityAlgorithms.RsaSha256));
        server.EncryptionCredentials.Add(new EncryptingCredentials(
            ReadKey(tokens.EncryptionKeyPath), SecurityAlgorithms.RsaOAEP, SecurityAlgorithms.Aes256CbcHmacSha512));
    }

    private static RsaSecurityKey ReadKey(string path)
    {
        var rsa = RSA.Create(3072);
        if (path.Length > 0)
        {
            rsa.ImportFromPem(File.ReadAllText(path));
        }

        return new RsaSecurityKey(rsa);
    }
}
