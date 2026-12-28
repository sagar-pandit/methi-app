using Methi.Messaging;
using Methi.Services.Identity.Accounts;
using Methi.Services.Identity.Cleanup;
using Methi.Services.Identity.Codes;
using Methi.Services.Identity.Data;
using Methi.Services.Identity.Tokens;
using Methi.Shared;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<IdentityDbContext>(options => options.UseSqlServer(
    builder.Configuration.GetConnectionString("Default"),
    sqlServer => sqlServer.EnableRetryOnFailure()));
builder.AddMethiMessaging<IdentityDbContext>();
builder.AddCodes();
builder.AddTokens();
builder.Services.AddScoped<AccountAdmin>();
builder.Services.AddHostedService<CleanupWorker>();

var app = builder.Build();

if (args.Contains(GatewayClient.Argument))
{
    await using var scope = app.Services.CreateAsyncScope();
    await GatewayClient.RegisterAsync(
        scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>(),
        app.Configuration["Tokens:GatewaySecret"],
        app.Lifetime.ApplicationStopping);
    app.Logger.LogInformation("Registered {Client}", GatewayClient.Id);
    return;
}

app.UseServiceDefaults();
// Added here, after the error handlers, so that a refusal is answered with Problem Details.
app.UseAuthentication();
app.UseAuthorization();
app.MapReadinessCheck();
app.MapCodes();
app.MapTokens();
app.MapAccountAdmin();

await app.RunAsync();
