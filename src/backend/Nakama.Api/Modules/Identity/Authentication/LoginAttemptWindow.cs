namespace Nakama.Api.Modules.Identity.Authentication;

internal sealed class LoginAttemptWindow
{
    public string PartitionKey { get; private set; } = null!;
    public int Attempts { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
}
