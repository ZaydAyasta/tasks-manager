using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.BuildingBlocks.Time;

namespace Nakama.Api.Modules.Tasks.Infrastructure;

internal sealed record AttachmentCleanup(string StoredFileName, DateTimeOffset DueAt);

internal sealed class AttachmentCleanupConfiguration : IEntityTypeConfiguration<AttachmentCleanup>
{
    public void Configure(EntityTypeBuilder<AttachmentCleanup> builder)
    {
        builder.ToTable("attachment_cleanup");
        builder.HasKey(item => item.StoredFileName);
        builder.Property(item => item.StoredFileName).HasColumnName("stored_file_name").HasMaxLength(128);
        builder.Property(item => item.DueAt).HasColumnName("due_at");
        builder.HasIndex(item => item.DueAt);
    }
}

internal sealed class AttachmentCleanupWorker(
    IServiceScopeFactory scopes, IClock clock, ILogger<AttachmentCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<NakamaDbContext>();
                var storage = scope.ServiceProvider.GetRequiredService<IAttachmentStorage>();
                await ProcessDueAsync(db, storage, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Attachment cleanup failed ({FailureType}).", exception.GetType().Name);
            }
        }
    }

    internal async Task ProcessDueAsync(NakamaDbContext db, IAttachmentStorage storage, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var jobs = await db.AttachmentCleanup.AsNoTracking().Where(item => item.DueAt <= now)
            .OrderBy(item => item.DueAt).Take(20).ToListAsync(ct);
        foreach (var job in jobs)
        {
            var row = db.AttachmentCleanup.Where(item => item.StoredFileName == job.StoredFileName);
            var lease = now.AddMinutes(5);
            if (await row.Where(item => item.DueAt <= now)
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.DueAt, lease), ct) == 0)
                continue;

            try
            {
                if (!await db.TaskAttachments.AnyAsync(item => item.StoredFileName == job.StoredFileName, ct) &&
                    !await db.MailAttachments.AnyAsync(item => item.StoredFileName == job.StoredFileName, ct))
                    await storage.DeleteAsync(job.StoredFileName, ct);

                await row.Where(item => item.DueAt == lease).ExecuteDeleteAsync(ct);
            }
            catch (Exception exception) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning("Attachment cleanup will retry ({FailureType}).", exception.GetType().Name);
            }
        }
    }
}
