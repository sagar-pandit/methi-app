using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Methi.Services.Identity.Tokens;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Methi.Services.Identity.IntegrationTests;

/// <summary>What the token endpoint answered: tokens or an error.</summary>
public record TokenAnswer(
    HttpStatusCode Status, string? Error, string? AccessToken, string? IdToken, string? RefreshToken, int ExpiresIn)
{
    /// <summary>The values of one claim in the access token.</summary>
    public string[] Claims(string name) => ValuesOf(AccessToken!, name);

    public static string[] ValuesOf(string token, string name) =>
        [.. new JsonWebToken(token).Claims.Where(claim => claim.Type == name).Select(claim => claim.Value)];
}

/// <summary>Plays the gateway, which exchanges codes and renews logins from stage 4 on.</summary>
public static class Gateway
{
    public const string Secret = "gateway-secret-for-tests";
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    public static Task<HttpResponseMessage> PostFormAsync(
        this IdentityApp app, string path, Dictionary<string, string> fields, string secret = Secret) =>
        app.Client.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string>(fields)
        {
            ["client_id"] = GatewayClient.Id,
            ["client_secret"] = secret,
        }), Token);

    public static Task<HttpResponseMessage> TryCodeAsync(this IdentityApp app, Guid attemptId, string code) =>
        app.PostFormAsync("/connect/token", CodeFields(attemptId, code));

    public static Dictionary<string, string> CodeFields(Guid attemptId, string code) => new()
    {
        ["grant_type"] = GatewayClient.CodeGrant,
        ["scope"] = "openid profile email offline_access",
        ["attempt_id"] = attemptId.ToString(),
        ["email_code"] = code,
    };

    public static async Task<TokenAnswer> ExchangeAsync(this IdentityApp app, Guid attemptId, string code) =>
        await ReadAsync(await app.TryCodeAsync(attemptId, code));

    public static async Task<TokenAnswer> RenewAsync(this IdentityApp app, string refreshToken) =>
        await ReadAsync(await app.PostFormAsync("/connect/token", new()
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
        }));

    public static async Task EndAsync(this IdentityApp app, string refreshToken) =>
        (await app.PostFormAsync("/connect/revoke", new() { ["token"] = refreshToken })).EnsureSuccessStatusCode();

    /// <summary>Goes all the way from the address to tokens.</summary>
    public static async Task<TokenAnswer> GetTokensAsync(this IdentityApp app, string email, bool isNew = false)
    {
        var started = await IdentityApp.ReadAsync(await (isNew ? app.SignUpAsync(email) : app.LogInAsync(email)));
        var answer = await app.ExchangeAsync(started.AttemptId, await app.LastCodeAsync());
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        return answer;
    }

    public static async Task<HttpResponseMessage> SendAsync(
        this IdentityApp app, HttpMethod method, string path, string? accessToken, HttpContent? body = null)
    {
        using var request = new HttpRequestMessage(method, $"/api/v1/admin/accounts/{path}") { Content = body };
        request.Headers.Authorization = accessToken is null ? null : new AuthenticationHeaderValue("Bearer", accessToken);
        return await app.Client.SendAsync(request, Token);
    }

    public static async Task<TokenAnswer> ReadAsync(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Token));
        string? Text(string name) => body.RootElement.TryGetProperty(name, out var value) ? value.GetString() : null;
        var expiresIn = body.RootElement.TryGetProperty("expires_in", out var seconds) ? seconds.GetInt32() : 0;
        return new TokenAnswer(
            response.StatusCode, Text("error"), Text("access_token"), Text("id_token"), Text("refresh_token"), expiresIn);
    }
}
