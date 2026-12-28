using Methi.Services.Identity.Codes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace Methi.Services.Identity.Tests;

public class CodeMakerTests
{
    private const string Key = "a-key-for-tests-only-123";
    private readonly Guid _attempt = Guid.NewGuid();

    [Fact]
    public void A_code_has_six_digits_and_differs_each_time()
    {
        var codes = Enumerable.Range(0, 1000).Select(_ => CodeMaker.NewCode()).ToList();

        Assert.All(codes, code => Assert.Matches("^[0-9]{6}$", code));
        // Equal ones are possible, but not many. Starting zeros are kept.
        Assert.True(codes.Distinct().Count() > 950);
        Assert.Contains(codes, code => code[0] == '0');
    }

    [Fact]
    public void A_hash_depends_on_the_code_the_attempt_and_the_key()
    {
        var hash = Maker(Key).Hash(_attempt, "123456");

        Assert.Equal(32, hash.Length);
        Assert.Equal(hash, Maker(Key).Hash(_attempt, "123456"));
        Assert.NotEqual(hash, Maker(Key).Hash(_attempt, "123457"));
        Assert.NotEqual(hash, Maker(Key).Hash(Guid.NewGuid(), "123456"));
        Assert.NotEqual(hash, Maker(Key + "4").Hash(_attempt, "123456"));
    }

    [Fact]
    public void Without_a_key_each_start_has_its_own() =>
        Assert.NotEqual(Maker("").Hash(_attempt, "123456"), Maker("").Hash(_attempt, "123456"));

    [Theory]
    [InlineData("Production", "")]
    [InlineData("Production", "too-short")]
    [InlineData("Development", "too-short")]
    public void The_service_does_not_start_with_a_weak_key(string environment, string key)
    {
        using var keys = new TestKeys();
        using var factory = Service(environment, key, keys);

        var exception = Assert.Throws<OptionsValidationException>(() => factory.Services);

        Assert.Contains("Codes:HashKey", exception.Message);
    }

    [Theory]
    [InlineData("Production", Key)]
    [InlineData("Development", "")]
    public void The_service_starts_with_a_good_key_and_in_development_without(string environment, string key)
    {
        using var keys = new TestKeys();
        using var factory = Service(environment, key, keys);

        Assert.NotNull(factory.Services);
    }

    private static CodeMaker Maker(string key) => new(Options.Create(new CodeOptions { HashKey = key }));

    private static WebApplicationFactory<Program> Service(string environment, string key, TestKeys keys) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("Codes:HashKey", key);
            builder.UseSetting("RabbitMQ:Host", "");
            foreach (var (name, value) in keys.Settings)
            {
                builder.UseSetting(name, value);
            }
        });
}
