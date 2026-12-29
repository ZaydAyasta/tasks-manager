using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Nakama.Api.Modules.Projects.Features;
using Nakama.Api.Modules.Tasks.Features;
using Nakama.Api.Tests.Identity;
using Xunit;

namespace Nakama.Api.Tests.Tasks;

[Collection(PostgresCollection.Name)]
public sealed class TaskCompletionRequirementsApiTests(PostgresApiFactory factory)
{
    [PostgresFact]
    public async Task Review_and_evidence_requires_a_file_and_allows_requesting_changes()
    {
        await factory.ResetDatabaseAsync();
        using var admin = factory.CreateClient();
        var assignee = await factory.CreateUserAsync(admin, "evidence-assignee@nakama.test");
        using var member = await factory.CreateAuthenticatedClientAsync(assignee.Email, PostgresApiFactory.DefaultPassword);
        var (project, stage) = await CreateProjectWithStage(admin);
        (await admin.PostAsJsonAsync($"/api/projects/{project.Id}/members", new { userId = assignee.Id })).EnsureSuccessStatusCode();
        var creation = await admin.PostAsJsonAsync($"/api/projects/{project.Id}/tasks", new
        {
            stageId = stage.Id, title = "Document the test", priority = "Medium", assigneeIds = new[] { assignee.Id },
            completionRequirement = "ReviewAndEvidence", completionInstructions = "Attach the test report"
        });
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
        var task = (await creation.Content.ReadFromJsonAsync<TaskResponse>())!;
        var route = $"/api/tasks/{task.Id}";
        Assert.Equal("ReviewAndEvidence", task.CompletionRequirement);
        Assert.Equal("Attach the test report", task.CompletionInstructions);

        Assert.Equal(HttpStatusCode.NoContent, (await Act(member, route, "start")).StatusCode);
        var noReview = await Act(admin, route, "complete");
        Assert.Equal(HttpStatusCode.Conflict, noReview.StatusCode);
        Assert.Contains("task-review-required", await noReview.Content.ReadAsStringAsync());
        var missing = await Act(member, route, "submit-review");
        Assert.Equal(HttpStatusCode.Conflict, missing.StatusCode);
        Assert.Contains("task-evidence-required", await missing.Content.ReadAsStringAsync());
        using var content = new MultipartFormDataContent();
        using var file = new ByteArrayContent(Encoding.UTF8.GetBytes("Test report"));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        content.Add(file, "file", "report.txt");
        var upload = await member.PostAsync($"{route}/attachments", content);
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var report = (await upload.Content.ReadFromJsonAsync<TaskAttachmentResponse>())!;
        Assert.Equal(HttpStatusCode.NoContent, (await Act(member, route, "submit-review")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Act(member, route, "complete")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Act(admin, route, "request-changes")).StatusCode);
        Assert.Equal("InProgress", (await admin.GetFromJsonAsync<TaskResponse>(route))!.Status);
        Assert.Equal(HttpStatusCode.NoContent, (await Act(member, route, "submit-review")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Act(admin, route, "complete")).StatusCode);
        Assert.Equal("Completed", (await admin.GetFromJsonAsync<TaskResponse>(route))!.Status);
        Assert.Equal(HttpStatusCode.Conflict, (await member.DeleteAsync($"{route}/attachments/{report.Id}")).StatusCode);
    }

    [PostgresFact]
    public async Task Optional_review_preserves_default_and_legacy_updates_and_allows_direct_completion()
    {
        await factory.ResetDatabaseAsync();
        using var admin = factory.CreateClient();
        var (project, stage) = await CreateProjectWithStage(admin);
        var tasks = $"/api/projects/{project.Id}/tasks";
        var legacy = (await (await admin.PostAsJsonAsync(tasks,
            new { stageId = stage.Id, title = "Legacy task", priority = "Medium" })).Content.ReadFromJsonAsync<TaskResponse>())!;
        Assert.Equal("Review", legacy.CompletionRequirement);
        var direct = (await (await admin.PostAsJsonAsync(tasks,
            new { stageId = stage.Id, title = "Direct task", priority = "Medium", completionRequirement = "None" })).Content.ReadFromJsonAsync<TaskResponse>())!;
        Assert.Equal("None", direct.CompletionRequirement);
        var route = $"/api/tasks/{direct.Id}";
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(route,
            new { title = "Updated title", priority = "Medium", version = direct.Version })).StatusCode);
        Assert.Equal("None", (await admin.GetFromJsonAsync<TaskResponse>(route))!.CompletionRequirement);
        Assert.Equal(HttpStatusCode.NoContent, (await Act(admin, route, "start")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Act(admin, route, "submit-review")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Act(admin, route, "complete")).StatusCode);
    }

    private static async Task<HttpResponseMessage> Act(HttpClient client, string route, string action)
    {
        var task = (await client.GetFromJsonAsync<TaskResponse>(route))!;
        return await client.PostAsJsonAsync($"{route}/{action}", new { version = task.Version });
    }

    private static async Task<(ProjectCreatedResponse Project, StageResponse Stage)> CreateProjectWithStage(HttpClient admin)
    {
        var created = await admin.PostAsJsonAsync("/api/projects", new { name = "Task requirements" });
        created.EnsureSuccessStatusCode();
        var project = (await created.Content.ReadFromJsonAsync<ProjectCreatedResponse>())!;
        var stage = await admin.PostAsJsonAsync($"/api/projects/{project.Id}/stages", new { name = "Delivery" });
        stage.EnsureSuccessStatusCode();
        return (project, (await stage.Content.ReadFromJsonAsync<StageResponse>())!);
    }
}
