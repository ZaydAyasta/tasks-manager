using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.BuildingBlocks.Time;
using Nakama.Api.Modules.Tasks.Infrastructure;
using Nakama.Api.Modules.Activity.Features;
using Nakama.Api.Modules.Identity.Domain;
using Nakama.Api.Modules.Identity.Features;
using Nakama.Api.Modules.Projects.Features;
using Nakama.Api.Modules.Tasks.Features;
using Nakama.Api.Tests.Identity;
using Xunit;

namespace Nakama.Api.Tests.Tasks;

[Collection(PostgresCollection.Name)]
public sealed class TaskCollaborationApiTests(PostgresApiFactory factory)
{
    [PostgresFact]
    public async Task Active_admin_without_project_membership_can_manage_comments_and_attachments()
    {
        await factory.ResetDatabaseAsync();
        using var projectAdmin = await factory.CreateAdminClientAsync();
        var collaborator = await factory.CreateUserAsync(projectAdmin, "collaboration-member@nakama.test");
        var externalAdmin = await factory.CreateUserAsync(
            projectAdmin,
            "collaboration-admin@nakama.test",
            UserRole.Admin);
        var setup = await Setup(projectAdmin, collaborator.Id);
        using var collaboratorClient = await factory.CreateAuthenticatedClientAsync(
            collaborator.Email,
            PostgresApiFactory.DefaultPassword);
        using var adminOutsideProject = await factory.CreateAuthenticatedClientAsync(
            externalAdmin.Email,
            PostgresApiFactory.DefaultPassword);

        var commentResponse = await collaboratorClient.PostAsJsonAsync(
            $"/api/tasks/{setup.Task.Id}/comments",
            new { content = "Comentario para revisión administrativa" });
        var comment = (await commentResponse.Content.ReadFromJsonAsync<TaskCommentResponse>())!;
        using var upload = Form("evidence.txt", "text/plain", "safe content");
        var attachmentResponse = await collaboratorClient.PostAsync(
            $"/api/tasks/{setup.Task.Id}/attachments",
            upload);
        var attachment = (await attachmentResponse.Content.ReadFromJsonAsync<TaskAttachmentResponse>())!;

        var comments = await adminOutsideProject.GetFromJsonAsync<TaskCommentFeedResponse>(
            $"/api/tasks/{setup.Task.Id}/comments");
        var download = await adminOutsideProject.GetAsync(
            $"/api/tasks/{setup.Task.Id}/attachments/{attachment.Id}/download");
        var deleteComment = await adminOutsideProject.DeleteAsync(
            $"/api/tasks/{setup.Task.Id}/comments/{comment.Id}");
        var deleteAttachment = await adminOutsideProject.DeleteAsync(
            $"/api/tasks/{setup.Task.Id}/attachments/{attachment.Id}");

        Assert.Equal(HttpStatusCode.Created, commentResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, attachmentResponse.StatusCode);
        Assert.Contains(comments!.Items, item => item.Id == comment.Id);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("safe content", await download.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NoContent, deleteComment.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleteAttachment.StatusCode);
    }

    [PostgresFact]
    public async Task Comments_trim_enforce_ownership_paginate_and_record_activity()
    {
        await factory.ResetDatabaseAsync(); using var admin = await factory.CreateAdminClientAsync(); var author = await factory.CreateUserAsync(admin, "comment-author@nakama.test"); var other = await factory.CreateUserAsync(admin, "comment-other@nakama.test"); var setup = await Setup(admin, author.Id); using var authorClient = await factory.CreateAuthenticatedClientAsync(author.Email, PostgresApiFactory.DefaultPassword); using var otherClient = await factory.CreateAuthenticatedClientAsync(other.Email, PostgresApiFactory.DefaultPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateAnonymousClient().PostAsJsonAsync($"/api/tasks/{setup.Task.Id}/comments", new { content = "x" })).StatusCode);
        var createdResponse = await authorClient.PostAsJsonAsync($"/api/tasks/{setup.Task.Id}/comments", new { content = "  Nota útil  " }); Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode); var created = (await createdResponse.Content.ReadFromJsonAsync<TaskCommentResponse>())!; Assert.Equal("Nota útil", created.Content); Assert.Equal(author.Id, created.Author.Id);
        Assert.Equal(HttpStatusCode.BadRequest, (await authorClient.PostAsJsonAsync($"/api/tasks/{setup.Task.Id}/comments", new { content = "   " })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherClient.PutAsJsonAsync($"/api/tasks/{setup.Task.Id}/comments/{created.Id}", new { content = "No" })).StatusCode);
        var edited = await authorClient.PutAsJsonAsync($"/api/tasks/{setup.Task.Id}/comments/{created.Id}", new { content = "Actualizada" }); Assert.Equal(HttpStatusCode.OK, edited.StatusCode); Assert.True((await edited.Content.ReadFromJsonAsync<TaskCommentResponse>())!.IsEdited);
        var feed = await authorClient.GetFromJsonAsync<TaskCommentFeedResponse>($"/api/tasks/{setup.Task.Id}/comments?limit=1"); Assert.Single(feed!.Items); Assert.Contains("CommentEdited", (await authorClient.GetFromJsonAsync<ActivityFeedResponse>($"/api/tasks/{setup.Task.Id}/activity"))!.Items.Select(x => x.ActivityType));
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/tasks/{setup.Task.Id}/comments/{created.Id}")).StatusCode); Assert.Contains("CommentDeleted", (await admin.GetFromJsonAsync<ActivityFeedResponse>($"/api/tasks/{setup.Task.Id}/activity"))!.Items.Select(x => x.ActivityType));
    }

    [PostgresFact]
    public async Task Attachments_validate_upload_download_and_delete_with_activity()
    {
        await factory.ResetDatabaseAsync(); using var admin = await factory.CreateAdminClientAsync(); var uploader = await factory.CreateUserAsync(admin, "attachment-owner@nakama.test"); var stranger = await factory.CreateUserAsync(admin, "attachment-stranger@nakama.test"); var setup = await Setup(admin, uploader.Id); using var client = await factory.CreateAuthenticatedClientAsync(uploader.Email, PostgresApiFactory.DefaultPassword); using var other = await factory.CreateAuthenticatedClientAsync(stranger.Email, PostgresApiFactory.DefaultPassword);
        using var bad = Form("bad.exe", "application/octet-stream", "x"); Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"/api/tasks/{setup.Task.Id}/attachments", bad)).StatusCode);
        using var wrongFormat = Form("nota.pdf", "application/pdf", "Plain text example");
        var rejected = await client.PostAsync($"/api/tasks/{setup.Task.Id}/attachments", wrongFormat);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        using var longName = Form(new string('a', 257) + ".txt", "text/plain", "Test content");
        var invalidName = await client.PostAsync($"/api/tasks/{setup.Task.Id}/attachments", longName);
        Assert.Equal(HttpStatusCode.BadRequest, invalidName.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<TaskAttachmentResponse>>($"/api/tasks/{setup.Task.Id}/attachments"))!);
        using var upload = Form("../../nota.txt", "text/plain", "safe content"); var response = await client.PostAsync($"/api/tasks/{setup.Task.Id}/attachments", upload); Assert.Equal(HttpStatusCode.Created, response.StatusCode); var attachment = (await response.Content.ReadFromJsonAsync<TaskAttachmentResponse>())!; Assert.Equal("nota.txt", attachment.FileName); Assert.Equal(uploader.Id, attachment.UploadedBy.Id);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.GetAsync($"/api/tasks/{setup.Task.Id}/attachments/{attachment.Id}/download")).StatusCode); var download = await client.GetAsync($"/api/tasks/{setup.Task.Id}/attachments/{attachment.Id}/download"); Assert.Equal(HttpStatusCode.OK, download.StatusCode); Assert.Equal("safe content", await download.Content.ReadAsStringAsync()); Assert.Equal(HttpStatusCode.Forbidden, (await other.DeleteAsync($"/api/tasks/{setup.Task.Id}/attachments/{attachment.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/tasks/{setup.Task.Id}/attachments/{attachment.Id}")).StatusCode); Assert.Contains("AttachmentAdded", (await admin.GetFromJsonAsync<ActivityFeedResponse>($"/api/tasks/{setup.Task.Id}/activity"))!.Items.Select(x => x.ActivityType)); Assert.Contains("AttachmentDeleted", (await admin.GetFromJsonAsync<ActivityFeedResponse>($"/api/tasks/{setup.Task.Id}/activity"))!.Items.Select(x => x.ActivityType));
    }
    [PostgresFact]
    public async Task Closed_project_keeps_comments_and_files_readable_but_disallows_changes()
    {
        await factory.ResetDatabaseAsync();
        using var admin = await factory.CreateAdminClientAsync();
        var member = await factory.CreateUserAsync(admin, "closed-project@nakama.test");
        var setup = await Setup(admin, member.Id);
        using var client = await factory.CreateAuthenticatedClientAsync(member.Email, PostgresApiFactory.DefaultPassword);
        var path = $"/api/tasks/{setup.Task.Id}";
        var comment = (await (await client.PostAsJsonAsync($"{path}/comments", new { content = "Evidence" })).Content.ReadFromJsonAsync<TaskCommentResponse>())!;
        using var upload = Form("evidence.txt", "text/plain", "safe content");
        var attachment = (await (await client.PostAsync($"{path}/attachments", upload)).Content.ReadFromJsonAsync<TaskAttachmentResponse>())!;
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{path}/cancel", new { version = setup.Task.Version })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"/api/projects/{setup.Project.Id}/complete", new { version = setup.Project.Version })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"{path}/comments")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"{path}/attachments/{attachment.Id}/download")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"{path}/comments", new { content = "New" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"{path}/comments/{comment.Id}", new { content = "Changed" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"{path}/comments/{comment.Id}")).StatusCode);
        using var lateUpload = Form("late.txt", "text/plain", "late");
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"{path}/attachments", lateUpload)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"{path}/attachments/{attachment.Id}")).StatusCode);
    }

    [PostgresFact]
    public async Task Attachment_deletion_queues_storage_cleanup_and_retries_after_failure()
    {
        await factory.ResetDatabaseAsync();
        using var admin = await factory.CreateAdminClientAsync();
        var member = await factory.CreateUserAsync(admin, "cleanup-member@nakama.test");
        var setup = await Setup(admin, member.Id);
        var path = $"/api/tasks/{setup.Task.Id}/attachments";
        using var upload = Form("cleanup.txt", "text/plain", "private");
        var response = await admin.PostAsync(path, upload);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var attachment = (await response.Content.ReadFromJsonAsync<TaskAttachmentResponse>())!;
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NakamaDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        var storage = scope.ServiceProvider.GetRequiredService<IAttachmentStorage>();
        var stored = await db.TaskAttachments.Where(item => item.Id == attachment.Id).Select(item => item.StoredFileName).SingleAsync();
        Assert.False(await db.AttachmentCleanup.AnyAsync(item => item.StoredFileName == stored));
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{path}/{attachment.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{path}/{attachment.Id}/download")).StatusCode);
        var job = db.AttachmentCleanup.Where(item => item.StoredFileName == stored);
        Assert.True(await job.AnyAsync());
        var worker = new AttachmentCleanupWorker(scope.ServiceProvider.GetRequiredService<IServiceScopeFactory>(), clock, NullLogger<AttachmentCleanupWorker>.Instance);
        await worker.ProcessDueAsync(db, new FailingDeleteStorage(), CancellationToken.None);
        Assert.True(await job.AnyAsync());
        await job.ExecuteUpdateAsync(update => update.SetProperty(item => item.DueAt, clock.UtcNow.AddSeconds(-1)));
        await worker.ProcessDueAsync(db, storage, CancellationToken.None);
        Assert.False(await job.AnyAsync());
        Assert.Null(await storage.OpenReadAsync(stored, CancellationToken.None));
    }

    [PostgresFact]
    public async Task Database_failure_preserves_registered_attachment_and_recovers_unregistered_upload()
    {
        await factory.ResetDatabaseAsync();
        using var admin = await factory.CreateAdminClientAsync();
        var member = await factory.CreateUserAsync(admin, "cleanup-rollback@nakama.test");
        var setup = await Setup(admin, member.Id);
        var path = $"/api/tasks/{setup.Task.Id}/attachments";
        using var upload = Form("existing.txt", "text/plain", "existing bytes");
        var created = await admin.PostAsync(path, upload);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var attachment = (await created.Content.ReadFromJsonAsync<TaskAttachmentResponse>())!;

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NakamaDbContext>();
        var storage = scope.ServiceProvider.GetRequiredService<IAttachmentStorage>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE FUNCTION reject_attachment_write() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN RAISE EXCEPTION 'simulated attachment database failure'; END;
            $$;
            CREATE TRIGGER reject_attachment_write BEFORE INSERT OR DELETE ON task_attachments
                FOR EACH ROW EXECUTE FUNCTION reject_attachment_write();
            """);
        try
        {
            Assert.Equal(HttpStatusCode.InternalServerError, (await admin.DeleteAsync($"{path}/{attachment.Id}")).StatusCode);
            var download = await admin.GetAsync($"{path}/{attachment.Id}/download");
            Assert.Equal(HttpStatusCode.OK, download.StatusCode);
            Assert.Equal("existing bytes", await download.Content.ReadAsStringAsync());
            Assert.Empty(await db.AttachmentCleanup.ToListAsync());

            using var failedUpload = Form("failed.txt", "text/plain", "orphan bytes");
            Assert.Equal(HttpStatusCode.InternalServerError, (await admin.PostAsync(path, failedUpload)).StatusCode);
            Assert.Single((await admin.GetFromJsonAsync<TaskAttachmentResponse[]>(path))!);
            var orphan = await db.AttachmentCleanup.AsNoTracking().SingleAsync();
            await using (var bytes = await storage.OpenReadAsync(orphan.StoredFileName, CancellationToken.None))
                Assert.NotNull(bytes);
            await db.AttachmentCleanup.ExecuteUpdateAsync(update => update.SetProperty(item => item.DueAt, clock.UtcNow.AddSeconds(-1)));
            var worker = new AttachmentCleanupWorker(scope.ServiceProvider.GetRequiredService<IServiceScopeFactory>(), clock, NullLogger<AttachmentCleanupWorker>.Instance);
            await worker.ProcessDueAsync(db, storage, CancellationToken.None);
            Assert.Null(await storage.OpenReadAsync(orphan.StoredFileName, CancellationToken.None));
            Assert.Empty(await db.AttachmentCleanup.ToListAsync());
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"{path}/{attachment.Id}/download")).StatusCode);
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("DROP TRIGGER reject_attachment_write ON task_attachments; DROP FUNCTION reject_attachment_write();");
        }
    }

    private sealed class FailingDeleteStorage : IAttachmentStorage
    {
        public Task SaveAsync(string storedFileName, Stream content, CancellationToken ct, string? contentType = null) => throw new NotSupportedException();
        public Task<Stream?> OpenReadAsync(string storedFileName, CancellationToken ct) => throw new NotSupportedException();
        public Task DeleteAsync(string storedFileName, CancellationToken ct) => throw new IOException("Simulated storage failure.");
    }

    private static MultipartFormDataContent Form(string name, string type, string value) { var form = new MultipartFormDataContent(); var content = new ByteArrayContent(Encoding.UTF8.GetBytes(value)); content.Headers.ContentType = new MediaTypeHeaderValue(type); form.Add(content, "file", name); return form; }
    private static async Task<(ProjectCreatedResponse Project, StageResponse Stage, TaskResponse Task)> Setup(HttpClient admin, Guid userId) { var project = (await (await admin.PostAsJsonAsync("/api/projects", new { name = "Collaboration" })).Content.ReadFromJsonAsync<ProjectCreatedResponse>())!; await admin.PostAsJsonAsync($"/api/projects/{project.Id}/members", new { userId }); var stage = (await (await admin.PostAsJsonAsync($"/api/projects/{project.Id}/stages", new { name = "Stage" })).Content.ReadFromJsonAsync<StageResponse>())!; var task = (await (await admin.PostAsJsonAsync($"/api/projects/{project.Id}/tasks", new { stageId = stage.Id, title = "Task", priority = "Medium" })).Content.ReadFromJsonAsync<TaskResponse>())!; return (project, stage, task); }
}
