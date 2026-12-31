using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.BuildingBlocks.Time;
using Nakama.Api.Modules.Correspondence;
using Nakama.Api.Modules.Identity.Features;
using Nakama.Api.Modules.Notifications;
using Nakama.Api.Modules.Notifications.Domain;
using Nakama.Api.Modules.Projects.Features;
using Nakama.Api.Tests.Identity;
using Xunit;

namespace Nakama.Api.Tests.Correspondence;

[CollectionDefinition("PostgreSQL correspondence", DisableParallelization = true)]
public sealed class CorrespondenceTestCollection;

[Collection("PostgreSQL correspondence")]
public sealed class CorrespondenceWorkflowTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    [PostgresFact]
    public async Task DocumentControlSeparatesRecordsAndKeepsCorrectionHistory()
    {
        await factory.ResetDatabaseAsync();
        using var admin = factory.CreateClient();
        var project = await CreateProject(admin);
        var url = MailUrl(project.Id);
        var author = await AddMember(admin, project.Id, "correspondence-author", documentControl: true);
        var backup = await AddMember(admin, project.Id, "correspondence-backup", documentControl: true);
        var normal = await AddMember(admin, project.Id, "correspondence-normal");
        (await admin.PutAsJsonAsync($"{url}/permissions/{author.Id}", new { canRegister = true, canReassign = false })).EnsureSuccessStatusCode();
        using var authorClient = await Client(author);
        using var reviewer = await Client(backup);
        using var normalClient = await Client(normal);

        Assert.Equal(HttpStatusCode.Forbidden, (await authorClient.PutAsJsonAsync($"{url}/validation/Mail",
            new { required = true, validatorId = author.Id })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"{url}/validation/Mail",
            new { required = true, validatorId = normal.Id })).StatusCode);
        (await admin.PutAsJsonAsync($"{url}/validation/Mail", new { required = true, validatorId = author.Id })).EnsureSuccessStatusCode();

        var id = await Register(authorClient, project, BusinessToday().AddDays(10));
        var mail = $"{url}/{id}";
        var initial = await Get(authorClient, mail);
        Assert.Equal("Pending", State(initial));
        Assert.True(initial.GetProperty("validation").GetProperty("needsReviewer").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await authorClient.PostAsJsonAsync($"{mail}/validation", new { action = "Approve", version = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync($"{mail}/validation", new { action = "Approve", version = 1 })).StatusCode);
        Assert.Equal("Pending", Assert.Single((await Get(authorClient, url)).GetProperty("items").EnumerateArray())
            .GetProperty("validationStatus").GetString());

        (await admin.PutAsJsonAsync($"{url}/validation/Mail", new { required = true, validatorId = author.Id, backupId = backup.Id })).EnsureSuccessStatusCode();
        var awaiting = await Get(reviewer, mail);
        Assert.True(awaiting.GetProperty("validation").GetProperty("canReview").GetBoolean());
        Assert.Equal(backup.Id, awaiting.GetProperty("validation").GetProperty("reviewer").GetProperty("id").GetGuid());

        var observation = await Read(await authorClient.PostAsJsonAsync($"{mail}/observations",
            new { description = "Comprobar versión", dueDate = BusinessToday().AddDays(9) }));
        var observationPath = $"{mail}/observations/{observation.GetProperty("id").GetGuid()}";
        Assert.Equal("NotRequired", State(Assert.Single((await Get(reviewer, $"{url}/observations")).EnumerateArray())));
        (await admin.PutAsJsonAsync($"{url}/validation/Observation", new { required = true, backupId = backup.Id })).EnsureSuccessStatusCode();
        Assert.Equal("Pending", State(Assert.Single((await Get(reviewer, $"{url}/observations")).EnumerateArray())));
        (await reviewer.PostAsJsonAsync($"{observationPath}/validation", new { action = "Approve", version = 1 })).EnsureSuccessStatusCode();
        Assert.Equal("Validated", State(Assert.Single((await Get(authorClient, $"{url}/observations")).EnumerateArray())));
        Assert.Equal("Pending", State(await Get(authorClient, mail)));

        Assert.Equal(HttpStatusCode.BadRequest, (await reviewer.PostAsJsonAsync($"{mail}/validation",
            new { action = "RequestChanges", version = 1 })).StatusCode);
        (await reviewer.PostAsJsonAsync($"{mail}/validation", new { action = "RequestChanges", version = 1, reason = "Indica la revisión vigente." })).EnsureSuccessStatusCode();
        Assert.Equal("ChangesRequested", State(await Get(authorClient, mail)));
        Assert.Equal(HttpStatusCode.Forbidden, (await normalClient.PostAsJsonAsync($"{mail}/validation",
            new { action = "Correct", version = 2, reason = "Sin autorización", text = "No se debe guardar" })).StatusCode);
        (await authorClient.PostAsJsonAsync($"{mail}/validation",
            new { action = "Correct", version = 2, reason = "Se identificó la revisión B.", text = "El archivo corresponde a la revisión B." })).EnsureSuccessStatusCode();

        (await admin.PostAsJsonAsync($"{mail}/dispatches", new
        {
            kind = "Response", recipient = "cliente@example.test", summary = "Se respondió por correo.",
            sentAt = DateTimeOffset.UtcNow.AddMinutes(-15), version = 3
        })).EnsureSuccessStatusCode();
        var answered = await Get(reviewer, mail);
        Assert.Equal("Responded", answered.GetProperty("status").GetString());
        Assert.Equal("Pending", State(answered));
        (await reviewer.PostAsJsonAsync($"{mail}/validation", new { action = "Approve", version = 4 })).EnsureSuccessStatusCode();
        var approved = await Get(authorClient, mail);
        Assert.Equal("Validated", State(approved));
        Assert.Equal(backup.Id, History(approved)[0].GetProperty("actor").GetProperty("id").GetGuid());
        Assert.Equal("Resumen inicial", History(approved)[1].GetProperty("previousText").GetString());
        Assert.Equal("Indica la revisión vigente.", History(approved)[2].GetProperty("reason").GetString());
        (await authorClient.PostAsJsonAsync($"{mail}/validation",
            new { action = "Correct", version = 5, reason = "El cliente indicó la letra C.", text = "El archivo corresponde a la revisión C." })).EnsureSuccessStatusCode();
        Assert.Equal("Pending", State(await Get(authorClient, mail)));
        Assert.Equal("Validated", State(Assert.Single((await Get(authorClient, $"{url}/observations")).EnumerateArray())));
    }

    [PostgresFact]
    public async Task PersonalPostponementSurvivesRestartAndDispatchIsAtomicAcrossInstances()
    {
        await factory.ResetDatabaseAsync();
        using var admin = factory.CreateClient();
        var project = await CreateProject(admin);
        var assignee = await AddMember(admin, project.Id, "correspondence-assignee");
        var replacement = await AddMember(admin, project.Id, "correspondence-replacement");
        using var responsible = await Client(assignee);
        using var nextResponsible = await Client(replacement);
        var day = BusinessToday().AddDays(10);
        var id = await Register(admin, project, day);
        var mail = $"{MailUrl(project.Id)}/{id}";
        (await admin.PutAsJsonAsync($"{mail}/responsible", new { responsibleId = assignee.Id, reason = "Atiende la respuesta", version = 1 })).EnsureSuccessStatusCode();

        var original = await ReadReminders(id);
        var advance = original.Single(job => job.Kind == MailReminderKind.Advance);
        var expiry = original.Single(job => job.Kind == MailReminderKind.Expiry);
        Assert.Equal(new DateTimeOffset(day.AddDays(-1).ToDateTime(new TimeOnly(14, 0)), TimeSpan.Zero), advance.DueAt);
        Assert.Equal(new DateTimeOffset(day.AddDays(1).ToDateTime(new TimeOnly(5, 0)), TimeSpan.Zero), expiry.DueAt);
        var until = advance.DueAt.AddHours(4);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync($"{mail}/reminders/postpone", new { until })).StatusCode);
        (await responsible.PostAsJsonAsync($"{mail}/reminders/postpone", new { until })).EnsureSuccessStatusCode();

        var reopened = await Get(responsible, mail);
        Assert.Equal(day.ToString("yyyy-MM-dd"), reopened.GetProperty("dueDate").GetString());
        Assert.Equal(until, reopened.GetProperty("reminders").GetProperty("nextAt").GetDateTimeOffset());
        Assert.True(reopened.GetProperty("reminders").GetProperty("postponed").GetBoolean());
        Assert.Equal(expiry.DueAt, (await ReadReminders(id)).Single(job => job.Kind == MailReminderKind.LeadExpiry).DueAt);

        await DeliverAt(advance.DueAt);
        Assert.Empty(await Notices(id, "Advance"));
        await Task.WhenAll(DeliverAt(until), DeliverAt(until));
        Assert.Equal(assignee.Id, Assert.Single(await Notices(id, "Advance")).RecipientUserId);

        (await admin.PutAsJsonAsync($"{mail}/responsible", new { responsibleId = replacement.Id, reason = "Relevo", version = 2 })).EnsureSuccessStatusCode();
        Assert.All((await ReadReminders(id)).Where(job => job.Kind != MailReminderKind.LeadExpiry), job => Assert.Equal(replacement.Id, job.RecipientId));
        var shiftedDay = day.AddDays(2);
        (await admin.PutAsJsonAsync($"{mail}/deadline", new { dueDate = shiftedDay, dueTime = "12:30:00", reason = "Cambio de compromiso", version = 3 })).EnsureSuccessStatusCode();
        var shiftedExpiry = new DateTimeOffset(shiftedDay.ToDateTime(new TimeOnly(17, 30)), TimeSpan.Zero);
        await DeliverAt(expiry.DueAt);
        Assert.Empty(await Notices(id, "Expiry"));
        await Task.WhenAll(DeliverAt(shiftedExpiry), DeliverAt(shiftedExpiry));
        Assert.Equal(replacement.Id, Assert.Single(await Notices(id, "Expiry")).RecipientUserId);
        Assert.Equal(project.Owner.Id, Assert.Single(await Notices(id, "LeadExpiry")).RecipientUserId);

        (await nextResponsible.PostAsJsonAsync($"{mail}/reminders/postpone", new { until = shiftedExpiry.AddHours(3) })).EnsureSuccessStatusCode();
        Assert.Contains(await ReadReminders(id), job => job.Kind == MailReminderKind.FollowUp && job.ProcessedAt == null);
        (await nextResponsible.PostAsJsonAsync($"{mail}/dispatches", new
        {
            kind = "Response", recipient = "cliente@example.test", summary = "Contestación enviada",
            sentAt = DateTimeOffset.UtcNow.AddMinutes(-5), version = 4
        })).EnsureSuccessStatusCode();
        await DeliverAt(shiftedExpiry.AddDays(1));
        Assert.Empty(await Notices(id, "FollowUp"));
        Assert.DoesNotContain(await ReadReminders(id), job => job.ProcessedAt is null);
    }

    private async Task DeliverAt(DateTimeOffset time)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NakamaDbContext>();
        await new MailReminderDispatcher(db, new FixedClock(time), scope.ServiceProvider.GetRequiredService<INotificationWriter>())
            .DeliverDueAsync(CancellationToken.None);
    }

    private async Task<List<MailReminder>> ReadReminders(Guid id)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<NakamaDbContext>().MailReminders.AsNoTracking()
            .Where(job => job.MailId == id).ToListAsync();
    }

    private async Task<Notification[]> Notices(Guid id, string kind)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NakamaDbContext>();
        var rows = await db.Notifications.AsNoTracking().Where(notification => notification.Type == NotificationType.MailReminder).ToListAsync();
        return rows.Where(notification =>
        {
            using var metadata = JsonDocument.Parse(notification.MetadataJson!);
            return metadata.RootElement.GetProperty("mailId").GetGuid() == id && metadata.RootElement.GetProperty("kind").GetString() == kind;
        }).ToArray();
    }

    private async Task<UserDetailResponse> AddMember(HttpClient admin, Guid projectId, string name, bool documentControl = false)
    {
        var user = await factory.CreateUserAsync(admin, $"{name}@nakama.test");
        (await admin.PostAsJsonAsync($"/api/projects/{projectId}/members", new { userId = user.Id })).EnsureSuccessStatusCode();
        if (documentControl)
            (await admin.PutAsJsonAsync($"/api/users/{user.Id}/areas", new { areas = new[] { "Control Documentario" } })).EnsureSuccessStatusCode();
        return user;
    }

    private Task<HttpClient> Client(UserDetailResponse user) => factory.CreateAuthenticatedClientAsync(user.Email, PostgresApiFactory.DefaultPassword);
    private static DateOnly BusinessToday() => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));
    private static string MailUrl(Guid projectId) => $"/api/projects/{projectId}/correspondence";
    private static string? State(JsonElement data) => data.GetProperty("validation").GetProperty("status").GetString();
    private static JsonElement[] History(JsonElement data) => data.GetProperty("validation").GetProperty("history").EnumerateArray().ToArray();

    private static async Task<ProjectCreatedResponse> CreateProject(HttpClient admin)
    {
        var response = await admin.PostAsJsonAsync("/api/projects", new { name = "Seguimiento documentario" });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProjectCreatedResponse>())!;
    }

    private static async Task<Guid> Register(HttpClient client, ProjectCreatedResponse project, DateOnly dueDate) =>
        (await Read(await client.PostAsJsonAsync(MailUrl(project.Id), new
        {
            subject = "Consulta de revisión", senderName = "Cliente", summary = "Resumen inicial", area = "Ingeniería",
            responsibleId = project.Owner.Id, requiresResponse = true, receivedAt = DateTimeOffset.UtcNow.AddHours(-1), dueDate
        }))).GetProperty("id").GetGuid();

    private static async Task<JsonElement> Read(HttpResponseMessage response)
    {
        using (response)
        {
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }
    }

    private static async Task<JsonElement> Get(HttpClient client, string path) => await Read(await client.GetAsync(path));
    private sealed record FixedClock(DateTimeOffset UtcNow) : IClock;
}
