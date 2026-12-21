using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.BuildingBlocks.Time;
using Nakama.Api.Modules.Notifications.Infrastructure;
using Nakama.Api.Modules.Identity.Domain;

namespace Nakama.Api.Modules.Notifications;

internal sealed class DesktopPushWorker(
    IServiceScopeFactory scopes, IDesktopPushTransport transport, IClock clock,
    IOptions<DesktopPushOptions> options, ILogger<DesktopPushWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled) return;

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(4));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<NakamaDbContext>();
                var now = clock.UtcNow;
                var jobs = await db.DesktopDeliveries.AsNoTracking().Where(item => item.DueAt <= now)
                    .OrderBy(item => item.DueAt).Take(20).ToListAsync(stoppingToken);
                foreach (var job in jobs)
                    await DeliverAsync(db, job, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Desktop notification job failed ({FailureType}).", exception.GetType().Name);
            }
        }
    }

    private async Task DeliverAsync(NakamaDbContext db, Domain.DesktopDelivery job, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var lease = now.AddMinutes(1);
        var row = db.DesktopDeliveries.Where(item => item.NotificationId == job.NotificationId && item.SubscriptionId == job.SubscriptionId);
        if (await row.Where(item => item.DueAt <= now)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.DueAt, lease)
                .SetProperty(item => item.Attempts, item => item.Attempts + 1), ct) == 0)
            return;

        var pending = await (
            from notification in db.Notifications.AsNoTracking()
            from device in db.DesktopSubscriptions.AsNoTracking()
            join user in db.Users on device.UserId equals user.Id
            where notification.Id == job.NotificationId && device.Id == job.SubscriptionId &&
                device.UserId == notification.RecipientUserId && notification.ReadAt == null &&
                user.IsActive && !user.MustChangePassword && user.SecurityVersion == device.SecurityVersion &&
                (notification.ProjectId == null || user.Role == UserRole.Admin ||
                    db.ProjectMembers.Any(member => member.ProjectId == notification.ProjectId && member.UserId == user.Id)) &&
                !db.RevokedSessions.Any(session => session.Fingerprint == device.SessionFingerprint) &&
                !db.NotificationPreferences.Any(preference => preference.UserId == device.UserId &&
                    preference.Type == notification.Type && !preference.IsEnabled)
            select new { notification, device }).SingleOrDefaultAsync(ct);

        var claimed = row.Where(item => item.DueAt == lease);
        if (pending is null || job.Attempts >= 4 || pending.notification.CreatedAt < now.AddHours(-6))
        {
            await claimed.ExecuteDeleteAsync(ct);
            return;
        }

        HttpStatusCode status;
        try
        {
            status = await transport.SendAsync(pending.device, pending.notification, ct);
        }
        catch (Exception exception) when ((exception is HttpRequestException or OperationCanceledException) && !ct.IsCancellationRequested)
        {
            status = HttpStatusCode.ServiceUnavailable;
        }

        if (status is HttpStatusCode.Gone or HttpStatusCode.NotFound)
        {
            await db.DesktopSubscriptions.Where(device => device.Id == job.SubscriptionId).ExecuteDeleteAsync(ct);
            await claimed.ExecuteDeleteAsync(ct);
        }
        else if (status == HttpStatusCode.TooManyRequests || (int)status >= 500)
        {
            var retryAt = now.AddSeconds(30 * (1 << job.Attempts));
            await claimed.ExecuteUpdateAsync(update => update.SetProperty(item => item.DueAt, retryAt), ct);
        }
        else
        {
            if ((int)status is < 200 or >= 300)
                logger.LogWarning("Desktop notification rejected by the push provider ({StatusCode}).", (int)status);
            await claimed.ExecuteDeleteAsync(ct);
        }
    }
}
