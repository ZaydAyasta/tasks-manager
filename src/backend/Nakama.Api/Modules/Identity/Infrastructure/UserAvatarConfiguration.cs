using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nakama.Api.Modules.Identity.Domain;

namespace Nakama.Api.Modules.Identity.Infrastructure;

internal sealed class UserAvatarConfiguration : IEntityTypeConfiguration<UserAvatar>
{
    public void Configure(EntityTypeBuilder<UserAvatar> builder)
    {
        builder.ToTable("user_avatars");
        builder.HasKey(avatar => avatar.UserId);
        builder.Property(avatar => avatar.UserId).HasColumnName("user_id");
        builder.Property(avatar => avatar.ContentType).HasColumnName("content_type").HasMaxLength(32);
        builder.Property(avatar => avatar.Image).HasColumnName("image");
        builder.HasOne<User>().WithOne().HasForeignKey<UserAvatar>(avatar => avatar.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
