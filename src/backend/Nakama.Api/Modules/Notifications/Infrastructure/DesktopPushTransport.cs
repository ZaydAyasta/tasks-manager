using System.Net;
using System.Text.Json;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.Extensions.Options;
using Nakama.Api.Modules.Notifications.Domain;

namespace Nakama.Api.Modules.Notifications.Infrastructure;

internal interface IDesktopPushTransport
{
    Task<HttpStatusCode> SendAsync(DesktopSubscription device, Notification notification, CancellationToken ct);
}

internal sealed class DesktopPushTransport(IOptions<DesktopPushOptions> options) : IDesktopPushTransport, IDisposable
{
    private readonly HttpClient http = new(new StatusOnlyHandler { InnerHandler = PushDestination.CreateHandler() })
    {
        Timeout = TimeSpan.FromSeconds(8)
    };

    public async Task<HttpStatusCode> SendAsync(DesktopSubscription device, Notification notification, CancellationToken ct)
    {
        if (PushDestination.Parse(device.Endpoint) is not { } destination)
            return HttpStatusCode.Gone;

        var settings = options.Value;
        using var authentication = new VapidAuthentication(settings.PublicKey!, settings.PrivateKey!) { Subject = settings.Subject };
        var client = new PushServiceClient(http) { AutoRetryAfter = false };
        var subscription = new PushSubscription
        {
            Endpoint = destination.AbsoluteUri,
            Keys = new Dictionary<string, string> { ["p256dh"] = device.PublicKey, ["auth"] = device.AuthSecret }
        };
        // Only fixed event codes and opaque IDs leave the API. Names, comments and titles stay in the application.
        var message = new PushMessage(JsonSerializer.Serialize(new
        {
            id = notification.Id,
            taskId = notification.TaskId,
            activityId = GetActivityId(notification),
            type = notification.Type.ToString()
        }))
        {
            Topic = notification.Id.ToString("N"),
            TimeToLive = 6 * 60 * 60
        };
        try
        {
            await client.RequestPushMessageDeliveryAsync(subscription, message, authentication, ct);
            return HttpStatusCode.Created;
        }
        catch (PushServiceClientException exception)
        {
            return exception.StatusCode;
        }
    }

    public void Dispose() => http.Dispose();

    private static Guid? GetActivityId(Notification notification)
    {
        if (notification.Type is not (NotificationType.TaskChangesRequested or NotificationType.TaskCompletionRequirementsUpdated) ||
            notification.MetadataJson is not { } json) return null;

        using var metadata = JsonDocument.Parse(json);
        return metadata.RootElement.TryGetProperty("activityId", out var value) && value.ValueKind == JsonValueKind.String &&
            value.TryGetGuid(out var id) ? id : null;
    }

    private sealed class StatusOnlyHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var response = await base.SendAsync(request, ct);
            // Delivery uses only the status. Do not parse or buffer a remote error body.
            response.Content.Dispose();
            response.Content = new ByteArrayContent([]);
            return response;
        }
    }
}
