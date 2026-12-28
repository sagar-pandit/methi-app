extern alias CatalogApp;
extern alias IdentityApp;
extern alias OrderingApp;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Methi.Messaging.Contracts;
using Methi.Messaging.Store;
using Methi.Tests;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;
using CatalogDbContext = CatalogApp::Methi.Services.Catalog.Data.CatalogDbContext;
using GatewayClient = IdentityApp::Methi.Services.Identity.Tokens.GatewayClient;
using IdentityDbContext = IdentityApp::Methi.Services.Identity.Data.IdentityDbContext;
using OrderingDbContext = OrderingApp::Methi.Services.Ordering.Data.OrderingDbContext;

namespace Methi.Saga.IntegrationTests;

/// <summary>
/// Catalog and Ordering, unchanged, check tokens from Identity. They fetch its public keys themselves, as they
/// will in the local stack once their settings name Identity instead of Keycloak.
/// </summary>
public class IdentityTokenTests(ContainerStack stack)
{
    private const string Issuer = "http://localhost:5007/";
    private const string Secret = "gateway-secret-for-tests";
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Services_accept_the_tokens_and_allow_what_the_roles_allow()
    {
        await using var identity = await StartAsync<IdentityApp::Program, IdentityDbContext>("identity-sample-data.sql");
        await using var catalog = await StartAsync<CatalogApp::Program, CatalogDbContext>("catalog-sample-data.sql", identity);
        await using var ordering = await StartAsync<OrderingApp::Program, OrderingDbContext>(null, identity);
        await RegisterGatewayAsync(identity);

        // Customer pages, restaurant pages, administration in Catalog and in Ordering.
        await AssertAllowedAsync("customer@methi.local", customer: true);
        await AssertAllowedAsync("staff@methi.local", staff: true);
        await AssertAllowedAsync("admin@methi.local", admin: true);
        await AssertAllowedAsync("driver@methi.local");
        await AssertAllowedAsync("multi@methi.local", customer: true);

        async Task AssertAllowedAsync(string email, bool customer = false, bool staff = false, bool admin = false)
        {
            var (token, idToken) = await LogInAsync(identity, email);
            Assert.Equal(HttpStatusCode.OK, await GetAsync(ordering, "/api/v1/me", token));
            Assert.Equal(Allowed(customer), await GetAsync(ordering, "/api/v1/basket", token));
            Assert.Equal(Allowed(staff), await GetAsync(catalog, "/api/v1/staff/restaurant", token));
            Assert.Equal(Allowed(admin), await GetAsync(catalog, "/api/v1/admin/cities", token));
            Assert.Equal(
                admin ? HttpStatusCode.NotFound : HttpStatusCode.Forbidden,
                await GetAsync(ordering, $"/api/v1/admin/orders/{Guid.NewGuid()}", token));
            // The ID token is only for the gateway.
            Assert.Equal(HttpStatusCode.Unauthorized, await GetAsync(ordering, "/api/v1/me", idToken));
            Assert.Equal(HttpStatusCode.Unauthorized, await GetAsync(catalog, "/api/v1/admin/cities", idToken));
        }
    }

    private static HttpStatusCode Allowed(bool isAllowed) => isAllowed ? HttpStatusCode.OK : HttpStatusCode.Forbidden;

    private async Task<WebApplicationFactory<TProgram>> StartAsync<TProgram, TContext>(
        string? sampleData, WebApplicationFactory<IdentityApp::Program>? issuer = null)
        where TProgram : class
        where TContext : DbContext
    {
        var factory = new WebApplicationFactory<TProgram>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", stack.NewDatabase());
            builder.UseSetting("RabbitMQ:Host", "");
            builder.UseSetting("Jwt:Issuer", Issuer);
            builder.UseSetting("Jwt:MetadataAddress", $"{Issuer}.well-known/openid-configuration");
            // Only the way to Identity is different here: there is no network between them.
            builder.ConfigureTestServices(services => services.Configure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme,
                options => options.BackchannelHttpHandler = issuer?.Server.CreateHandler()));
        });
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<TContext>().Database;
        await ContainerStack.CreateDatabaseAsync(() => database.MigrateAsync(Token));
        if (sampleData is not null)
        {
            await database.ExecuteSqlRawAsync(
                await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, sampleData), Token), Token);
        }

        return factory;
    }

    private static async Task RegisterGatewayAsync(WebApplicationFactory<IdentityApp::Program> identity)
    {
        await using var scope = identity.Services.CreateAsyncScope();
        await GatewayClient.RegisterAsync(
            scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>(), Secret, Token);
    }

    private static async Task<(string Access, string Id)> LogInAsync(
        WebApplicationFactory<IdentityApp::Program> identity, string email)
    {
        using var client = identity.CreateClient();
        using var started = await client.PostAsJsonAsync("/api/v1/sign-ins", new { email }, Token);
        var attempt = await started.Content.ReadFromJsonAsync<JsonElement>(Token);
        using var answer = await client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = GatewayClient.CodeGrant,
            ["client_id"] = GatewayClient.Id,
            ["client_secret"] = Secret,
            ["scope"] = "openid",
            ["attempt_id"] = attempt.GetProperty("attemptId").GetString()!,
            ["email_code"] = await CodeForAsync(identity, email),
        }), Token);
        var tokens = await answer.Content.ReadFromJsonAsync<JsonElement>(Token);
        return (tokens.GetProperty("access_token").GetString()!, tokens.GetProperty("id_token").GetString()!);
    }

    // Without a broker, the message with the code stays in the outbox.
    private static async Task<string> CodeForAsync(WebApplicationFactory<IdentityApp::Program> identity, string email)
    {
        await using var scope = identity.Services.CreateAsyncScope();
        var messages = await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Set<OutboxMessage>()
            .Select(row => row.Payload).ToListAsync(Token);
        return messages.Select(body => JsonSerializer.Deserialize<SendEmailCode>(body, MessageJson.Options)!)
            .Single(message => message.Email == email).Code;
    }

    private static async Task<HttpStatusCode> GetAsync<TProgram>(
        WebApplicationFactory<TProgram> service, string path, string token)
        where TProgram : class
    {
        using var client = service.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.GetAsync(path, Token);
        return response.StatusCode;
    }
}
