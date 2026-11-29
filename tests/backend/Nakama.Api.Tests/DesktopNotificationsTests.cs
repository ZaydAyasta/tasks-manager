using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.EntityFrameworkCore;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.Modules.Notifications;
using Nakama.Api.Modules.Notifications.Domain;
using Nakama.Api.Modules.Notifications.Infrastructure;
using Nakama.Api.Modules.Projects.Features;
using Nakama.Api.Modules.Tasks.Features;
using Nakama.Api.Tests.Identity;
using Xunit;

namespace Nakama.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class DesktopNotificationsTests(PostgresApiFactory factory)
{
    private const string Route = "/api/me/desktop-notifications";
    private const string Endpoint = "https://fcm.googleapis.com/fcm/send/test-subscription";

    [Theory]
    [InlineData("https://fcm.googleapis.com/fcm/send/subscription", true)]
    [InlineData("https://updates.push.services.mozilla.com/wpush/v2/subscription", true)]
    [InlineData("https://wns2.example.notify.windows.com/?token=opaque", true)]
    [InlineData("https://web.push.apple.com/subscription", true)]
    [InlineData("http://fcm.googleapis.com/fcm/send/subscription", false)]
    [InlineData("https://fcm.googleapis.com:7443/fcm/send/subscription", false)]
    [InlineData("https://fcm.googleapis.com/other", false)]
    [InlineData("https://example.com/notifications", false)]
    [InlineData("https://127.0.0.1/notifications", false)]
    [InlineData("https://[::1]/notifications", false)]
    public void Only_approved_https_destinations_are_accepted(string endpoint, bool allowed) =>
        Assert.Equal(allowed, PushDestination.Parse(endpoint) is not null);

    [Theory]
    [InlineData("127.0.0.1", false)]
    [InlineData("169.254.0.3", false)]
    [InlineData("10.2.3.4", false)]
    [InlineData("100.64.0.7", false)]
    [InlineData("::ffff:192.168.1.2", false)]
    [InlineData("fc00::1", false)]
    [InlineData("8.8.8.8", true)]
    [InlineData("2606:4700:4700::1111", true)]
    public void Resolved_addresses_must_be_public(string ip, bool allowed) =>
        Assert.Equal(allowed, PushDestination.IsPublicAddress(IPAddress.Parse(ip)));

    [PostgresFact]
    public async Task Desktop_delivery_respects_authentication_csrf_ownership_and_logout()
    {
        await factory.ResetDatabaseAsync();
        using var source = await factory.CreateAdminClientAsync();
        using var owner = await factory.CreateCollaboratorClientAsync(source, "desktop-target@test.local");
        var account = await owner.GetFromJsonAsync<IdentityUser>("/api/auth/me") ?? throw new InvalidOperationException();
        using var host = StartDesktopApi(out var transport);
        using var admin = InDesktopApp(host, source);
        using var target = InDesktopApp(host, owner);
        using var anonymous = host.CreateClient();
        var (publicKey, _) = GenerateKeys();
        var authSecret = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(16));
        var subscription = new { endpoint = Endpoint, publicKey, authSecret };

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PutAsJsonAsync(Route, subscription)).StatusCode);
        using var withoutCsrf = host.CreateClient();
        withoutCsrf.DefaultRequestHeaders.Authorization = owner.DefaultRequestHeaders.Authorization;
        Assert.Equal(HttpStatusCode.Forbidden, (await withoutCsrf.PutAsJsonAsync(Route, subscription)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await target.PutAsJsonAsync(Route,
            new { endpoint = "https://example.com/notifications", publicKey, authSecret })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await target.PutAsJsonAsync(Route,
            new { endpoint = Endpoint, publicKey, authSecret = "invalid" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await target.PutAsJsonAsync(Route, subscription)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await target.PutAsJsonAsync(Route, subscription)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(Route, subscription)).StatusCode);
        Assert.False(await RestoreAsync(admin));
        Assert.False(transport.Delivered.Task.IsCompleted);

        var project = await CreateAsync<ProjectCreatedResponse>(admin, "/api/projects", new { name = "Desktop notices" });
        await CreateAsync(admin, $"/api/projects/{project.Id}/members", new { userId = account.Id });
        var stage = await CreateAsync<StageResponse>(admin, $"/api/projects/{project.Id}/stages", new { name = "Stage" });
        var task = await CreateAsync<TaskResponse>(admin, $"/api/projects/{project.Id}/tasks",
            new { stageId = stage.Id, title = "Assigned task", priority = "Medium", assigneeIds = new[] { account.Id } });

        var feed = await target.GetFromJsonAsync<NotificationFeedResponse>("/api/me/notifications");
        var notification = Assert.Single(feed!.Items);
        Assert.Equal("TaskAssigned", notification.Type);
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NakamaDbContext>();
        Assert.True(transport.Delivered.Task.IsCompleted ||
            await db.DesktopDeliveries.AnyAsync(item => item.NotificationId == notification.Id), "The assignment writes its delivery alongside the feed entry.");
        var receipt = await transport.Delivered.Task.WaitAsync(TimeSpan.FromSeconds(20));
        Assert.Equal((account.Id, task.Id, NotificationType.TaskAssigned), receipt);
        using var renewed = await factory.CreateAuthenticatedClientAsync("desktop-target@test.local", PostgresApiFactory.DefaultPassword);
        using var newSession = InDesktopApp(host, renewed);
        Assert.True(await RestoreAsync(newSession));
        Assert.Equal(HttpStatusCode.NoContent, (await newSession.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.False(await RestoreAsync(target));
    }

    private WebApplicationFactory<Program> StartDesktopApi(out CapturingTransport transport)
    {
        var sink = transport = new CapturingTransport();
        var (publicKey, privateKey) = GenerateKeys();
        return factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["WebPush:Subject"] = "mailto:push@nakama.test",
                ["WebPush:PublicKey"] = publicKey,
                ["WebPush:PrivateKey"] = privateKey
            }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IDesktopPushTransport>();
                services.AddSingleton<IDesktopPushTransport>(sink);
            });
        });
    }

    private static (string PublicKey, string PrivateKey) GenerateKeys()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var parts = key.ExportParameters(true);
        return (WebEncoders.Base64UrlEncode([4, .. parts.Q.X!, .. parts.Q.Y!]), WebEncoders.Base64UrlEncode(parts.D!));
    }

    private static HttpClient InDesktopApp(WebApplicationFactory<Program> host, HttpClient source)
    {
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = source.DefaultRequestHeaders.Authorization;
        client.DefaultRequestHeaders.Add("X-Nakama-Csrf", source.DefaultRequestHeaders.GetValues("X-Nakama-Csrf"));
        return client;
    }

    private static async Task<bool> RestoreAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(Route + "/current", new { endpoint = Endpoint });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<DesktopState>())!.Subscribed;
    }

    private static async Task CreateAsync(HttpClient client, string path, object data)
    {
        using var response = await client.PostAsJsonAsync(path, data);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<T> CreateAsync<T>(HttpClient client, string path, object data)
    {
        using var response = await client.PostAsJsonAsync(path, data);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    private sealed record DesktopState(bool Subscribed);
    private sealed record IdentityUser(Guid Id);

    private sealed class CapturingTransport : IDesktopPushTransport
    {
        public TaskCompletionSource<(Guid UserId, Guid TaskId, NotificationType Type)> Delivered { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<HttpStatusCode> SendAsync(DesktopSubscription device, Notification notification, CancellationToken ct)
        {
            Delivered.TrySetResult((device.UserId, notification.TaskId!.Value, notification.Type));
            return Task.FromResult(HttpStatusCode.Created);
        }
    }
}
