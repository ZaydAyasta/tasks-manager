using Microsoft.EntityFrameworkCore;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.Modules.Projects.Domain;
using Nakama.Api.Modules.Activity;
using Nakama.Api.Modules.Activity.Domain;
using Nakama.Api.Modules.Identity.Authentication;
using DomainTaskStatus = Nakama.Api.Modules.Tasks.Domain.TaskStatus;

namespace Nakama.Api.Modules.Projects.Features;

internal static class RemoveProjectMember
{
    public static void MapEndpoint(RouteGroupBuilder group) => group.MapDelete("/{projectId:guid}/members/{userId:guid}", HandleAsync).RequireAuthorization(Policies.Admin);

    private static async Task<IResult> HandleAsync(Guid projectId, Guid userId, NakamaDbContext dbContext, IActivityRecorder activities, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        if (await ProjectEndpointHelpers.FindProjectForUpdateAsync(dbContext, projectId, cancellationToken) is null)
        {
            return ProjectEndpointHelpers.ProjectNotFound(projectId);
        }

        var member = await dbContext.ProjectMembers.SingleOrDefaultAsync(item => item.ProjectId == projectId && item.UserId == userId, cancellationToken);
        if (member is null)
        {
            return ProjectEndpointHelpers.Problem("project-member-not-found", "El usuario no pertenece al proyecto.", StatusCodes.Status404NotFound);
        }

        if (member.Role == ProjectRole.Owner)
        {
            return ProjectEndpointHelpers.OwnerCannotBeRemoved();
        }

        if (await (from stageMember in dbContext.StageMembers
                   join stage in dbContext.Stages on stageMember.StageId equals stage.Id
                   where stage.ProjectId == projectId && stageMember.UserId == userId
                   select stageMember.Id).AnyAsync(cancellationToken))
        {
            return ProjectEndpointHelpers.Problem("project-member-still-assigned-to-stages", "El usuario sigue asignado a etapas del proyecto.", StatusCodes.Status409Conflict);
        }

        if (await dbContext.TaskAssignees.AnyAsync(assignee => assignee.UserId == userId && dbContext.Tasks.Any(task => task.Id == assignee.TaskId && task.ProjectId == projectId &&
            task.Status != DomainTaskStatus.Completed && task.Status != DomainTaskStatus.Cancelled), cancellationToken))
        {
            return ProjectEndpointHelpers.Problem("project-member-still-assigned", "El usuario sigue asignado a tareas del proyecto.", StatusCodes.Status409Conflict);
        }

        dbContext.ProjectMembers.Remove(member);
        activities.Record(projectId, null, ActivityType.ProjectMemberRemoved, new { memberUserId = userId });
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }
}
