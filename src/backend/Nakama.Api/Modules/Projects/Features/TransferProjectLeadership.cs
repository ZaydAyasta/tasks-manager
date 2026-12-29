using Microsoft.EntityFrameworkCore;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.BuildingBlocks.Time;
using Nakama.Api.Modules.Activity;
using Nakama.Api.Modules.Activity.Domain;
using Nakama.Api.Modules.Identity.Authentication;
using Nakama.Api.Modules.Projects.Domain;

namespace Nakama.Api.Modules.Projects.Features;

internal static class TransferProjectLeadership
{
    internal const int ReasonMaxLength = 500;

    public static void MapEndpoint(RouteGroupBuilder group) => group.MapPut("/{projectId:guid}/leadership", HandleAsync)
        .RequireAuthorization(Policies.Admin);

    private static async Task<IResult> HandleAsync(Guid projectId, TransferProjectLeadershipRequest request,
        NakamaDbContext db, IClock clock, IActivityRecorder activities, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var project = await ProjectEndpointHelpers.FindProjectForUpdateAsync(db, projectId, ct);
        if (project is null) return ProjectEndpointHelpers.ProjectNotFound(projectId);
        var owner = await db.ProjectMembers.SingleAsync(member => member.ProjectId == projectId && member.Role == ProjectRole.Owner, ct);

        var error = await ApplyAsync(project, owner, request, false, db, clock, activities, ct);
        if (error is not null) return error;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Results.NoContent();
    }

    // Call with the project row locked inside the transaction that saves the new owner and history.
    internal static async Task<IResult?> ApplyAsync(Project project, ProjectMember owner,
        TransferProjectLeadershipRequest request, bool removePreviousOwner, NakamaDbContext db,
        IClock clock, IActivityRecorder activities, CancellationToken ct)
    {
        if (ProjectEndpointHelpers.IsClosed(project)) return ProjectEndpointHelpers.ProjectClosed();
        if (!ProjectEndpointHelpers.HasExpectedVersion(project, request.Version)) return ProjectEndpointHelpers.VersionConflict();
        if (request.ReplacementUserId is not { } replacementId || replacementId == Guid.Empty || replacementId == owner.UserId)
            return ProjectEndpointHelpers.Validation("Selecciona un reemplazo distinto de la jefatura actual.");

        var reason = request.Reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length > ReasonMaxLength)
            return ProjectEndpointHelpers.Validation($"Indica un motivo de hasta {ReasonMaxLength} caracteres.");

        var replacement = await ProjectEndpointHelpers.FindUserForAssignmentAsync(db, replacementId, ct);
        if (replacement is null) return ProjectEndpointHelpers.UserNotFound(replacementId);
        if (!replacement.IsActive) return ProjectEndpointHelpers.UserInactive();

        var oldName = await db.Users.Where(user => user.Id == owner.UserId).Select(user => user.FullName).SingleAsync(ct);
        var nextMember = await db.ProjectMembers.SingleOrDefaultAsync(member => member.ProjectId == project.Id && member.UserId == replacementId, ct);
        if (removePreviousOwner) db.ProjectMembers.Remove(owner);
        else owner.BecomeMember();

        // Release the filtered unique index before promoting the replacement. Both writes commit together.
        await db.SaveChangesAsync(ct);
        if (nextMember is null)
            db.ProjectMembers.Add(ProjectMember.Create(project.Id, replacementId, ProjectRole.Owner, clock));
        else
            nextMember.BecomeOwner();

        project.LeadershipChanged(clock);
        activities.Record(project.Id, null, ActivityType.ProjectLeadershipTransferred,
            new { previousOwnerUserId = owner.UserId, previousOwnerName = oldName, ownerUserId = replacementId, ownerName = replacement.FullName, reason });
        return null;
    }
}
