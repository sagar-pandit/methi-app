using System.Net.Http.Json;
using System.Text.Json;
using Methi.Messaging.Contracts;
using Methi.Messaging.Store;
using Methi.Services.Identity.Accounts;
using Methi.Services.Identity.Codes;
using Methi.Services.Identity.Data;
using Methi.Services.Identity.Tokens;
using Methi.Tests;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using OpenIddict.Abstractions;

namespace Methi.Services.Identity.IntegrationTests;

/// <summary>
/// Identity with a database of its own and a clock that the test moves. It has no broker, so the messages
/// stay readable in the outbox.
/// </summary>
public sealed class IdentityApp : IAsyncDisposable
{
    public const string Known = "asha@example.com";
    public const string Unknown = "nobody@example.com";

    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _connectionString;
    private readonly Dictionary<string, string> _settings;

    private IdentityApp(string connectionString, Dictionary<string, string> settings)
    {
        (_connectionString, _settings) = (connectionString, settings);
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", connectionString);
            builder.UseSetting("RabbitMQ:Host", "");
            foreach (var (name, value) in settings)
            {
                builder.UseSetting(name, value);
            }

            builder.ConfigureTestServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));
                services.AddSingleton<ILoggerProvider>(Logs);
            });
        });
        Client = _factory.CreateClient();
    }

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero));
    public RecordedLogs Logs { get; } = new();
    public HttpClient Client { get; }
    public IServiceProvider Services => _factory.Services;

    /// <summary>The account of <see cref="Known"/>, a customer.</summary>
    public Guid KnownId { get; } = new("50000000-0000-0000-0000-000000000001");

    /// <summary>Starts with one account, for <see cref="Known"/>, and with the gateway registered.</summary>
    public static async Task<IdentityApp> StartAsync(
        ContainerStack stack, Dictionary<string, string>? settings = null)
    {
        var app = new IdentityApp(stack.NewDatabase(), settings ?? []);
        await app.QueryAsync(async database =>
        {
            await ContainerStack.CreateDatabaseAsync(() => database.Database.MigrateAsync(Token));
            database.Add(new Account
            {
                Id = app.KnownId,
                Email = Known,
                Name = "Asha Rao",
                TermsVersion = "1",
                Roles = [new AccountRole { AccountId = app.KnownId, Role = Role.Customer }],
            });
            return await database.SaveChangesAsync(Token);
        });
        await using var scope = app.Services.CreateAsyncScope();
        await GatewayClient.RegisterAsync(
            scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>(), Gateway.Secret, Token);
        return app;
    }

    /// <summary>Another start of the service, with the same database and settings.</summary>
    public IdentityApp StartAgain() => new(_connectionString, _settings);

    public Task<HttpResponseMessage> SignUpAsync(string email, string name = "Vikram Nair") =>
        PostAsync("sign-ups", new { name, email, acceptedTerms = true });

    public Task<HttpResponseMessage> LogInAsync(string email) => PostAsync("sign-ins", new { email });

    public Task<HttpResponseMessage> ResendAsync(Guid attemptId) =>
        Client.PostAsync($"/api/v1/email-codes/{attemptId}/resend", content: null, Token);

    public Task<HttpResponseMessage> PostAsync(string path, object body) =>
        Client.PostAsJsonAsync($"/api/v1/{path}", body, Token);

    public async Task<T> QueryAsync<T>(Func<IdentityDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<IdentityDbContext>());
    }

    /// <summary>The names of the queued messages, oldest first.</summary>
    public Task<List<string>> MessagesAsync() => QueryAsync(database =>
        database.Set<OutboxMessage>().OrderBy(row => row.Sequence).Select(row => row.Type).ToListAsync(Token));

    /// <summary>The queued emails with a code, oldest first.</summary>
    public async Task<List<SendEmailCode>> CodesAsync()
    {
        var bodies = await QueryAsync(database => database.Set<OutboxMessage>()
            .Where(row => row.Type == nameof(SendEmailCode)).OrderBy(row => row.Sequence)
            .Select(row => row.Payload).ToListAsync(Token));
        return bodies.ConvertAll(body => JsonSerializer.Deserialize<SendEmailCode>(body, MessageJson.Options)!);
    }

    public async Task<string> LastCodeAsync() => (await CodesAsync())[^1].Code;

    public Task<Account> AccountAsync(string email) => QueryAsync(database =>
        database.Accounts.AsNoTracking().Include(row => row.Roles).SingleAsync(row => row.Email == email, Token));

    public Task<Attempt> AttemptAsync(Guid id) =>
        QueryAsync(database => database.Attempts.AsNoTracking().SingleAsync(row => row.Id == id, Token));

    /// <summary>Whether this code would be accepted for the attempt.</summary>
    public async Task<bool> FitsAsync(Guid attemptId, string code)
    {
        var attempt = await AttemptAsync(attemptId);
        return Services.GetRequiredService<CodeMaker>().Hash(attemptId, code).SequenceEqual(attempt.CodeHash);
    }

    public static async Task<CodeSent> ReadAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<CodeSent>(Token))!;

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _factory.DisposeAsync();
    }
}
