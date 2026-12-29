using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.BuildingBlocks.Time;
using Nakama.Api.Modules.Identity.Authentication;
using Nakama.Api.Modules.Identity.Domain;
using Nakama.Api.Modules.Projects.Features;

namespace Nakama.Api.Modules.Identity.Features;

internal sealed record UpdateUserAreasRequest(string[]? Areas);

internal static class UserProfileEndpoints
{
    internal const int MaxPhotoBytes = 512 * 1024;
    private static readonly string[] Areas = ["Ingeniería", "TI", "Recursos Humanos", "Gerencia", "Control Documentario", "Logística", "Contabilidad", "Planificación"];
    private static ReadOnlySpan<byte> PngSignature => [137, 80, 78, 71, 13, 10, 26, 10];

    internal static void MapEndpoints(IEndpointRouteBuilder app, RouteGroupBuilder admin)
    {
        admin.MapGet("/areas", () => Results.Ok(Areas));
        admin.MapPut("/{userId:guid}/areas", UpdateAreasAsync);

        var group = app.MapGroup("/api").WithTags("Profiles").RequireAuthorization(Policies.AuthenticatedUser);
        group.MapGet("/users/{userId:guid}/avatar", GetAvatarAsync);
        group.MapPut("/me/avatar", UploadAvatarAsync).DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(MaxPhotoBytes + 16 * 1024));
        group.MapDelete("/me/avatar", RemoveAvatarAsync);
    }

    private static async Task<IResult> UpdateAreasAsync(Guid userId, UpdateUserAreasRequest request, NakamaDbContext db, IClock clock, CancellationToken ct)
    {
        if (request.Areas is not { } areas || areas.Length > Areas.Length || areas.Any(area => !Areas.Contains(area)))
            return Results.Problem(title: "Selecciona áreas del catálogo.", statusCode: 400);
        var user = await db.Users.SingleOrDefaultAsync(item => item.Id == userId, ct);
        if (user is null) return Results.NotFound();
        user.SetAreas(Areas.Where(areas.Contains).ToArray(), clock);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return Results.Problem(title: "La cuenta cambió. Vuelve a cargarla.", statusCode: 409); }
        return Results.NoContent();
    }

    private static async Task<IResult> GetAvatarAsync(Guid userId, Guid? projectId, HttpContext http, NakamaDbContext db, ICurrentUser current, CancellationToken ct)
    {
        if (current.UserId != userId && !await CurrentUserAccess.IsActiveAdminAsync(db, current, ct))
        {
            if (projectId is not { } scope || !await ProjectAccess.CanAccessAsync(db, scope, current, ct))
                return Results.Forbid();

            var appearsInProject = await db.ProjectMembers.AnyAsync(member => member.ProjectId == scope && member.UserId == userId, ct) ||
                await db.ActivityLogs.AnyAsync(item => item.ProjectId == scope && item.ActorUserId == userId, ct) ||
                await db.TaskAssignees.AnyAsync(assignment => assignment.UserId == userId && db.Tasks.Any(task => task.Id == assignment.TaskId && task.ProjectId == scope), ct);
            if (!appearsInProject) return Results.Forbid();
        }

        var avatar = await db.UserAvatars.AsNoTracking().SingleOrDefaultAsync(item => item.UserId == userId, ct);
        if (avatar is null) return Results.NotFound();
        http.Response.Headers.CacheControl = "private, no-store";
        http.Response.Headers.XContentTypeOptions = "nosniff";
        return Results.File(avatar.Image, avatar.ContentType);
    }

    private static async Task<IResult> UploadAvatarAsync(IFormFile? file, NakamaDbContext db, ICurrentUser current, CancellationToken ct)
    {
        if (file is null || file.Length is <= 0 or > MaxPhotoBytes)
            return Results.Problem(title: "Elige una foto PNG o JPEG de hasta 512 KB.", statusCode: 400);
        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        var contentType = ReadImageType(bytes);
        if (contentType is null)
            return Results.Problem(title: "La foto debe ser una imagen PNG o JPEG.", statusCode: 400);

        return await SaveAvatarAsync(db, current, contentType, bytes, ct);
    }

    private static Task<IResult> RemoveAvatarAsync(NakamaDbContext db, ICurrentUser current, CancellationToken ct) =>
        SaveAvatarAsync(db, current, null, null, ct);

    private static async Task<IResult> SaveAvatarAsync(NakamaDbContext db, ICurrentUser current, string? contentType, byte[]? photo, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var rows = await db.Users.FromSqlInterpolated($"SELECT * FROM users WHERE id = {current.UserId} FOR NO KEY UPDATE").ToListAsync(ct);
        var user = rows.SingleOrDefault();
        if (user is not { IsActive: true, MustChangePassword: false }) return Results.Forbid();

        var avatar = await db.UserAvatars.SingleOrDefaultAsync(item => item.UserId == user.Id, ct);
        if (contentType is null || photo is null)
        {
            if (avatar is not null) db.UserAvatars.Remove(avatar);
            user.SetAvatarVersion(null);
        }
        else
        {
            if (avatar is null) db.UserAvatars.Add(new UserAvatar(user.Id, contentType, photo));
            else avatar.Replace(contentType, photo);
            user.SetAvatarVersion(Guid.NewGuid());
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Results.Ok(new { user.AvatarVersion });
    }

    private static string? ReadImageType(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 33 && bytes.StartsWith(PngSignature) && bytes[12..16].SequenceEqual("IHDR"u8)) return "image/png";
        if (bytes.Length >= 12 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255 && bytes[^2] == 255 && bytes[^1] == 217) return "image/jpeg";
        return null;
    }
}
