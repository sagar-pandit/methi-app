using System.Globalization;
using Methi.Messaging.Contracts;
using Methi.Messaging.Rabbit;
using Methi.Messaging.Store;
using Methi.Services.Notification.Data;
using Methi.Services.Notification.Emails;
using Methi.Tests;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Methi.Services.Notification.IntegrationTests;

/// <summary>Notification with a database and a virtual host of its own, and the shared test inbox.</summary>
public sealed class NotificationApp : IAsyncDisposable
{
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;
    private readonly WebApplicationFactory<Program> _factory;

    private NotificationApp(Dictionary<string, string?> settings) =>
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }

            builder.ConfigureTestServices(services => services.AddSingleton<ILoggerProvider>(Logs));
        });

    public RecordedLogs Logs { get; } = new();
    public RabbitConnection Rabbit => _factory.Services.GetRequiredService<RabbitConnection>();

    /// <summary>The settings in use, which a test may change while the service runs.</summary>
    public EmailOptions Email => _factory.Services.GetRequiredService<IOptions<EmailOptions>>().Value;

    public static async Task<NotificationApp> StartAsync(ContainerStack stack, Mailpit mailpit, int? smtpPort = null)
    {
        var settings = await stack.NewBrokerAsync();
        settings["ConnectionStrings:Default"] = stack.NewDatabase();
        settings["Email:Host"] = mailpit.Host;
        settings["Email:Port"] = (smtpPort ?? mailpit.SmtpPort).ToString(CultureInfo.InvariantCulture);
        await MigrateAsync(settings["ConnectionStrings:Default"]!);
        var app = new NotificationApp(settings);
        _ = app._factory.Services;
        return app;
    }

    public Task PublishAsync<TMessage>(TMessage message, Guid? messageId = null)
        where TMessage : IMessage => Broker.PublishAsync(Rabbit, message, messageId);

    /// <summary>Waits until so many messages are dealt with.</summary>
    public Task HandledAsync(int count) => ContainerStack.EventuallyAsync(
        async () =>
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
            return await database.Set<InboxMessage>().CountAsync(Token) == count;
        },
        $"{count} messages are handled");

    public Task LoggedAsync(string text) => ContainerStack.EventuallyAsync(
        () => Task.FromResult(Logs.Entries.Any(entry => entry.Text.Contains(text))), $"'{text}' is logged");

    public async Task<uint> CountAsync(string queue)
    {
        await using var channel = await Rabbit.CreateChannelAsync(Token);
        return await channel.MessageCountAsync(queue, Token);
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private static async Task MigrateAsync(string connectionString)
    {
        var options = new DbContextOptionsBuilder<NotificationDbContext>().UseSqlServer(connectionString).Options;
        await using var database = new NotificationDbContext(options);
        await ContainerStack.CreateDatabaseAsync(() => database.Database.MigrateAsync(Token));
    }
}
