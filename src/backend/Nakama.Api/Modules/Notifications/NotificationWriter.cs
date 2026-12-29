using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.BuildingBlocks.Time;
using Nakama.Api.Modules.Notifications.Domain;

namespace Nakama.Api.Modules.Notifications;
public interface INotificationWriter{Task WriteAsync(IEnumerable<Guid> recipients,Guid? actor,NotificationType type,Guid? projectId,Guid? taskId,object? metadata,CancellationToken ct);}
internal sealed class NotificationWriter(NakamaDbContext db, IClock clock, IOptions<DesktopPushOptions> options) : INotificationWriter
{
    public async Task WriteAsync(IEnumerable<Guid> recipients, Guid? actor, NotificationType type, Guid? projectId,
        Guid? taskId, object? metadata, CancellationToken ct)
    {
        var ids = recipients.Where(id => id != Guid.Empty && id != actor).Distinct().ToArray();
        if (ids.Length == 0) return;

        var disabled = await db.NotificationPreferences
            .Where(item => ids.Contains(item.UserId) && item.Type == type && !item.IsEnabled)
            .Select(item => item.UserId).ToListAsync(ct);
        var allowed = ids.Except(disabled).ToArray();
        var json = metadata is null ? null : JsonSerializer.Serialize(metadata);
        var notifications = allowed.Select(id => Notification.Create(id, actor, type, projectId, taskId, json, clock)).ToArray();
        db.Notifications.AddRange(notifications);

        if (allowed.Length == 0 || type is not (NotificationType.TaskAssigned or NotificationType.TaskSubmittedForReview
            or NotificationType.TaskChangesRequested or NotificationType.TaskCompletionRequirementsUpdated or NotificationType.BlockerReported) || !options.Value.Enabled)
            return;

        var byUser = notifications.ToDictionary(notification => notification.RecipientUserId);
        var devices = await (from device in db.DesktopSubscriptions
            join user in db.Users on device.UserId equals user.Id
            where allowed.Contains(device.UserId) && user.IsActive && !user.MustChangePassword &&
                user.SecurityVersion == device.SecurityVersion &&
                !db.RevokedSessions.Any(session => session.Fingerprint == device.SessionFingerprint)
            select new { device.Id, device.UserId }).ToListAsync(ct);
        db.DesktopDeliveries.AddRange(devices.Select(device => new DesktopDelivery
        {
            NotificationId = byUser[device.UserId].Id,
            SubscriptionId = device.Id,
            DueAt = clock.UtcNow
        }));
    }
}
