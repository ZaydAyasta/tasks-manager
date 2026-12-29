using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Nakama.Api.Modules.Identity.Features;
using Nakama.Api.Modules.Projects.Features;
using Xunit;

namespace Nakama.Api.Tests.Identity;

[Collection(PostgresCollection.Name)]
public sealed class UserProfileApiTests(PostgresApiFactory factory)
{
    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jK/sAAAAASUVORK5CYII=");

    [PostgresFact]
    public async Task Avatar_is_owned_by_the_current_user_and_project_reads_require_access()
    {
        await factory.ResetDatabaseAsync();
        using var admin = factory.CreateClient();
        var author = await factory.CreateUserAsync(admin, "photo-author@test.local");
        var reader = await factory.CreateUserAsync(admin, "photo-reader@test.local");
        using var authorClient = await factory.CreateAuthenticatedClientAsync(author.Email, PostgresApiFactory.DefaultPassword);
        using var readerClient = await factory.CreateAuthenticatedClientAsync(reader.Email, PostgresApiFactory.DefaultPassword);

        using var invalid = PhotoContent("<svg />"u8.ToArray());
        Assert.Equal(HttpStatusCode.BadRequest, (await authorClient.PutAsync("/api/me/avatar", invalid)).StatusCode);
        var first = await UploadAsync(authorClient);
        var second = await UploadAsync(authorClient);
        Assert.NotEqual(first, second);
        Assert.Equal(second, (await authorClient.GetFromJsonAsync<MeResponse>("/api/auth/me"))!.AvatarVersion);

        var project = (await (await admin.PostAsJsonAsync("/api/projects", new { name = "Shared photo" }))
            .Content.ReadFromJsonAsync<ProjectCreatedResponse>())!;
        var membership = $"/api/projects/{project.Id}/members";
        var photo = $"/api/users/{author.Id}/avatar?projectId={project.Id}";
        (await admin.PostAsJsonAsync(membership, new { userId = author.Id })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Forbidden, (await readerClient.GetAsync(photo)).StatusCode);
        (await admin.PostAsJsonAsync(membership, new { userId = reader.Id })).EnsureSuccessStatusCode();

        var response = await readerClient.GetAsync(photo);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal(Png, await response.Content.ReadAsByteArrayAsync());

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{membership}/{reader.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readerClient.GetAsync(photo)).StatusCode);
        (await authorClient.DeleteAsync("/api/me/avatar")).EnsureSuccessStatusCode();
        Assert.Null((await authorClient.GetFromJsonAsync<MeResponse>("/api/auth/me"))!.AvatarVersion);
        Assert.Equal(HttpStatusCode.NotFound, (await authorClient.GetAsync(photo)).StatusCode);
    }

    [PostgresFact]
    public async Task Area_labels_and_participant_previews_are_available_with_project_membership()
    {
        await factory.ResetDatabaseAsync();
        using var admin = factory.CreateClient();
        var project = (await (await admin.PostAsJsonAsync("/api/projects", new { name = "Team preview" }))
            .Content.ReadFromJsonAsync<ProjectCreatedResponse>())!;
        var people = new List<UserDetailResponse>();
        for (var i = 0; i < 4; i++)
        {
            var person = await factory.CreateUserAsync(admin, $"participant-{i}@test.local");
            people.Add(person);
            (await admin.PostAsJsonAsync($"/api/projects/{project.Id}/members", new { userId = person.Id })).EnsureSuccessStatusCode();
        }

        var reader = people[0];
        using var collaborator = await factory.CreateAuthenticatedClientAsync(reader.Email, PostgresApiFactory.DefaultPassword);
        var areaPath = $"/api/users/{reader.Id}/areas";
        var areas = new { areas = new[] { "Ingeniería", "TI" } };
        Assert.Equal(HttpStatusCode.Forbidden, (await collaborator.PutAsJsonAsync(areaPath, areas)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync(areaPath, new { areas = new[] { "Admin" } })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(areaPath, areas)).StatusCode);

        var roster = (await collaborator.GetFromJsonAsync<List<ProjectMemberResponse>>($"/api/projects/{project.Id}/members"))!;
        Assert.Equal(areas.areas, Assert.Single(roster, member => member.UserId == reader.Id).Areas);
        var listings = new[]
        {
            await admin.GetFromJsonAsync<List<ProjectListItemResponse>>("/api/projects"),
            await collaborator.GetFromJsonAsync<List<ProjectListItemResponse>>($"/api/users/{reader.Id}/projects")
        };
        foreach (var list in listings)
        {
            var card = Assert.Single(list!);
            Assert.Equal(5, card.MemberCount);
            Assert.NotNull(card.Participants);
            Assert.Equal(3, card.Participants.Count);
            Assert.Equal(project.Owner.Id, card.Participants[0].UserId);
        }
    }

    private static async Task<Guid> UploadAsync(HttpClient client)
    {
        using var content = PhotoContent(Png);
        using var response = await client.PutAsync("/api/me/avatar", content);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("avatarVersion").GetGuid();
    }

    private static MultipartFormDataContent PhotoContent(byte[] bytes)
    {
        var content = new MultipartFormDataContent();
        var image = new ByteArrayContent(bytes);
        image.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(image, "file", "profile.png");
        return content;
    }
}
