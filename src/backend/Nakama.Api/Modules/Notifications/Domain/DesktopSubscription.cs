namespace Nakama.Api.Modules.Notifications.Domain;

internal sealed class DesktopSubscription
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid UserId { get; init; }
    public string SessionFingerprint { get; init; } = null!;
    public int SecurityVersion { get; init; }
    public string EndpointHash { get; init; } = null!;
    public string Endpoint { get; init; } = null!;
    public string PublicKey { get; init; } = null!;
    public string AuthSecret { get; init; } = null!;
}

internal sealed class DesktopDelivery
{
    public Guid NotificationId { get; init; }
    public Guid SubscriptionId { get; init; }
    public int Attempts { get; private set; }
    public DateTimeOffset DueAt { get; init; }
}
