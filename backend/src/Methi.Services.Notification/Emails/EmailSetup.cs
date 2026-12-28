using Methi.Messaging;
using Methi.Messaging.Contracts;
using Methi.Messaging.Rabbit;
using Methi.Services.Notification.Data;

namespace Methi.Services.Notification.Emails;

/// <summary>What sending emails needs.</summary>
public static class EmailSetup
{
    public static void AddEmails(this IHostApplicationBuilder builder)
    {
        builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.Section));
        builder.Services.AddSingleton<EmailSender>();
        builder.AddMethiMessaging<NotificationDbContext>()
            .Consume(Topology.Email)
            .Handle<SendEmailCode, EmailHandlers>()
            .Handle<SendNoAccountEmail, EmailHandlers>();
    }
}
