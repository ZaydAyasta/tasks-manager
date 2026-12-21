using System.Net;
using System.Net.Http.Json;
using Nakama.Api.Modules.Activity.Features;
using Nakama.Api.Modules.Identity.Features;
using Nakama.Api.Modules.Projects.Features;
using Nakama.Api.Tests.Identity;
using Xunit;
namespace Nakama.Api.Tests.Projects;
[Collection(PostgresCollection.Name)]
public sealed class StagesApiTests(PostgresApiFactory factory)
{
    [PostgresFact]
    public async Task Reorder_records_the_moved_stage_displaced_stages_and_original_names()
    {
        await factory.ResetDatabaseAsync();
        using var client = factory.CreateClient();
        var actor = await client.GetFromJsonAsync<MeResponse>("/api/auth/me");
        var project = await Project(client, actor!.Id);
        var design = await Stage(client, project.Id, "Diseño");
        var development = await Stage(client, project.Id, "Desarrollo");
        var review = await Stage(client, project.Id, "Revisión");
        var order = new[]
        {
            new StageOrderItem(review.Id, 1, review.Version),
            new StageOrderItem(design.Id, 2, design.Version),
            new StageOrderItem(development.Id, 3, development.Version)
        };
        var url = $"/api/projects/{project.Id}/stages/order";

        var invalid = await client.PutAsJsonAsync(url, new ReorderStagesRequest(order, design.Id));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var reordered = await client.PutAsJsonAsync(url, new ReorderStagesRequest(order, review.Id));
        Assert.Equal(HttpStatusCode.NoContent, reordered.StatusCode);
        var stages = (await client.GetFromJsonAsync<StageResponse[]>($"/api/projects/{project.Id}/stages"))!;
        Assert.Equal(new[] { review.Id, design.Id, development.Id }, stages.Select(stage => stage.Id));

        var noChange = await client.PutAsJsonAsync(url, new ReorderStagesRequest(stages.Select(stage => new StageOrderItem(stage.Id, stage.Position, stage.Version)).ToArray()));
        Assert.Equal(HttpStatusCode.NoContent, noChange.StatusCode);
        var renamed = await client.PutAsJsonAsync($"/api/projects/{project.Id}/stages/{design.Id}", new { name = "Diseño actualizado", version = stages[1].Version });
        Assert.Equal(HttpStatusCode.NoContent, renamed.StatusCode);

        var feed = await client.GetFromJsonAsync<ActivityFeedResponse>($"/api/projects/{project.Id}/activity");
        var activity = Assert.Single(feed!.Items, item => item.ActivityType == "StageReordered");
        Assert.Equal(actor.Id, activity.Actor.Id);
        var metadata = activity.Metadata!.Value;
        Assert.Equal(review.Id, metadata.GetProperty("movedStageId").GetGuid());
        var changes = metadata.GetProperty("changes").EnumerateArray().ToArray();
        Assert.Equal(3, changes.Length);
        Assert.Equal("Revisión", changes[0].GetProperty("stageName").GetString());
        Assert.Equal(3, changes[0].GetProperty("previousPosition").GetInt32());
        Assert.Equal(1, changes[0].GetProperty("newPosition").GetInt32());
        Assert.Equal("Diseño", changes[0].GetProperty("previousOccupantName").GetString());
        Assert.Equal("Diseño", changes[1].GetProperty("stageName").GetString());
        Assert.Equal(1, changes[1].GetProperty("previousPosition").GetInt32());
        Assert.Equal(2, changes[1].GetProperty("newPosition").GetInt32());
        Assert.Equal("Desarrollo", changes[2].GetProperty("stageName").GetString());
        Assert.Equal(2, changes[2].GetProperty("previousPosition").GetInt32());
        Assert.Equal(3, changes[2].GetProperty("newPosition").GetInt32());
    }

    [PostgresFact]
    public async Task Reorder_without_moved_stage_id_still_records_all_position_changes()
    {
        await factory.ResetDatabaseAsync();
        using var client = factory.CreateClient();
        var actor = await client.GetFromJsonAsync<MeResponse>("/api/auth/me");
        var project = await Project(client, actor!.Id);
        var first = await Stage(client, project.Id, "Diseño");
        var second = await Stage(client, project.Id, "Entrega");

        var response = await client.PutAsJsonAsync($"/api/projects/{project.Id}/stages/order", new
        {
            stages = new[] { new StageOrderItem(second.Id, 1, second.Version), new StageOrderItem(first.Id, 2, first.Version) }
        });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var feed = await client.GetFromJsonAsync<ActivityFeedResponse>($"/api/projects/{project.Id}/activity");
        var metadata = Assert.Single(feed!.Items, item => item.ActivityType == "StageReordered").Metadata!.Value;
        Assert.Equal(System.Text.Json.JsonValueKind.Null, metadata.GetProperty("movedStageId").ValueKind);
        Assert.Equal(2, metadata.GetProperty("changes").GetArrayLength());
    }

    [PostgresFact] public async Task Creates_orders_and_reorders_stages(){await factory.ResetDatabaseAsync();using var c=factory.CreateClient();var u=await User(c,"owner@nakama.com");var p=await Project(c,u.Id);var a=await Stage(c,p.Id,"A");var b=await Stage(c,p.Id,"B");var list=await c.GetFromJsonAsync<List<StageResponse>>($"/api/projects/{p.Id}/stages");Assert.Equal(new[]{1,2},list!.Select(x=>x.Position));var reorder=await c.PutAsJsonAsync($"/api/projects/{p.Id}/stages/order",new{stages=new[]{new{stageId=b.Id,position=1,version=b.Version},new{stageId=a.Id,position=2,version=a.Version}}});Assert.Equal(HttpStatusCode.NoContent,reorder.StatusCode);var changed=await c.GetFromJsonAsync<List<StageResponse>>($"/api/projects/{p.Id}/stages");Assert.Equal(new[]{b.Id,a.Id},changed!.Select(x=>x.Id));}
    [PostgresFact] public async Task Enforces_membership_and_blocks_project_member_removal(){await factory.ResetDatabaseAsync();using var c=factory.CreateClient();var owner=await User(c,"owner@nakama.com");var member=await User(c,"member@nakama.com");var outsider=await User(c,"out@nakama.com");var p=await Project(c,owner.Id);await c.PostAsJsonAsync($"/api/projects/{p.Id}/members",new{userId=member.Id});var s=await Stage(c,p.Id,"A");var denied=await c.PostAsJsonAsync($"/api/projects/{p.Id}/stages/{s.Id}/members",new{userId=outsider.Id,role="Member"});var added=await c.PostAsJsonAsync($"/api/projects/{p.Id}/stages/{s.Id}/members",new{userId=member.Id,role="Responsible"});var blocked=await c.DeleteAsync($"/api/projects/{p.Id}/members/{member.Id}");var removed=await c.DeleteAsync($"/api/projects/{p.Id}/stages/{s.Id}/members/{member.Id}");var allowed=await c.DeleteAsync($"/api/projects/{p.Id}/members/{member.Id}");Assert.Equal(HttpStatusCode.Conflict,denied.StatusCode);Assert.Equal(HttpStatusCode.Created,added.StatusCode);Assert.Equal(HttpStatusCode.Conflict,blocked.StatusCode);Assert.Equal(HttpStatusCode.NoContent,removed.StatusCode);Assert.Equal(HttpStatusCode.NoContent,allowed.StatusCode);}
    [PostgresFact] public async Task Rejects_closed_projects_duplicate_names_and_stale_versions(){await factory.ResetDatabaseAsync();using var c=factory.CreateClient();var u=await User(c,"owner@nakama.com");var p=await Project(c,u.Id);var s=await Stage(c,p.Id,"Desarrollo");var duplicate=await c.PostAsJsonAsync($"/api/projects/{p.Id}/stages",new{name="desarrollo"});var update=await c.PutAsJsonAsync($"/api/projects/{p.Id}/stages/{s.Id}",new{name="Nuevo",version=s.Version});var stale=await c.PutAsJsonAsync($"/api/projects/{p.Id}/stages/{s.Id}",new{name="Otro",version=s.Version});var detail=await c.GetFromJsonAsync<ProjectDetailResponse>($"/api/projects/{p.Id}");await c.PostAsJsonAsync($"/api/projects/{p.Id}/complete",new{version=detail!.Version});var closed=await c.PostAsJsonAsync($"/api/projects/{p.Id}/stages",new{name="C"});Assert.Equal(HttpStatusCode.Conflict,duplicate.StatusCode);Assert.Equal(HttpStatusCode.NoContent,update.StatusCode);Assert.Equal(HttpStatusCode.Conflict,stale.StatusCode);Assert.Equal(HttpStatusCode.Conflict,closed.StatusCode);}
    [PostgresFact]
    public async Task Project_stage_members_are_grouped_and_protected_by_project_access()
    {
        await factory.ResetDatabaseAsync();
        using var admin = factory.CreateClient();
        var actor = (await admin.GetFromJsonAsync<MeResponse>("/api/auth/me"))!;
        var member = await factory.CreateUserAsync(admin, "stage-batch@test.local");
        var outsider = await factory.CreateUserAsync(admin, "stage-batch-outsider@test.local");
        var project = await Project(admin, actor.Id);
        var first = await Stage(admin, project.Id, "First");
        var second = await Stage(admin, project.Id, "Second");
        await admin.PostAsJsonAsync($"/api/projects/{project.Id}/members", new { userId = member.Id });
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync($"/api/projects/{project.Id}/stages/{first.Id}/members", new { userId = member.Id, role = "Responsible" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync($"/api/projects/{project.Id}/stages/{second.Id}/members", new { userId = actor.Id, role = "Member" })).StatusCode);
        using var memberClient = await factory.CreateAuthenticatedClientAsync(member.Email, PostgresApiFactory.DefaultPassword);
        using var outsiderClient = await factory.CreateAuthenticatedClientAsync(outsider.Email, PostgresApiFactory.DefaultPassword);
        var route = $"/api/projects/{project.Id}/stage-members";
        var groups = await memberClient.GetFromJsonAsync<Dictionary<Guid, StageMemberResponse[]>>(route);
        Assert.Equal(member.Id, Assert.Single(groups![first.Id]).UserId);
        Assert.Equal(actor.Id, Assert.Single(groups[second.Id]).UserId);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsiderClient.GetAsync(route)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"/api/projects/{project.Id}/complete", new { version = project.Version })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"/api/projects/{project.Id}/stages/{second.Id}/members", new { userId = member.Id, role = "Member" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{project.Id}/stages/{first.Id}/members/{member.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{project.Id}/members/{member.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await memberClient.GetAsync(route)).StatusCode);
    }

    private static async Task<UserDetailResponse> User(HttpClient c,string email){var r=await c.PostAsJsonAsync("/api/users",new{fullName=email,email,role = "Collaborator", password = PostgresApiFactory.DefaultPassword });r.EnsureSuccessStatusCode();return (await r.Content.ReadFromJsonAsync<UserDetailResponse>())!;}
    private static async Task<ProjectCreatedResponse> Project(HttpClient c,Guid id){var r=await c.PostAsJsonAsync("/api/projects",new{name="P"});r.EnsureSuccessStatusCode();return (await r.Content.ReadFromJsonAsync<ProjectCreatedResponse>())!;}
    private static async Task<StageResponse> Stage(HttpClient c,Guid p,string n){var r=await c.PostAsJsonAsync($"/api/projects/{p}/stages",new{name=n});r.EnsureSuccessStatusCode();return (await r.Content.ReadFromJsonAsync<StageResponse>())!;}
}
