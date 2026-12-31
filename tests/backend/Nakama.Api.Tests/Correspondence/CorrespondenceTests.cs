using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Nakama.Api.Modules.Correspondence;
using Nakama.Api.Modules.Projects.Features;
using Nakama.Api.Modules.Tasks.Features;
using Nakama.Api.Tests.Identity;
using Xunit;

namespace Nakama.Api.Tests.Correspondence;

[Collection("PostgreSQL correspondence")]
public sealed class CorrespondenceTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    [Fact]
    public void DateOnlyDeadlineEndsAtTheNextMidnightInUtcMinusFive()
    {
        var date = new DateOnly(2026, 5, 10);
        var edge = new DateTimeOffset(2026, 5, 11, 5, 0, 0, TimeSpan.Zero);
        var deadline = BusinessDeadline.InUtc(date, null);
        Assert.Equal(edge, deadline);
        Assert.Equal(new DateTimeOffset(2026, 5, 10, 21, 45, 0, TimeSpan.Zero), BusinessDeadline.InUtc(date, new TimeOnly(16, 45)));

        var mail = new ProjectMail
        {
            ProjectId = Guid.NewGuid(), Subject = "Informe", SenderName = "Cliente", Summary = "Revisión",
            Area = "Ingeniería", ReceivedAt = edge.AddDays(-2), RegisteredById = Guid.NewGuid(), RegisteredAt = edge.AddDays(-1),
            ResponsibleId = Guid.NewGuid(), DueDate = date, DeadlineUtc = deadline
        };
        Assert.Equal("Pending", mail.ResponseStatus(edge.AddSeconds(-1)));
        Assert.Equal("Overdue", mail.ResponseStatus(edge));
        mail.RespondedAt = edge.AddMinutes(1);
        Assert.Equal("Responded", mail.ResponseStatus(edge.AddHours(2)));
    }

    [PostgresFact]
    public async Task AuthorizedMembersCanRegisterReassignAndRespondWithPrivateEvidence()
    {
        await factory.ResetDatabaseAsync();
        using var admin = factory.CreateClient();
        var lead = await factory.CreateUserAsync(admin, "mail-lead@nakama.test", fullName: "Jefatura documental");
        var clerk = await factory.CreateUserAsync(admin, "mail-clerk@nakama.test", fullName: "Registra correos");
        var next = await factory.CreateUserAsync(admin, "mail-next@nakama.test", fullName: "Responsable técnico");
        using var owner = await factory.CreateAuthenticatedClientAsync(lead.Email, PostgresApiFactory.DefaultPassword);
        using var author = await factory.CreateAuthenticatedClientAsync(clerk.Email, PostgresApiFactory.DefaultPassword);
        using var responsible = await factory.CreateAuthenticatedClientAsync(next.Email, PostgresApiFactory.DefaultPassword);
        using var outsider = await factory.CreateCollaboratorClientAsync(admin, "mail-outsider@nakama.test");
        var projectResponse = await admin.PostAsJsonAsync("/api/projects", new { name = "Correspondencia", ownerUserId = lead.Id });
        projectResponse.EnsureSuccessStatusCode();
        var project = (await projectResponse.Content.ReadFromJsonAsync<ProjectCreatedResponse>())!;
        var projectPath = $"/api/projects/{project.Id}";
        var basePath = $"{projectPath}/correspondence";
        foreach (var userId in new[] { clerk.Id, next.Id })
            (await admin.PostAsJsonAsync($"{projectPath}/members", new { userId })).EnsureSuccessStatusCode();

        var id = Guid.NewGuid();
        var input = new
        {
            id, receivedAt = "2026-01-03T19:45:00-05:00", senderName = "Cliente de demostración",
            senderEmail = "cliente@example.test", subject = "Observaciones al informe de control",
            summary = "Adjuntó correcciones para la siguiente revisión.", area = "Ingeniería", externalReference = "CLIENTE-01",
            requiresResponse = true, dueDate = "2026-01-04", responsibleId = lead.Id
        };
        Assert.Equal(HttpStatusCode.Forbidden, (await author.PostAsJsonAsync(basePath, input)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await author.PutAsJsonAsync($"{basePath}/permissions/{clerk.Id}",
            new { canRegister = true, canReassign = true })).StatusCode);
        (await owner.PutAsJsonAsync($"{basePath}/permissions/{clerk.Id}", new { canRegister = true, canReassign = false })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Created, (await author.PostAsJsonAsync(basePath, input)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await author.PostAsJsonAsync(basePath, input)).StatusCode);
        var mailPath = $"{basePath}/{id}";
        var detail = await Get(author, mailPath);
        Assert.Equal(clerk.Id, detail.GetProperty("registeredBy").GetProperty("id").GetGuid());
        Assert.Equal(lead.Id, detail.GetProperty("responsible").GetProperty("id").GetGuid());
        Assert.Equal("Manual", detail.GetProperty("source").GetString());
        Assert.Equal("Overdue", detail.GetProperty("status").GetString());
        Assert.Equal(new DateTimeOffset(2026, 1, 4, 0, 45, 0, TimeSpan.Zero), detail.GetProperty("receivedAt").GetDateTimeOffset());
        Assert.Single((await Get(author, basePath)).GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.GetAsync(mailPath)).StatusCode);

        var upload = Guid.NewGuid();
        using var form = new MultipartFormDataContent();
        var file = new StringContent("Texto de prueba.", Encoding.UTF8, "text/plain");
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(file, "file", "informe.txt");
        form.Add(new StringContent(upload.ToString()), "uploadId");
        var uploaded = await author.PostAsync($"{mailPath}/attachments", form);
        Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
        Assert.Equal("Texto de prueba.", await responsible.GetStringAsync($"{mailPath}/attachments/{upload}/download"));
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.GetAsync($"{mailPath}/attachments/{upload}/download")).StatusCode);

        var stageResponse = await admin.PostAsJsonAsync($"{projectPath}/stages", new { name = "Documentación" });
        stageResponse.EnsureSuccessStatusCode();
        var stage = await stageResponse.Content.ReadFromJsonAsync<JsonElement>();
        var taskResponse = await admin.PostAsJsonAsync($"{projectPath}/tasks", new
        {
            stageId = stage.GetProperty("id").GetGuid(), title = "Revisar versión", priority = "Medium"
        });
        taskResponse.EnsureSuccessStatusCode();
        var task = (await taskResponse.Content.ReadFromJsonAsync<TaskResponse>())!;
        var observation = new
        {
            description = "Comprobar la versión", dueDate = "2026-01-06", dueTime = "16:30:00", attachmentId = upload, taskId = task.Id
        };
        Assert.Equal(HttpStatusCode.Created, (await author.PostAsJsonAsync($"{mailPath}/observations", observation)).StatusCode);
        var observationItem = Assert.Single((await Get(author, $"{basePath}/observations")).EnumerateArray());
        Assert.Equal(upload, observationItem.GetProperty("attachmentId").GetGuid());
        Assert.Equal("informe.txt", observationItem.GetProperty("fileName").GetString());
        Assert.Equal(task.Id, observationItem.GetProperty("taskId").GetGuid());
        Assert.Equal(lead.Id, observationItem.GetProperty("responsible").GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.GetAsync($"{basePath}/observations")).StatusCode);

        var reassignment = new { responsibleId = next.Id, reason = "Tiene el informe fuente", version = 1 };
        Assert.Equal(HttpStatusCode.Forbidden, (await author.PutAsJsonAsync($"{mailPath}/responsible", reassignment)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsJsonAsync($"{mailPath}/responsible", new
        {
            responsibleId = next.Id, reason = "", version = 1
        })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsJsonAsync($"{mailPath}/responsible", reassignment)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PutAsJsonAsync($"{mailPath}/responsible", reassignment)).StatusCode);
        detail = await Get(responsible, mailPath);
        Assert.Equal("2026-01-04", detail.GetProperty("dueDate").GetString());
        var reassigned = detail.GetProperty("history").EnumerateArray().Single(entry => entry.GetProperty("event").GetString() == "Reassigned");
        Assert.Equal(lead.Id, reassigned.GetProperty("details").GetProperty("previousId").GetGuid());
        Assert.Equal(next.Id, reassigned.GetProperty("details").GetProperty("nextId").GetGuid());
        Assert.Equal("Tiene el informe fuente", reassigned.GetProperty("reason").GetString());
        var inbox = (await Get(responsible, "/api/me/notifications")).GetProperty("items");
        var notification = inbox.EnumerateArray().Single(entry => entry.GetProperty("type").GetString() == "MailAssigned");
        Assert.Equal(id, notification.GetProperty("metadata").GetProperty("mailId").GetGuid());

        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsJsonAsync($"{mailPath}/deadline",
            new { dueDate = "2026-01-03", dueTime = "18:00:00", reason = "Rectificación", version = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsJsonAsync($"{mailPath}/deadline",
            new { dueDate = "2026-01-06", dueTime = "14:20:00", reason = "Nuevo compromiso", version = 2 })).StatusCode);

        object Dispatch(string kind, int version) => new
        {
            kind, recipient = "cliente@example.test", sentAt = "2026-01-05T10:45:00-05:00",
            summary = "Se envió por correo.", evidenceReference = "CLIENTE-R", evidenceAttachmentId = upload, version
        };

        Assert.Equal(HttpStatusCode.Forbidden, (await author.PostAsJsonAsync($"{mailPath}/dispatches", Dispatch("Response", 3))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await responsible.PostAsJsonAsync($"{mailPath}/dispatches", Dispatch("Acknowledgement", 3))).StatusCode);
        Assert.Equal("Overdue", (await Get(responsible, mailPath)).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await responsible.PostAsJsonAsync($"{mailPath}/dispatches", Dispatch("Response", 4))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await responsible.PostAsJsonAsync($"{mailPath}/dispatches", Dispatch("Response", 5))).StatusCode);
        detail = await Get(responsible, mailPath);
        Assert.Equal("Responded", detail.GetProperty("status").GetString());
        Assert.Equal("2026-01-06", detail.GetProperty("dueDate").GetString());
        Assert.Equal("14:20:00", detail.GetProperty("dueTime").GetString());
        var response = detail.GetProperty("dispatches").EnumerateArray().Single(item => item.GetProperty("kind").GetString() == "Response");
        Assert.Equal(new DateTimeOffset(2026, 1, 5, 15, 45, 0, TimeSpan.Zero), response.GetProperty("sentAt").GetDateTimeOffset());
        Assert.True(response.GetProperty("registeredAt").GetDateTimeOffset() > response.GetProperty("sentAt").GetDateTimeOffset());
        Assert.Equal(next.Id, response.GetProperty("registeredBy").GetProperty("id").GetGuid());

        var observationId = observationItem.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsync($"{mailPath}/observations/{observationId}/resolve", null)).StatusCode);
        Assert.Equal("Resolved", Assert.Single((await Get(author, $"{basePath}/observations")).EnumerateArray()).GetProperty("status").GetString());

        (await admin.DeleteAsync($"{projectPath}/members/{clerk.Id}")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await author.GetAsync(mailPath)).StatusCode);
        (await admin.PostAsJsonAsync($"{projectPath}/members", new { userId = clerk.Id })).EnsureSuccessStatusCode();
        Assert.False((await Get(author, $"{basePath}/context")).GetProperty("canRegister").GetBoolean());

        var withoutDeadline = new
        {
            input.receivedAt, input.senderName, input.subject, input.summary, input.area, input.responsibleId,
            requiresResponse = false
        };
        Assert.Equal(HttpStatusCode.Created, (await owner.PostAsJsonAsync(basePath, withoutDeadline)).StatusCode);
        var listed = (await Get(owner, basePath)).GetProperty("items").EnumerateArray().ToArray();
        Assert.Contains(listed, item => item.GetProperty("status").GetString() == "NotRequired");
        var first = listed[0];
        var cursor = Uri.EscapeDataString(first.GetProperty("receivedAt").GetString()!);
        var after = Assert.Single((await Get(owner, $"{basePath}?before={cursor}&beforeId={first.GetProperty("id").GetGuid()}"))
            .GetProperty("items").EnumerateArray());
        Assert.Equal(listed[1].GetProperty("id").GetGuid(), after.GetProperty("id").GetGuid());
    }

    private static async Task<JsonElement> Get(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
