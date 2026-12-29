using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Nakama.Api.Modules.Activity.Features;
using Nakama.Api.Modules.Identity.Features;
using Nakama.Api.Modules.Notifications;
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
    public async Task Assigned_lead_is_visible_and_concurrent_transfers_produce_one_audited_winner()
    {
        await factory.ResetDatabaseAsync();
        using var admin = factory.CreateClient();
        var actor = (await admin.GetFromJsonAsync<MeResponse>("/api/auth/me"))!;
        var firstLead = await CreateUserAsync(admin, "first-lead@nakama.test");
        var replacement = await CreateUserAsync(admin, "replacement@nakama.test");
        var inactive = await CreateUserAsync(admin, "inactive@nakama.test");
        (await admin.PostAsync($"/api/users/{inactive.Id}/deactivate", null)).EnsureSuccessStatusCode();
        var invalid = await admin.PostAsJsonAsync("/api/projects", new { name = "Inactive lead", ownerUserId = inactive.Id });
        Assert.Equal(HttpStatusCode.Conflict, invalid.StatusCode);
        var creation = await admin.PostAsJsonAsync("/api/projects", new { name = "Lead selection", ownerUserId = firstLead.Id });
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
        var project = (await creation.Content.ReadFromJsonAsync<ProjectCreatedResponse>())!;
        Assert.Equal(firstLead.Id, project.Owner.Id);
        var route = $"/api/projects/{project.Id}";
        using var leadClient = await factory.CreateAuthenticatedClientAsync(firstLead.Email, PostgresApiFactory.DefaultPassword);
        var before = (await leadClient.GetFromJsonAsync<ProjectDetailResponse>(route))!;
        Assert.Equal(firstLead.Id, before.Owner.Id);
        Assert.Contains(before.Members, member => member.UserId == actor.Id && member.Role == "Member");

        var request = new { replacementUserId = replacement.Id, reason = "Rotation", version = project.Version };
        Assert.Equal(HttpStatusCode.Forbidden, (await leadClient.PutAsJsonAsync($"{route}/leadership", request)).StatusCode);
        var responses = await Task.WhenAll(admin.PutAsJsonAsync($"{route}/leadership", request),
            admin.PutAsJsonAsync($"{route}/leadership", new { replacementUserId = actor.Id, reason = "Rotation", version = project.Version }));
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NoContent);
        var conflict = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        Assert.Contains("project-version-conflict", await conflict.Content.ReadAsStringAsync());

        var after = (await admin.GetFromJsonAsync<ProjectDetailResponse>(route))!;
        var currentLead = Assert.Single(after.Members, member => member.Role == "Owner");
        Assert.Equal(after.Owner.Id, currentLead.UserId);
        Assert.Contains(after.Members, member => member.UserId == firstLead.Id && member.Role == "Member");
        var history = (await admin.GetFromJsonAsync<ActivityFeedResponse>($"{route}/activity"))!;
        var change = Assert.Single(history.Items, item => item.ActivityType == "ProjectLeadershipTransferred");
        Assert.Equal(actor.Id, change.Actor.Id);
        Assert.Equal(firstLead.Id, change.Metadata!.Value.GetProperty("previousOwnerUserId").GetGuid());
        Assert.Equal(currentLead.UserId, change.Metadata.Value.GetProperty("ownerUserId").GetGuid());
        Assert.Equal("Rotation", change.Metadata.Value.GetProperty("reason").GetString());
    }

    [PostgresFact]
    public async Task Removing_a_lead_checks_obligations_and_revokes_destinations_after_atomic_replacement()
    {
        await factory.ResetDatabaseAsync();
        using var admin = factory.CreateClient();
        var actor = (await admin.GetFromJsonAsync<MeResponse>("/api/auth/me"))!;
        var lead = await CreateUserAsync(admin, "retiring-lead@nakama.test");
        using var member = await factory.CreateAuthenticatedClientAsync(lead.Email, PostgresApiFactory.DefaultPassword);
        var projectResponse = await admin.PostAsJsonAsync("/api/projects", new { name = "Withdrawal", ownerUserId = lead.Id });
        var project = (await projectResponse.Content.ReadFromJsonAsync<ProjectCreatedResponse>())!;
        var route = $"/api/projects/{project.Id}";
        var stage = (await (await admin.PostAsJsonAsync($"{route}/stages", new { name = "Build" })).Content.ReadFromJsonAsync<StageResponse>())!;
        var stageMemberRoute = $"{route}/stages/{stage.Id}/members";
        (await admin.PostAsJsonAsync(stageMemberRoute, new { userId = lead.Id, role = "Responsible" })).EnsureSuccessStatusCode();
        var task = (await (await admin.PostAsJsonAsync($"{route}/tasks", new { stageId = stage.Id, title = "Open task", priority = "Medium", assigneeIds = new[] { lead.Id } })).Content.ReadFromJsonAsync<TaskResponse>())!;
        var taskRoute = $"/api/tasks/{task.Id}";
        using var multipart = new MultipartFormDataContent();
        using var evidence = new ByteArrayContent(Encoding.UTF8.GetBytes("Evidence"));
        evidence.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        multipart.Add(evidence, "file", "evidence.txt");
        var fileResponse = await member.PostAsync($"{taskRoute}/attachments", multipart);
        Assert.Equal(HttpStatusCode.Created, fileResponse.StatusCode);
        var file = (await fileResponse.Content.ReadFromJsonAsync<TaskAttachmentResponse>())!;
        var download = $"{taskRoute}/attachments/{file.Id}/download";
        Assert.Equal(HttpStatusCode.OK, (await member.GetAsync(download)).StatusCode);

        var memberRoute = $"{route}/members/{lead.Id}";
        var impact = (await admin.GetFromJsonAsync<ProjectMemberRemovalImpact>($"{memberRoute}/removal-impact"))!;
        Assert.Equal(task.Id, Assert.Single(impact.Tasks).Id);
        Assert.Equal(stage.Id, Assert.Single(impact.Stages).Id);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync($"{memberRoute}/removal-impact")).StatusCode);
        Assert.Equal(task.Id, Assert.Single((await admin.GetFromJsonAsync<List<ProjectTaskObligation>>($"{route}/closure-impact"))!).Id);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{route}/complete", new { version = project.Version })).StatusCode);
        var replacement = new { replacementUserId = actor.Id, reason = "Departure", version = project.Version };
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{memberRoute}/replace-and-remove", replacement)).StatusCode);
        Assert.Equal(lead.Id, (await admin.GetFromJsonAsync<ProjectDetailResponse>(route))!.Owner.Id);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{taskRoute}/cancel", new { version = task.Version })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{stageMemberRoute}/{lead.Id}")).StatusCode);
        var feed = (await member.GetFromJsonAsync<NotificationFeedResponse>("/api/me/notifications"))!;
        var prior = Assert.Single(feed.Items, item => item.Type == "TaskAssigned");
        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync(memberRoute)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{memberRoute}/replace-and-remove", replacement)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync(route)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync(taskRoute)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync(download)).StatusCode);
        Assert.Empty((await member.GetFromJsonAsync<NotificationFeedResponse>("/api/me/notifications"))!.Items);
        Assert.Equal(HttpStatusCode.NotFound, (await member.PostAsync($"/api/me/notifications/{prior.Id}/read", null)).StatusCode);
        var remaining = (await admin.GetFromJsonAsync<ProjectDetailResponse>(route))!;
        Assert.Equal(actor.Id, remaining.Owner.Id);
        Assert.Single(remaining.Members);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{route}/complete", new { version = remaining.Version })).StatusCode);
        var history = (await admin.GetFromJsonAsync<ActivityFeedResponse>($"{route}/activity"))!;
        Assert.Contains(history.Items, item => item.ActivityType == "ProjectMemberRemoved");
        Assert.Contains(history.Items, item => item.ActivityType == "ProjectCompleted");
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
