using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.Modules.Identity.Authentication;
using Xunit;

namespace Nakama.Api.Tests.Identity;

[Collection(PostgresCollection.Name)]
public sealed class LoginRateLimiterTests(PostgresApiFactory factory)
{
    [PostgresFact]
    public async Task Concurrent_first_attempts_across_scopes_do_not_exceed_the_partition_limit()
    {
        await factory.ResetDatabaseAsync();
        var settings = new LoginRateLimitSettings(10, 30, 300, TimeSpan.FromMinutes(1));
        var acquiredPermits = 0;

        await Parallel.ForEachAsync(Enumerable.Range(0, 100), new ParallelOptions { MaxDegreeOfParallelism = 16 }, async (_, ct) =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var limiter = new LoginRateLimiter(scope.ServiceProvider.GetRequiredService<NakamaDbContext>(), settings);
            if (await limiter.TryAcquireAsync(IPAddress.Loopback, "concurrent@test.local", ct))
                Interlocked.Increment(ref acquiredPermits);
        });
        Assert.Equal(10, acquiredPermits);
    }

    [PostgresFact]
    public async Task Shared_office_ip_keeps_individual_accounts_independent_and_limits_email_spraying()
    {
        await factory.ResetDatabaseAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NakamaDbContext>();
        var limiter = new LoginRateLimiter(db, new LoginRateLimitSettings(2, 4, 5, TimeSpan.FromMinutes(1)));

        Assert.True(await limiter.TryAcquireAsync(IPAddress.Loopback, "first@test.local", default));
        Assert.True(await limiter.TryAcquireAsync(IPAddress.Loopback, " FIRST@TEST.LOCAL ", default));
        Assert.False(await limiter.TryAcquireAsync(IPAddress.Loopback.MapToIPv6(), "first@test.local", default));
        Assert.True(await limiter.TryAcquireAsync(IPAddress.Loopback, "second@test.local", default));
        Assert.True(await limiter.TryAcquireAsync(IPAddress.Loopback, "third@test.local", default));
        Assert.False(await limiter.TryAcquireAsync(IPAddress.Loopback, "fourth@test.local", default));
        Assert.True(await limiter.TryAcquireAsync(IPAddress.Parse("192.0.2.1"), "fourth@test.local", default));
    }

    [PostgresFact]
    public async Task Account_limit_is_shared_across_ips_and_limiter_instances()
    {
        await factory.ResetDatabaseAsync();
        var settings = new LoginRateLimitSettings(2, 3, 20, TimeSpan.FromMinutes(1));
        await using var firstScope = factory.Services.CreateAsyncScope();
        await using var secondScope = factory.Services.CreateAsyncScope();
        var first = new LoginRateLimiter(firstScope.ServiceProvider.GetRequiredService<NakamaDbContext>(), settings);
        var second = new LoginRateLimiter(secondScope.ServiceProvider.GetRequiredService<NakamaDbContext>(), settings);
        var firstIp = IPAddress.Parse("192.0.2.1");
        var secondIp = IPAddress.Parse("192.0.2.2");
        const string account = "target@test.local";

        Assert.True(await first.TryAcquireAsync(firstIp, account, default));
        Assert.True(await second.TryAcquireAsync(firstIp, account, default));
        Assert.False(await first.TryAcquireAsync(firstIp, account, default));
        Assert.True(await second.TryAcquireAsync(secondIp, account, default));
        Assert.False(await first.TryAcquireAsync(secondIp, account, default));
        Assert.False(await second.TryAcquireAsync(IPAddress.Parse("192.0.2.3"), account, default));
        Assert.True(await second.TryAcquireAsync(secondIp, "unrelated@test.local", default));
        Assert.True(await second.TryAcquireAsync(firstIp, account, default, passwordChange: true));
    }

    [PostgresFact]
    public async Task Expired_windows_reset_immediately_and_cleanup_removes_old_rows_in_batches()
    {
        await factory.ResetDatabaseAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NakamaDbContext>();
        var limiter = new LoginRateLimiter(db, new LoginRateLimitSettings(1, 2, 10, TimeSpan.FromMinutes(1)));

        Assert.True(await limiter.TryAcquireAsync(IPAddress.Loopback, "expired@test.local", default));
        Assert.False(await limiter.TryAcquireAsync(IPAddress.Loopback, "expired@test.local", default));
        await db.Database.ExecuteSqlRawAsync("UPDATE login_attempt_windows SET expires_at = statement_timestamp() - interval '1 second'");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO login_attempt_windows (partition_key, attempts, expires_at)
            SELECT 'expired-' || id, 1, statement_timestamp() - interval '1 second'
            FROM generate_series(1, 10000) AS id
            """);

        Assert.True(await limiter.TryAcquireAsync(IPAddress.Loopback, "expired@test.local", default));
        Assert.True(await limiter.TryAcquireAsync(IPAddress.Loopback, "new@test.local", default));
        await LoginAttemptCleanupWorker.DeleteExpiredAsync(db, default);
        Assert.Equal(5, await db.Set<LoginAttemptWindow>().CountAsync());
        Assert.False(await limiter.TryAcquireAsync(IPAddress.Loopback, "expired@test.local", default));
    }

    [PostgresFact]
    public async Task New_partition_rows_are_not_created_after_ip_limit_is_exhausted()
    {
        await factory.ResetDatabaseAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NakamaDbContext>();
        var limiter = new LoginRateLimiter(db, new LoginRateLimitSettings(2, 4, 3, TimeSpan.FromMinutes(1)));

        for (var i = 0; i < 3; i++)
            Assert.True(await limiter.TryAcquireAsync(IPAddress.Loopback, $"test-{i}@test.local", default));
        for (var i = 3; i < 20; i++)
            Assert.False(await limiter.TryAcquireAsync(IPAddress.Loopback, $"test-{i}@test.local", default));
        Assert.Equal(7, await db.Set<LoginAttemptWindow>().CountAsync());
    }
}
