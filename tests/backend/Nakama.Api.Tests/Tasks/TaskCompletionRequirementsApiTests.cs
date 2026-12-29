using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Nakama.Api.Modules.Activity.Features;
using Nakama.Api.Modules.Notifications;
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
        var reviewTask = (await admin.GetFromJsonAsync<TaskResponse>(route))!;
        var missingCorrection = await admin.PostAsJsonAsync($"{route}/request-changes", new { version = reviewTask.Version, correction = "  " });
        Assert.Equal(HttpStatusCode.BadRequest, missingCorrection.StatusCode);
        var correction = new { version = reviewTask.Version, correction = "Attach the signed report" };
        Assert.Equal(HttpStatusCode.Forbidden, (await member.PostAsJsonAsync($"{route}/request-changes", correction)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{route}/request-changes", correction)).StatusCode);
        var returned = (await admin.GetFromJsonAsync<TaskResponse>(route))!;
        Assert.Equal("InProgress", returned.Status);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(route, new
        {
            title = returned.Title, priority = returned.Priority, version = returned.Version,
            completionRequirement = returned.CompletionRequirement, completionInstructions = "Attach the signed test report"
        })).StatusCode);

        var feed = (await member.GetFromJsonAsync<ActivityFeedResponse>($"{route}/changes"))!;
        Assert.Collection(feed.Items,
            item =>
            {
                Assert.Equal("TaskCompletionRequirementsUpdated", item.ActivityType);
                Assert.Equal("Attach the test report", item.Metadata!.Value.GetProperty("before").GetProperty("instructions").GetString());
                Assert.Equal("Attach the signed test report", item.Metadata.Value.GetProperty("after").GetProperty("instructions").GetString());
            },
            item =>
            {
                Assert.Equal("TaskChangesRequested", item.ActivityType);
                Assert.Equal(correction.correction, item.Metadata!.Value.GetProperty("correction").GetString());
            });
        var notices = (await member.GetFromJsonAsync<NotificationFeedResponse>("/api/me/notifications"))!;
        foreach (var entry in feed.Items)
        {
            var notice = Assert.Single(notices.Items, item => item.Type == entry.ActivityType);
            Assert.Equal(entry.Id, notice.Metadata!.Value.GetProperty("activityId").GetGuid());
            var target = (await member.GetFromJsonAsync<ActivityFeedResponse>($"{route}/changes?changeId={entry.Id}"))!;
            Assert.Equal(entry.Id, Assert.Single(target.Items).Id);
            using var anonymous = factory.CreateAnonymousClient();
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"{route}/changes?changeId={entry.Id}")).StatusCode);
        }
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
        Assert.Empty((await admin.GetFromJsonAsync<ActivityFeedResponse>($"{route}/changes"))!.Items);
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
