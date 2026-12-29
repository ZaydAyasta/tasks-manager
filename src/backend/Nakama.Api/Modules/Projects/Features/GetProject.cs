using Microsoft.EntityFrameworkCore;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.Modules.Identity.Authentication;
using Nakama.Api.Modules.Projects.Domain;

namespace Nakama.Api.Modules.Projects.Features;

internal static class GetProject
{
    public static void MapEndpoint(RouteGroupBuilder group) => group.MapGet("/{id:guid}", HandleAsync);

    private static async Task<IResult> HandleAsync(Guid id, NakamaDbContext dbContext, ICurrentUser currentUser, CancellationToken cancellationToken)
    {
        var project = await dbContext.Projects.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (project is null)
        {
            return ProjectEndpointHelpers.ProjectNotFound(id);
        }
        if (!await ProjectAccess.CanAccessAsync(dbContext, id, currentUser, cancellationToken))
            return ProjectEndpointHelpers.Problem("project-forbidden", "No tienes acceso a este proyecto.", StatusCodes.Status403Forbidden);

        var members = await (from member in dbContext.ProjectMembers.AsNoTracking()
                             join user in dbContext.Users.AsNoTracking() on member.UserId equals user.Id
                             where member.ProjectId == id
                             orderby member.JoinedAt
                             select new ProjectMemberResponse(member.UserId, user.FullName, user.Email, member.Role.ToString(), member.JoinedAt, user.AvatarVersion, user.Areas))
            .ToListAsync(cancellationToken);
        var lead = members.Single(member => member.Role == nameof(ProjectRole.Owner));
        var owner = new ProjectOwnerResponse(lead.UserId, lead.FullName);

        return Results.Ok(new ProjectDetailResponse(
            project.Id, project.Name, project.Description, project.Status.ToString(), project.StartDate, project.EndDate,
            owner, members, project.CreatedAt, project.UpdatedAt, project.Version));
    }
}
