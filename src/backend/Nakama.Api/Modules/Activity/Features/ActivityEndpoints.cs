using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.Modules.Activity.Domain;
using Nakama.Api.Modules.Identity.Authentication;
using Nakama.Api.Modules.Projects.Features;

namespace Nakama.Api.Modules.Activity.Features;

public sealed record ActivityActorResponse(Guid Id, string FullName, string Email, Guid? AvatarVersion = null);
public sealed record ActivityResponse(Guid Id, Guid ProjectId, Guid? TaskId, string ActivityType, ActivityActorResponse Actor, DateTimeOffset OccurredAt, JsonElement? Metadata);
public sealed record ActivityFeedResponse(IReadOnlyList<ActivityResponse> Items, string? NextCursor);

internal static class ActivityEndpoints
{
    public static void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/tasks/{taskId:guid}/activity", (Guid taskId, string? cursor, int? limit, NakamaDbContext db, ICurrentUser currentUser, CancellationToken ct) => GetFeed(taskId, true, cursor, limit, db, currentUser, ct)).WithTags("Activity").RequireAuthorization(Policies.AuthenticatedUser);
        app.MapGet("/api/tasks/{taskId:guid}/changes", (Guid taskId, string? cursor, Guid? changeId, NakamaDbContext db, ICurrentUser currentUser, CancellationToken ct) => GetFeed(taskId, true, cursor, null, db, currentUser, ct, true, changeId)).WithTags("Activity").RequireAuthorization(Policies.AuthenticatedUser);
        app.MapGet("/api/projects/{projectId:guid}/activity", (Guid projectId, string? cursor, int? limit, NakamaDbContext db, ICurrentUser currentUser, CancellationToken ct) => GetFeed(projectId, false, cursor, limit, db, currentUser, ct)).WithTags("Activity").RequireAuthorization(Policies.AuthenticatedUser);
    }

    private static async Task<IResult> GetFeed(Guid id, bool isTaskFeed, string? cursor, int? limit, NakamaDbContext db, ICurrentUser currentUser, CancellationToken ct, bool changesOnly = false, Guid? changeId = null)
    {
        var pageSize = Math.Clamp(limit ?? 50, 1, 100);
        var position = DecodeCursor(cursor);
        if (cursor is not null && position is null) return Results.Problem(type: "https://nakama/errors/activity-cursor-invalid", statusCode: 400);
        var projectId = isTaskFeed
            ? await db.Tasks.AsNoTracking().Where(x => x.Id == id).Select(x => (Guid?)x.ProjectId).SingleOrDefaultAsync(ct)
            : await db.Projects.AsNoTracking().Where(x => x.Id == id).Select(x => (Guid?)x.Id).SingleOrDefaultAsync(ct);
        if (projectId is null) return Results.Problem(type: isTaskFeed ? "https://nakama/errors/task-not-found" : "https://nakama/errors/project-not-found", statusCode: 404);
        if (!await ProjectAccess.CanAccessAsync(db, projectId.Value, currentUser, ct)) return Results.Problem(type: "https://nakama/errors/activity-forbidden", statusCode: 403);

        var query = from activity in db.ActivityLogs.AsNoTracking()
                    join user in db.Users.AsNoTracking() on activity.ActorUserId equals user.Id
                    where isTaskFeed ? activity.TaskId == id : activity.ProjectId == id
                    select new { activity, user };
        if (changesOnly)
            query = query.Where(x => x.activity.ActivityType == ActivityType.TaskCompletionRequirementsUpdated || x.activity.ActivityType == ActivityType.TaskChangesRequested);
        if (changeId is { } target)
            query = query.Where(x => x.activity.Id == target);
        if (position is { } value)
            query = query.Where(x => x.activity.OccurredAt < value.OccurredAt || (x.activity.OccurredAt == value.OccurredAt && x.activity.Id.CompareTo(value.Id) < 0));
        var items = await query.OrderByDescending(x => x.activity.OccurredAt).ThenByDescending(x => x.activity.Id).Take(pageSize + 1).ToListAsync(ct);
        var hasNext = items.Count > pageSize;
        var page = items.Take(pageSize).Select(x => new ActivityResponse(x.activity.Id, x.activity.ProjectId, x.activity.TaskId, x.activity.ActivityType.ToString(), new(x.user.Id, x.user.FullName, x.user.Email, x.user.AvatarVersion), x.activity.OccurredAt, ParseMetadata(x.activity.MetadataJson))).ToList();
        var last = page.LastOrDefault();
        return Results.Ok(new ActivityFeedResponse(page, hasNext && last is not null ? EncodeCursor(last.OccurredAt, last.Id) : null));
    }

    private static JsonElement? ParseMetadata(string? metadataJson) => metadataJson is null ? null : JsonDocument.Parse(metadataJson).RootElement.Clone();
    private static string EncodeCursor(DateTimeOffset occurredAt, Guid id) => Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new Cursor(occurredAt, id))));
    private static Cursor? DecodeCursor(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor)) return null;
        try { return JsonSerializer.Deserialize<Cursor>(Encoding.UTF8.GetString(Convert.FromBase64String(cursor))); }
        catch (FormatException) { return null; }
        catch (JsonException) { return null; }
    }

    private sealed record Cursor(DateTimeOffset OccurredAt, Guid Id);
}
