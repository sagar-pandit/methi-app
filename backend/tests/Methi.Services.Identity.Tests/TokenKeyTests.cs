using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace Methi.Services.Identity.Tests;

public class TokenKeyTests
{
    [Theory]
    [InlineData("Production", "Tokens:SigningKeyPath", "")]
    [InlineData("Production", "Tokens:EncryptionKeyPath", "missing.pem")]
    [InlineData("Production", "Tokens:Issuer", "")]
    [InlineData("Development", "Tokens:SigningKeyPath", "missing.pem")]
    public void The_service_does_not_start_without_keys_and_issuer(string environment, string setting, string value)
    {
        using var keys = new TestKeys();
        keys.Settings[setting] = value;
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("Codes:HashKey", "a-key-for-tests-only-123");
            builder.UseSetting("RabbitMQ:Host", "");
            foreach (var (name, text) in keys.Settings)
            {
                builder.UseSetting(name, text);
            }
        });

        var exception = Assert.Throws<OptionsValidationException>(() => factory.Services);

        Assert.Contains("setup-sign-in.ps1", exception.Message);
    }
}
