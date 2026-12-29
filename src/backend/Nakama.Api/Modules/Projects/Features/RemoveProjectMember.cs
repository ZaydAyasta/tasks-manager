using Microsoft.EntityFrameworkCore;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.BuildingBlocks.Time;
using Nakama.Api.Modules.Projects.Domain;
using Nakama.Api.Modules.Activity;
using Nakama.Api.Modules.Activity.Domain;
using Nakama.Api.Modules.Identity.Authentication;

namespace Nakama.Api.Modules.Projects.Features;

internal static class RemoveProjectMember
{
    public static void MapEndpoint(RouteGroupBuilder group)
    {
        group.MapDelete("/{projectId:guid}/members/{userId:guid}", (Guid projectId, Guid userId,
            NakamaDbContext db, IClock clock, IActivityRecorder activities, CancellationToken ct) =>
            HandleAsync(projectId, userId, null, db, clock, activities, ct)).RequireAuthorization(Policies.Admin);
        group.MapPost("/{projectId:guid}/members/{userId:guid}/replace-and-remove", (Guid projectId, Guid userId,
            TransferProjectLeadershipRequest request, NakamaDbContext db, IClock clock, IActivityRecorder activities,
            CancellationToken ct) => HandleAsync(projectId, userId, request, db, clock, activities, ct)).RequireAuthorization(Policies.Admin);
    }

    internal static IResult MemberNotFound() => ProjectEndpointHelpers.Problem("project-member-not-found", "El usuario no pertenece al proyecto.", StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid projectId, Guid userId, TransferProjectLeadershipRequest? replacement,
        NakamaDbContext dbContext, IClock clock, IActivityRecorder activities, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var project = await ProjectEndpointHelpers.FindProjectForUpdateAsync(dbContext, projectId, cancellationToken);
        if (project is null) return ProjectEndpointHelpers.ProjectNotFound(projectId);

        var member = await dbContext.ProjectMembers.SingleOrDefaultAsync(item => item.ProjectId == projectId && item.UserId == userId, cancellationToken);
        if (member is null)
        {
            return MemberNotFound();
        }

        if (member.Role == ProjectRole.Owner && replacement is null) return ProjectEndpointHelpers.OwnerCannotBeRemoved();
        if (replacement is not null && (member.Role != ProjectRole.Owner || !ProjectEndpointHelpers.HasExpectedVersion(project, replacement.Version)))
            return ProjectEndpointHelpers.VersionConflict();

        if (await ProjectObligations.MemberStages(dbContext, projectId, userId).AnyAsync(cancellationToken))
        {
            return ProjectEndpointHelpers.Problem("project-member-still-assigned-to-stages", "El usuario sigue asignado a etapas del proyecto.", StatusCodes.Status409Conflict);
        }

        if (await ProjectObligations.OpenMemberTasks(dbContext, projectId, userId).AnyAsync(cancellationToken))
        {
            return ProjectEndpointHelpers.Problem("project-member-still-assigned", "El usuario sigue asignado a tareas del proyecto.", StatusCodes.Status409Conflict);
        }

        if (replacement is null) dbContext.ProjectMembers.Remove(member);
        else
        {
            var error = await TransferProjectLeadership.ApplyAsync(project, member, replacement, true, dbContext, clock, activities, cancellationToken);
            if (error is not null) return error;
        }

        var memberName = await dbContext.Users.Where(user => user.Id == userId).Select(user => user.FullName).SingleAsync(cancellationToken);
        activities.Record(projectId, null, ActivityType.ProjectMemberRemoved, new { memberUserId = userId, memberName });
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }
}
