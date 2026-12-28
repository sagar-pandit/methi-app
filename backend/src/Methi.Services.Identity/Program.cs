using Methi.Messaging;
using Methi.Services.Identity.Cleanup;
using Methi.Services.Identity.Codes;
using Methi.Services.Identity.Data;
using Methi.Shared;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<IdentityDbContext>(options => options.UseSqlServer(
    builder.Configuration.GetConnectionString("Default"),
    sqlServer => sqlServer.EnableRetryOnFailure()));
builder.AddMethiMessaging<IdentityDbContext>();
builder.AddCodes();
builder.Services.AddHostedService<CleanupWorker>();

var app = builder.Build();
app.UseServiceDefaults();
app.MapReadinessCheck();
app.MapCodes();

await app.RunAsync();
