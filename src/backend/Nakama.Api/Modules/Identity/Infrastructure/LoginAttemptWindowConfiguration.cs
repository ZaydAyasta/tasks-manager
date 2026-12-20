using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nakama.Api.Modules.Identity.Authentication;

namespace Nakama.Api.Modules.Identity.Infrastructure;

internal sealed class LoginAttemptWindowConfiguration : IEntityTypeConfiguration<LoginAttemptWindow>
{
    public void Configure(EntityTypeBuilder<LoginAttemptWindow> builder)
    {
        builder.ToTable("login_attempt_windows");
        builder.HasKey(window => window.PartitionKey);
        builder.Property(window => window.PartitionKey).HasColumnName("partition_key").HasMaxLength(64);
        builder.Property(window => window.Attempts).HasColumnName("attempts");
        builder.Property(window => window.ExpiresAt).HasColumnName("expires_at");
        builder.HasIndex(window => window.ExpiresAt);
    }
}
