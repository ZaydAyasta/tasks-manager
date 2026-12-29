namespace Nakama.Api.Modules.Identity.Domain;

internal sealed class UserAvatar
{
    private UserAvatar() { }

    internal UserAvatar(Guid userId, string contentType, byte[] image)
    {
        UserId = userId;
        Replace(contentType, image);
    }

    public Guid UserId { get; private set; }
    public string ContentType { get; private set; } = null!;
    public byte[] Image { get; private set; } = null!;

    internal void Replace(string contentType, byte[] image)
    {
        ContentType = contentType;
        Image = image;
    }
}
