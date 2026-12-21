using System.Net;
using System.Net.Http.Json;
using Nakama.Api.Modules.Identity.Features;
using Nakama.Api.Modules.Projects.Features;
using Nakama.Api.Tests.Identity;
using Nakama.Api.Modules.Tasks.Features;
using Xunit;

namespace Nakama.Api.Tests.Projects;

[Collection(PostgresCollection.Name)]
public sealed class ProjectsApiTests(PostgresApiFactory factory)
{
    [PostgresFact]
    public async Task Post_project_creates_owner_membership()
    {
        await factory.ResetDatabaseAsync();
        using var client = factory.CreateClient();
        var creator = await client.GetFromJsonAsync<MeResponse>("/api/auth/me");

        var response = await client.PostAsJsonAsync("/api/projects", new { name = "Portal", description = "Redesign", startDate = "2026-09-01", endDate = "2026-10-15"});
        var project = await response.Content.ReadFromJsonAsync<ProjectCreatedResponse>();
        var members = await client.GetFromJsonAsync<List<ProjectMemberResponse>>($"/api/projects/{project!.Id}/members");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Active", project.Status);
        Assert.Single(members!);
        Assert.Equal("Owner", members![0].Role);
        Assert.Equal(creator!.Id, members[0].UserId);
    }

    [PostgresFact]
    public async Task Post_project_rejects_invalid_dates()
    {
        await factory.ResetDatabaseAsync();
        using var client = factory.CreateClient();

        var invalidDates = await client.PostAsJsonAsync("/api/projects", new { name = "Portal", startDate = "2026-10-01", endDate = "2026-09-01"});

        Assert.Equal(HttpStatusCode.BadRequest, invalidDates.StatusCode);
    }

    [PostgresFact]
    public async Task Members_enforce_membership_and_owner_rules()
    {
        await factory.ResetDatabaseAsync();
        using var client = factory.CreateClient();
        var owner = await client.GetFromJsonAsync<MeResponse>("/api/auth/me");
        var member = await CreateUserAsync(client, "member@nakama.com");
        var inactiveMember = await CreateUserAsync(client, "inactive-member@nakama.com");
        var project = await CreateProjectAsync(client);
        await client.PostAsync($"/api/users/{inactiveMember.Id}/deactivate", null);

        var added = await client.PostAsJsonAsync($"/api/projects/{project.Id}/members", new { userId = member.Id });
        var duplicate = await client.PostAsJsonAsync($"/api/projects/{project.Id}/members", new { userId = member.Id });
        var inactive = await client.PostAsJsonAsync($"/api/projects/{project.Id}/members", new { userId = inactiveMember.Id });
        var ownerRemoval = await client.DeleteAsync($"/api/projects/{project.Id}/members/{owner!.Id}");
        var memberRemoval = await client.DeleteAsync($"/api/projects/{project.Id}/members/{member.Id}");

        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, inactive.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, ownerRemoval.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, memberRemoval.StatusCode);
    }

    [PostgresFact]
    public async Task Get_project_and_user_projects_return_related_data()
    {
        await factory.ResetDatabaseAsync();
        using var client = factory.CreateClient();
        var owner = await client.GetFromJsonAsync<MeResponse>("/api/auth/me");
        var outsider = await CreateUserAsync(client, "outsider@nakama.com");
        var project = await CreateProjectAsync(client);

        var detail = await client.GetFromJsonAsync<ProjectDetailResponse>($"/api/projects/{project.Id}");
        var ownerProjects = await client.GetFromJsonAsync<List<ProjectListItemResponse>>($"/api/users/{owner!.Id}/projects");
        var outsiderProjects = await client.GetFromJsonAsync<List<ProjectListItemResponse>>($"/api/users/{outsider.Id}/projects");

        Assert.Equal(owner!.Id, detail!.Owner.Id);
        Assert.Single(detail.Members);
        Assert.Single(ownerProjects!);
        Assert.Empty(outsiderProjects!);
    }

    [PostgresFact]
    public async Task Update_with_stale_version_returns_conflict()
    {
        await factory.ResetDatabaseAsync();
        using var client = factory.CreateClient();
        var project = await CreateProjectAsync(client);

        var firstUpdate = await client.PutAsJsonAsync($"/api/projects/{project.Id}", new { name = "Portal v2", version = project.Version });
        var staleUpdate = await client.PutAsJsonAsync($"/api/projects/{project.Id}", new { name = "Portal v3", version = project.Version });

        Assert.Equal(HttpStatusCode.NoContent, firstUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, staleUpdate.StatusCode);
    }

    [PostgresFact]
    public async Task Closing_requires_terminal_tasks_and_closed_project_rejects_structural_changes()
    {
        await factory.ResetDatabaseAsync();
        using var client = factory.CreateClient();
        var member = await CreateUserAsync(client, "closing-member@nakama.com");
        var project = await CreateProjectAsync(client);
        var stage = (await (await client.PostAsJsonAsync($"/api/projects/{project.Id}/stages",
            new { name = "Stage" })).Content.ReadFromJsonAsync<StageResponse>())!;
        var task = (await (await client.PostAsJsonAsync($"/api/projects/{project.Id}/tasks",
            new { stageId = stage.Id, title = "Open task", priority = "Medium" })).Content.ReadFromJsonAsync<TaskResponse>())!;

        foreach (var action in new[] { "complete", "cancel" })
        {
            var blocked = await client.PostAsJsonAsync($"/api/projects/{project.Id}/{action}", new { version = project.Version });
            Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
            Assert.Contains("project-open-tasks", await blocked.Content.ReadAsStringAsync());
        }

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync($"/api/tasks/{task.Id}/cancel", new { version = task.Version })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync($"/api/projects/{project.Id}/complete", new { version = project.Version })).StatusCode);
        var closed = (await client.GetFromJsonAsync<ProjectDetailResponse>($"/api/projects/{project.Id}"))!;
        Assert.Equal("Completed", closed.Status);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"/api/projects/{project.Id}", new { name = "Changed", version = closed.Version })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/projects/{project.Id}/members", new { userId = member.Id })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/projects/{project.Id}/tasks", new { stageId = stage.Id, title = "Late", priority = "Medium" })).StatusCode);
    }

    [PostgresFact]
    public async Task Concurrent_closure_and_task_creation_cannot_leave_an_open_task_in_a_closed_project()
    {
        await factory.ResetDatabaseAsync();
        using var client = factory.CreateClient();
        var project = await CreateProjectAsync(client);
        var stage = (await (await client.PostAsJsonAsync($"/api/projects/{project.Id}/stages",
            new { name = "Stage" })).Content.ReadFromJsonAsync<StageResponse>())!;
        var close = client.PostAsJsonAsync($"/api/projects/{project.Id}/complete", new { version = project.Version });
        var create = client.PostAsJsonAsync($"/api/projects/{project.Id}/tasks",
            new { stageId = stage.Id, title = "Concurrent task", priority = "Medium" });
        await Task.WhenAll(close, create);

        if (close.Result.StatusCode == HttpStatusCode.NoContent)
            Assert.Equal(HttpStatusCode.Conflict, create.Result.StatusCode);
        else
        {
            Assert.Equal(HttpStatusCode.Conflict, close.Result.StatusCode);
            Assert.Equal(HttpStatusCode.Created, create.Result.StatusCode);
        }
    }

    private static async Task<UserDetailResponse> CreateUserAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/users", new { fullName = email, email, role = "Collaborator", password = PostgresApiFactory.DefaultPassword });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<UserDetailResponse>())!;
    }

    private static async Task<ProjectCreatedResponse> CreateProjectAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/projects", new { name = "Portal"});
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProjectCreatedResponse>())!;
    }
}
