using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.Modules.Identity.Authentication;
using Nakama.Api.Modules.Identity.Domain;
using Nakama.Api.Modules.Notifications.Domain;
using Nakama.Api.Modules.Notifications.Infrastructure;
using Npgsql;

namespace Nakama.Api.Modules.Notifications;

internal sealed record SubscribeDesktopRequest(string? Endpoint, string? PublicKey, string? AuthSecret);
internal sealed record DesktopDeviceRequest(string? Endpoint);

internal sealed class DesktopPushOptions
{
    public string? Subject { get; init; }
    public string? PublicKey { get; init; }
    public string? PrivateKey { get; init; }
    public bool Enabled => !string.IsNullOrWhiteSpace(Subject) || !string.IsNullOrWhiteSpace(PublicKey)
        || !string.IsNullOrWhiteSpace(PrivateKey);

    public bool IsValid()
    {
        if (!PushDestination.IsPublicKey(PublicKey) || !PushDestination.IsBase64Key(PrivateKey, 32) ||
            !Uri.TryCreate(Subject, UriKind.Absolute, out var subject) || subject.Scheme is not ("mailto" or "https"))
            return false;

        try
        {
            var bytes = WebEncoders.Base64UrlDecode(PublicKey!);
            using var key = ECDsa.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                D = WebEncoders.Base64UrlDecode(PrivateKey!),
                Q = new ECPoint { X = bytes[1..33], Y = bytes[33..] }
            });
            var proof = key.SignData("nakama-web-push"u8, HashAlgorithmName.SHA256);
            return key.VerifyData("nakama-web-push"u8, proof, HashAlgorithmName.SHA256);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}

internal static class DesktopPushEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/me/desktop-notifications").RequireAuthorization(Policies.AuthenticatedUser);
        group.MapGet("/", Get);
        group.MapPut("/", Subscribe).RequireRateLimiting("desktop-notifications")
            .WithMetadata(new RequestSizeLimitAttribute(4096));
        group.MapPost("/current", RestoreDevice).RequireRateLimiting("desktop-notifications")
            .WithMetadata(new RequestSizeLimitAttribute(4096));
        group.MapDelete("/", Unsubscribe).RequireRateLimiting("desktop-notifications");
    }

    private static async Task<IResult> RestoreDevice(DesktopDeviceRequest request, NakamaDbContext db, ICurrentUser me,
        HttpContext context, IOptions<DesktopPushOptions> options, CancellationToken ct)
    {
        var destination = PushDestination.Parse(request.Endpoint);
        if (destination is null) return Results.BadRequest();
        if (!int.TryParse(context.User.FindFirst("security_version")?.Value ?? "0", out var securityVersion))
            return Results.Unauthorized();

        var endpointHash = RevokedSession.FingerprintOf(destination.AbsoluteUri);
        var fingerprint = RevokedSession.FingerprintOf(me.CsrfToken);
        var subscribed = options.Value.Enabled && await db.DesktopSubscriptions
            .Where(device => device.UserId == me.UserId && device.EndpointHash == endpointHash && device.SecurityVersion == securityVersion
                && !db.RevokedSessions.Any(session => session.Fingerprint == device.SessionFingerprint)
                && !db.RevokedSessions.Any(session => session.Fingerprint == fingerprint))
            .ExecuteUpdateAsync(update => update.SetProperty(device => device.SessionFingerprint, fingerprint), ct) > 0;
        return Results.Ok(new { subscribed });
    }

    private static IResult Get(IOptions<DesktopPushOptions> options)
    {
        var enabled = options.Value.Enabled;
        return Results.Ok(new
        {
            available = enabled,
            publicKey = enabled ? options.Value.PublicKey : null
        });
    }

    private static async Task<IResult> Subscribe(SubscribeDesktopRequest request, NakamaDbContext db, ICurrentUser me, HttpContext context,
        IOptions<DesktopPushOptions> options, CancellationToken ct)
    {
        if (!options.Value.Enabled)
            return Results.Problem(title: "Los avisos de escritorio no están disponibles.", statusCode: 503);

        var destination = PushDestination.Parse(request.Endpoint);
        if (destination is null || !PushDestination.IsPublicKey(request.PublicKey) || !PushDestination.IsBase64Key(request.AuthSecret, 16))
            return Results.Problem(title: "La suscripción del navegador no es válida o no pertenece a un servicio compatible.", statusCode: 400);

        var fingerprint = RevokedSession.FingerprintOf(me.CsrfToken);
        var endpoint = destination.AbsoluteUri;
        var endpointHash = RevokedSession.FingerprintOf(endpoint);
        var subscription = await db.DesktopSubscriptions.SingleOrDefaultAsync(item => item.EndpointHash == endpointHash, ct);
        if (subscription is not null)
            return subscription.UserId == me.UserId && subscription.SessionFingerprint == fingerprint &&
                subscription.PublicKey == request.PublicKey && subscription.AuthSecret == request.AuthSecret
                ? Results.NoContent()
                : Results.Conflict();

        if (!int.TryParse(context.User.FindFirst("security_version")?.Value ?? "0", out var securityVersion))
            return Results.Unauthorized();

        // A renewed registration replaces the previous device address for this session.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await DeleteForSession(db, me.UserId, fingerprint, ct);
        db.DesktopSubscriptions.Add(new DesktopSubscription
        {
            UserId = me.UserId,
            SessionFingerprint = fingerprint,
            SecurityVersion = securityVersion,
            EndpointHash = endpointHash,
            Endpoint = endpoint,
            PublicKey = request.PublicKey!,
            AuthSecret = request.AuthSecret!
        });
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Results.NoContent();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Conflict();
        }
    }

    private static async Task<IResult> Unsubscribe(NakamaDbContext db, ICurrentUser me, CancellationToken ct)
    {
        await DeleteForSession(db, me.UserId, RevokedSession.FingerprintOf(me.CsrfToken), ct);
        return Results.NoContent();
    }

    internal static Task<int> DeleteForSession(NakamaDbContext db, Guid userId, string fingerprint, CancellationToken ct) =>
        db.DesktopSubscriptions.Where(item => item.UserId == userId && item.SessionFingerprint == fingerprint).ExecuteDeleteAsync(ct);
}
