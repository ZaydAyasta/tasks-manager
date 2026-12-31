using Microsoft.EntityFrameworkCore;
using Nakama.Api.Modules.Activity.Domain;
using Nakama.Api.Modules.Correspondence;
using Nakama.Api.Modules.Identity.Domain;
using Nakama.Api.Modules.Projects.Domain;
using Nakama.Api.Modules.Tasks.Domain;
using Nakama.Api.Modules.Tasks.Infrastructure;
using Nakama.Api.Modules.Notifications.Domain;

namespace Nakama.Api.BuildingBlocks.Persistence;

public sealed class NakamaDbContext(DbContextOptions<NakamaDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    internal DbSet<UserAvatar> UserAvatars => Set<UserAvatar>();
    internal DbSet<RevokedSession> RevokedSessions => Set<RevokedSession>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<Stage> Stages => Set<Stage>();
    public DbSet<StageMember> StageMembers => Set<StageMember>();
    public DbSet<WorkTask> Tasks => Set<WorkTask>();
    public DbSet<TaskAssignee> TaskAssignees => Set<TaskAssignee>();
    public DbSet<TaskBlocker> TaskBlockers => Set<TaskBlocker>();
    public DbSet<Subtask> Subtasks => Set<Subtask>();
    public DbSet<TaskDependency> TaskDependencies => Set<TaskDependency>();
    public DbSet<TaskComment> TaskComments => Set<TaskComment>();
    public DbSet<TaskAttachment> TaskAttachments => Set<TaskAttachment>();
    internal DbSet<AttachmentCleanup> AttachmentCleanup => Set<AttachmentCleanup>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
    internal DbSet<DesktopSubscription> DesktopSubscriptions => Set<DesktopSubscription>();
    internal DbSet<DesktopDelivery> DesktopDeliveries => Set<DesktopDelivery>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    internal DbSet<ProjectMail> ProjectMail => Set<ProjectMail>();
    internal DbSet<MailPermission> MailPermissions => Set<MailPermission>();
    internal DbSet<MailAttachment> MailAttachments => Set<MailAttachment>();
    internal DbSet<MailObservation> MailObservations => Set<MailObservation>();
    internal DbSet<MailDispatch> MailDispatches => Set<MailDispatch>();
    internal DbSet<MailHistory> MailHistory => Set<MailHistory>();
    internal DbSet<MailReviewRule> MailReviewRules => Set<MailReviewRule>();
    internal DbSet<MailReview> MailReviews => Set<MailReview>();
    internal DbSet<MailReminder> MailReminders => Set<MailReminder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NakamaDbContext).Assembly);
    }
}
