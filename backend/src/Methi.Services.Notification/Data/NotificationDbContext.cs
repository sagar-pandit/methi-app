using Methi.Messaging.Store;
using Microsoft.EntityFrameworkCore;

namespace Methi.Services.Notification.Data;

/// <summary>The Notification database, <c>methi_notification</c>.</summary>
public class NotificationDbContext(DbContextOptions<NotificationDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.AddInbox();
        // Nothing is sent from here yet, but the messaging library looks for this table.
        modelBuilder.AddOutbox();
    }
}
