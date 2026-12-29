using Microsoft.EntityFrameworkCore;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.Modules.Identity.Authentication;
using Nakama.Api.Modules.Projects.Domain;
using Nakama.Api.Modules.Tasks.Domain;
using WorkStatus = Nakama.Api.Modules.Tasks.Domain.TaskStatus;

namespace Nakama.Api.Modules.Projects.Features;

public sealed record ProjectTaskObligation(Guid Id, string Title, string Status);
public sealed record ProjectStageObligation(Guid Id, string Name, string Role);
public sealed record ProjectMemberRemovalImpact(IReadOnlyList<ProjectTaskObligation> Tasks, IReadOnlyList<ProjectStageObligation> Stages);

internal static class ProjectObligations
{
    public static void MapEndpoints(RouteGroupBuilder group)
    {
        group.MapGet("/{projectId:guid}/closure-impact", ClosureImpactAsync).RequireAuthorization(Policies.Admin);
        group.MapGet("/{projectId:guid}/members/{userId:guid}/removal-impact", RemovalImpactAsync).RequireAuthorization(Policies.Admin);
    }

    internal static IQueryable<WorkTask> OpenTasks(NakamaDbContext db, Guid projectId) => db.Tasks.AsNoTracking()
        .Where(task => task.ProjectId == projectId && task.Status != WorkStatus.Completed && task.Status != WorkStatus.Cancelled);

    internal static IQueryable<WorkTask> OpenMemberTasks(NakamaDbContext db, Guid projectId, Guid userId) =>
        OpenTasks(db, projectId).Where(task => db.TaskAssignees.Any(item => item.TaskId == task.Id && item.UserId == userId));

    internal static IQueryable<ProjectStageObligation> MemberStages(NakamaDbContext db, Guid projectId, Guid userId) =>
        from assignment in db.StageMembers.AsNoTracking()
        join stage in db.Stages.AsNoTracking() on assignment.StageId equals stage.Id
        where stage.ProjectId == projectId && assignment.UserId == userId
        orderby stage.Position, stage.Id
        select new ProjectStageObligation(stage.Id, stage.Name, assignment.Role.ToString());

    private static Task<List<ProjectTaskObligation>> ListTasksAsync(IQueryable<WorkTask> query, CancellationToken ct) =>
        query.OrderBy(task => task.Title).ThenBy(task => task.Id)
            .Select(task => new ProjectTaskObligation(task.Id, task.Title, task.Status.ToString())).ToListAsync(ct);

    private static async Task<IResult> ClosureImpactAsync(Guid projectId, NakamaDbContext db, CancellationToken ct)
    {
        if (!await db.Projects.AnyAsync(project => project.Id == projectId, ct)) return ProjectEndpointHelpers.ProjectNotFound(projectId);
        return Results.Ok(await ListTasksAsync(OpenTasks(db, projectId), ct));
    }

    private static async Task<IResult> RemovalImpactAsync(Guid projectId, Guid userId, NakamaDbContext db, CancellationToken ct)
    {
        if (!await db.Projects.AnyAsync(project => project.Id == projectId, ct)) return ProjectEndpointHelpers.ProjectNotFound(projectId);
        if (!await db.ProjectMembers.AnyAsync(member => member.ProjectId == projectId && member.UserId == userId, ct))
            return RemoveProjectMember.MemberNotFound();

        var tasks = await ListTasksAsync(OpenMemberTasks(db, projectId, userId), ct);
        var stages = await MemberStages(db, projectId, userId).ToListAsync(ct);
        return Results.Ok(new ProjectMemberRemovalImpact(tasks, stages));
    }
}
