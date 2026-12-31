using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nakama.Api.Modules.Identity.Domain;
using Nakama.Api.Modules.Projects.Domain;
using Nakama.Api.Modules.Tasks.Domain;

namespace Nakama.Api.Modules.Correspondence;

internal sealed class MailConfiguration :
    IEntityTypeConfiguration<ProjectMail>, IEntityTypeConfiguration<MailPermission>,
    IEntityTypeConfiguration<MailAttachment>, IEntityTypeConfiguration<MailObservation>,
    IEntityTypeConfiguration<MailDispatch>, IEntityTypeConfiguration<MailHistory>,
    IEntityTypeConfiguration<MailReviewRule>, IEntityTypeConfiguration<MailReview>, IEntityTypeConfiguration<MailReminder>
{
    public void Configure(EntityTypeBuilder<ProjectMail> mail)
    {
        mail.ToTable("project_mail");
        mail.HasKey(item => item.Id);
        mail.HasIndex(item => new { item.ProjectId, item.ReceivedAt, item.Id }).IsDescending(false, true, true);
        mail.Property(item => item.Subject).HasMaxLength(250);
        mail.Property(item => item.SenderName).HasMaxLength(160);
        mail.Property(item => item.SenderEmail).HasMaxLength(254);
        mail.Property(item => item.ExternalReference).HasMaxLength(160);
        mail.Property(item => item.Summary).HasMaxLength(4000);
        mail.Property(item => item.Area).HasMaxLength(64);
        mail.Property(item => item.Version).IsConcurrencyToken();
        mail.HasOne<Project>().WithMany().HasForeignKey(item => item.ProjectId).OnDelete(DeleteBehavior.Cascade);
        mail.HasOne<User>().WithMany().HasForeignKey(item => item.RegisteredById).OnDelete(DeleteBehavior.Restrict);
        mail.HasOne<User>().WithMany().HasForeignKey(item => item.ResponsibleId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MailPermission> permission)
    {
        permission.ToTable("project_mail_permissions");
        permission.HasKey(item => item.ProjectMemberId);
        permission.HasOne<ProjectMember>().WithOne().HasForeignKey<MailPermission>(item => item.ProjectMemberId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<MailAttachment> attachment)
    {
        attachment.ToTable("project_mail_attachments");
        attachment.HasKey(item => item.Id);
        attachment.Property(item => item.FileName).HasMaxLength(260);
        attachment.Property(item => item.StoredFileName).HasMaxLength(128);
        attachment.Property(item => item.ContentType).HasMaxLength(128);
        attachment.HasIndex(item => item.StoredFileName).IsUnique();
        attachment.HasOne<ProjectMail>().WithMany().HasForeignKey(item => item.MailId).OnDelete(DeleteBehavior.Cascade);
        attachment.HasOne<User>().WithMany().HasForeignKey(item => item.UploadedById).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MailObservation> observation)
    {
        observation.ToTable("project_mail_observations");
        observation.HasKey(item => item.Id);
        observation.Property(item => item.Description).HasMaxLength(4000);
        observation.Property(item => item.Version).HasDefaultValue(1).IsConcurrencyToken();
        observation.HasOne<ProjectMail>().WithMany().HasForeignKey(item => item.MailId).OnDelete(DeleteBehavior.Cascade);
        observation.HasOne<MailAttachment>().WithMany().HasForeignKey(item => item.AttachmentId).OnDelete(DeleteBehavior.NoAction);
        observation.HasOne<WorkTask>().WithMany().HasForeignKey(item => item.TaskId).OnDelete(DeleteBehavior.SetNull);
        observation.HasOne<User>().WithMany().HasForeignKey(item => item.RegisteredById).OnDelete(DeleteBehavior.Restrict);
        observation.HasOne<User>().WithMany().HasForeignKey(item => item.ResponsibleId).OnDelete(DeleteBehavior.Restrict);
        observation.HasOne<User>().WithMany().HasForeignKey(item => item.ResolvedById).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MailDispatch> dispatch)
    {
        dispatch.ToTable("project_mail_dispatches");
        dispatch.HasKey(item => new { item.MailId, item.Kind });
        dispatch.Property(item => item.Kind).HasMaxLength(20);
        dispatch.Property(item => item.Recipient).HasMaxLength(254);
        dispatch.Property(item => item.Summary).HasMaxLength(4000);
        dispatch.Property(item => item.EvidenceReference).HasMaxLength(500);
        dispatch.HasOne<ProjectMail>().WithMany().HasForeignKey(item => item.MailId).OnDelete(DeleteBehavior.Cascade);
        dispatch.HasOne<MailAttachment>().WithMany().HasForeignKey(item => item.EvidenceAttachmentId).OnDelete(DeleteBehavior.NoAction);
        dispatch.HasOne<User>().WithMany().HasForeignKey(item => item.RegisteredById).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MailHistory> history)
    {
        history.ToTable("project_mail_history");
        history.HasKey(item => item.Id);
        history.HasIndex(item => new { item.MailId, item.CreatedAt });
        history.Property(item => item.Event).HasMaxLength(40);
        history.Property(item => item.Reason).HasMaxLength(500);
        history.Property(item => item.Details).HasColumnType("jsonb");
        history.HasOne<ProjectMail>().WithMany().HasForeignKey(item => item.MailId).OnDelete(DeleteBehavior.Cascade);
        history.HasOne<User>().WithMany().HasForeignKey(item => item.ActorId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MailReviewRule> rule)
    {
        rule.ToTable("project_mail_review_rules");
        rule.HasKey(item => new { item.ProjectId, item.Kind });
        rule.Property(item => item.Kind).HasConversion<string>().HasMaxLength(20);
        rule.HasOne<Project>().WithMany().HasForeignKey(item => item.ProjectId).OnDelete(DeleteBehavior.Cascade);
        rule.HasOne<ProjectMember>().WithMany().HasForeignKey(item => item.ValidatorMemberId).OnDelete(DeleteBehavior.SetNull);
        rule.HasOne<ProjectMember>().WithMany().HasForeignKey(item => item.BackupMemberId).OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<MailReview> review)
    {
        review.ToTable("project_mail_reviews");
        review.HasKey(item => item.Id);
        review.Property(item => item.Action).HasConversion<string>().HasMaxLength(20);
        review.Property(item => item.Reason).HasMaxLength(500);
        review.Property(item => item.PreviousText).HasMaxLength(4000);
        review.HasIndex(item => new { item.MailId, item.ObservationId, item.Revision });
        review.HasOne<ProjectMail>().WithMany().HasForeignKey(item => item.MailId).OnDelete(DeleteBehavior.Cascade);
        review.HasOne<MailObservation>().WithMany().HasForeignKey(item => item.ObservationId).OnDelete(DeleteBehavior.NoAction);
        review.HasOne<User>().WithMany().HasForeignKey(item => item.ActorId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MailReminder> reminder)
    {
        reminder.ToTable("project_mail_reminders");
        reminder.HasKey(item => new { item.MailId, item.Kind });
        reminder.Property(item => item.Kind).HasConversion<string>().HasMaxLength(20);
        reminder.HasIndex(item => item.DueAt).HasFilter("\"ProcessedAt\" IS NULL");
        reminder.HasOne<ProjectMail>().WithMany().HasForeignKey(item => item.MailId).OnDelete(DeleteBehavior.Cascade);
        reminder.HasOne<User>().WithMany().HasForeignKey(item => item.RecipientId).OnDelete(DeleteBehavior.Restrict);
    }
}
