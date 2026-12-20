using Microsoft.EntityFrameworkCore;
using Nakama.Api.BuildingBlocks.Persistence;

namespace Nakama.Api.Modules.Identity.Authentication;

internal sealed class LoginAttemptCleanupWorker(IServiceScopeFactory scopes, ILogger<LoginAttemptCleanupWorker> logger) : BackgroundService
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
                await DeleteExpiredAsync(db, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Expired login attempt cleanup failed ({FailureType}).", exception.GetType().Name);
            }
        }
    }

    internal static async Task DeleteExpiredAsync(NakamaDbContext db, CancellationToken ct)
    {
        const int batchSize = 1_000;
        int removed;
        do
        {
            removed = await db.Database.ExecuteSqlInterpolatedAsync($"""
                DELETE FROM login_attempt_windows
                WHERE partition_key IN (
                    SELECT partition_key FROM login_attempt_windows
                    WHERE expires_at <= statement_timestamp()
                    ORDER BY expires_at
                    LIMIT {batchSize} FOR UPDATE SKIP LOCKED
                )
                """, ct);
        } while (removed == batchSize);
    }
}
