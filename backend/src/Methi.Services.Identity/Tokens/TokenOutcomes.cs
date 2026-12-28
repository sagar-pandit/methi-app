using OpenIddict.Abstractions;
using OpenIddict.Server;
using Prometheus;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Methi.Services.Identity.Tokens;

/// <summary>Counts and logs how each token request ended, also those that OpenIddict refused itself.</summary>
public class TokenOutcomes(ILogger<TokenOutcomes> logger) : IOpenIddictServerHandler<ApplyTokenResponseContext>
{
    private static readonly Counter Requests = Metrics.CreateCounter(
        "methi_token_requests_total", "Requests for tokens by what became of them.", "grant", "outcome");

    public ValueTask HandleAsync(ApplyTokenResponseContext context)
    {
        var grant = Name(context.Request);
        var outcome = context.Response.Error ?? "ok";
        Requests.WithLabels(grant, outcome).Inc();
        logger.LogInformation("Token request with {Grant}: {Outcome}", grant, outcome);
        return default;
    }

    // The caller chose the grant type, so an unknown one is not repeated.
    private static string Name(OpenIddictRequest? request) => request?.GrantType switch
    {
        GatewayClient.CodeGrant => "code",
        OpenIddictConstants.GrantTypes.RefreshToken => "renewal",
        _ => "other",
    };
}
