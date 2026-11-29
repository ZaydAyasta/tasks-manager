using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nakama.Api.Modules.Identity.Domain;
using Nakama.Api.Modules.Notifications.Domain;

namespace Nakama.Api.Modules.Notifications.Infrastructure;

internal sealed class DesktopSubscriptionConfiguration : IEntityTypeConfiguration<DesktopSubscription>
{
    public void Configure(EntityTypeBuilder<DesktopSubscription> builder)
    {
        builder.ToTable("desktop_subscriptions");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.SessionFingerprint).IsUnique();
        builder.HasIndex(x => x.EndpointHash).IsUnique();
        builder.Property(x => x.SessionFingerprint).HasMaxLength(64);
        builder.Property(x => x.EndpointHash).HasMaxLength(64);
        builder.Property(x => x.Endpoint).HasMaxLength(2048);
        builder.Property(x => x.PublicKey).HasMaxLength(87);
        builder.Property(x => x.AuthSecret).HasMaxLength(22);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class DesktopDeliveryConfiguration : IEntityTypeConfiguration<DesktopDelivery>
{
    public void Configure(EntityTypeBuilder<DesktopDelivery> builder)
    {
        builder.ToTable("desktop_deliveries");
        builder.HasKey(x => new { x.NotificationId, x.SubscriptionId });
        builder.HasIndex(x => x.DueAt);
        builder.HasOne<Notification>().WithMany().HasForeignKey(x => x.NotificationId).OnDelete(DeleteBehavior.Cascade);
        // A device can unsubscribe concurrently with a task update. The worker discards orphaned deliveries.
    }
}
