using System.Net.Http.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

[assembly: AssemblyFixture(typeof(Methi.Services.Notification.IntegrationTests.Mailpit))]

namespace Methi.Services.Notification.IntegrationTests;

public sealed record MailAddress(string Name, string Address);

public sealed record MailSummary(string ID);

public sealed record MailList(List<MailSummary> Messages);

public sealed record Mail(MailAddress From, List<MailAddress> To, List<MailAddress> Bcc, string Subject, string Text, string HTML);

/// <summary>The same test inbox as in Docker Compose. It refuses mail for addresses outside example.com.</summary>
public sealed class Mailpit : IAsyncLifetime
{
    private const int Smtp = 1025;
    private const int Web = 8025;

    private readonly IContainer _container = new ContainerBuilder("axllent/mailpit:v1.35.1")
        .WithPortBinding(Smtp, assignRandomHostPort: true)
        .WithPortBinding(Web, assignRandomHostPort: true)
        .WithEnvironment("MP_SMTP_ALLOWED_RECIPIENTS", "@example\\.com$")
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(
            request => request.ForPort(Web).ForPath("/readyz")))
        .Build();

    private readonly HttpClient _web = new();

    public string Host => _container.Hostname;
    public int SmtpPort => _container.GetMappedPublicPort(Smtp);

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        _web.BaseAddress = new Uri($"http://{Host}:{_container.GetMappedPublicPort(Web)}/api/v1/");
    }

    /// <summary>Every email to this address.</summary>
    public async Task<List<Mail>> ReadAsync(string address)
    {
        var token = TestContext.Current.CancellationToken;
        var found = await _web.GetFromJsonAsync<MailList>(
            $"search?query={Uri.EscapeDataString($"to:{address}")}", token);
        var mails = new List<Mail>();
        foreach (var summary in found!.Messages)
        {
            mails.Add((await _web.GetFromJsonAsync<Mail>($"message/{summary.ID}", token))!);
        }

        return mails;
    }

    public async ValueTask DisposeAsync()
    {
        _web.Dispose();
        await _container.DisposeAsync();
    }
}
