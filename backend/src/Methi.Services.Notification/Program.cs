using Methi.Messaging;
using Methi.Services.Notification.Data;
using Methi.Services.Notification.Emails;
using Methi.Shared;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<NotificationDbContext>(options => options.UseSqlServer(
    builder.Configuration.GetConnectionString("Default"),
    sqlServer => sqlServer.EnableRetryOnFailure()));
builder.AddEmails();

var app = builder.Build();
if (args.Contains(DeadLetterReplay.Argument))
{
    await app.ReplayDeadLettersAsync();
    return;
}

app.UseServiceDefaults();
app.MapReadinessCheck();

await app.RunAsync();
