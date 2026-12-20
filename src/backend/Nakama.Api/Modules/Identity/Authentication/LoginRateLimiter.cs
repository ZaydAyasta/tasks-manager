using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Nakama.Api.BuildingBlocks.Persistence;

namespace Nakama.Api.Modules.Identity.Authentication;

public interface ILoginRateLimiter
{
    Task<bool> TryAcquireAsync(IPAddress? remoteIpAddress, string? identity, CancellationToken ct, bool passwordChange = false);
}

public sealed record LoginRateLimitSettings(int PermitLimit, int AccountPermitLimit, int IpPermitLimit, TimeSpan Window);

public sealed class LoginRateLimiter(NakamaDbContext db, LoginRateLimitSettings settings) : ILoginRateLimiter
{
    public async Task<bool> TryAcquireAsync(IPAddress? remoteIpAddress, string? identity, CancellationToken ct, bool passwordChange = false)
    {
        if (remoteIpAddress?.IsIPv4MappedToIPv6 == true)
            remoteIpAddress = remoteIpAddress.MapToIPv4();

        var ip = remoteIpAddress?.ToString() ?? "unknown";
        var account = identity?.Trim().ToLowerInvariant() ?? string.Empty;
        var operation = passwordChange ? "password" : "login";

        // Charge the broad IP budget first, even if a narrower budget denies the attempt.
        return await TakeAsync(Key(operation, "ip", ip), settings.IpPermitLimit, ct)
            && await TakeAsync(Key(operation, "pair", $"{ip}\n{account}"), settings.PermitLimit, ct)
            && await TakeAsync(Key(operation, "account", account), settings.AccountPermitLimit, ct);
    }

    private async Task<bool> TakeAsync(string key, int limit, CancellationToken ct)
    {
        var affected = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO login_attempt_windows (partition_key, attempts, expires_at)
            VALUES ({key}, 1, statement_timestamp() + {settings.Window})
            ON CONFLICT (partition_key) DO UPDATE SET
                attempts = CASE WHEN login_attempt_windows.expires_at <= statement_timestamp() THEN 1
                    ELSE login_attempt_windows.attempts + 1 END,
                expires_at = CASE WHEN login_attempt_windows.expires_at <= statement_timestamp() THEN EXCLUDED.expires_at
                    ELSE login_attempt_windows.expires_at END
            WHERE login_attempt_windows.expires_at <= statement_timestamp() OR login_attempt_windows.attempts < {limit}
            """, ct);
        return affected == 1;
    }

    private static string Key(string operation, string dimension, string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{operation}\n{dimension}\n{value}")));
}
