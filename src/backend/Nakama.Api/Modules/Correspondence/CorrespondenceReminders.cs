using Microsoft.EntityFrameworkCore;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.BuildingBlocks.Time;
using Nakama.Api.Modules.Notifications;
using Nakama.Api.Modules.Notifications.Domain;
using Nakama.Api.Modules.Projects.Domain;
using Nakama.Api.Modules.Projects.Features;

namespace Nakama.Api.Modules.Correspondence;

internal sealed record PostponeMailReminderRequest(DateTimeOffset? Until);

internal sealed partial class CorrespondenceService
{
    private async Task<object> ReminderView(Scope scope, ProjectMail mail, CancellationToken ct)
    {
        var canPostpone = scope.Editable && mail.ResponsibleId == ActorId && mail.DeadlineUtc.HasValue && !mail.RespondedAt.HasValue;
        var next = canPostpone ? await PersonalReminder(mail.Id).AsNoTracking().FirstOrDefaultAsync(ct) : null;
        return new { canPostpone, nextAt = next?.DueAt, kind = next?.Kind.ToString(), postponed = next?.Postponed ?? false };
    }

    private IQueryable<MailReminder> PersonalReminder(Guid mailId) =>
        db.MailReminders.Where(job => job.MailId == mailId && job.RecipientId == ActorId &&
            job.Kind != MailReminderKind.LeadExpiry && job.ProcessedAt == null)
            .OrderBy(job => job.DueAt).ThenBy(job => job.Kind);

    public Task<IResult> PostponeReminder(Guid projectId, Guid mailId, PostponeMailReminderRequest request, CancellationToken ct) =>
        Write(projectId, async _ =>
        {
            var mail = await InProject(projectId).SingleOrDefaultAsync(item => item.Id == mailId, ct);
            if (mail is null) return Results.NotFound();
            if (mail.ResponsibleId != ActorId || await AssignableMember(projectId, ActorId, ct) is null)
                return Forbidden("Solo el responsable vigente puede posponer su propio recordatorio.");
            if (!mail.DeadlineUtc.HasValue || mail.RespondedAt.HasValue)
                return Conflict("Solo se pueden programar avisos para respuestas pendientes.");

            var job = await PersonalReminder(mailId).FirstOrDefaultAsync(ct);
            if (request.Until is not DateTimeOffset until || until <= clock.UtcNow || (job is not null && until <= job.DueAt))
                return Invalid("Elige una fecha y hora posteriores al próximo aviso o a la hora actual.");

            if (job is null)
            {
                job = await db.MailReminders.FindAsync([mailId, MailReminderKind.FollowUp], ct);
                if (job is null)
                {
                    job = new() { MailId = mailId, Kind = MailReminderKind.FollowUp, RecipientId = ActorId };
                    db.MailReminders.Add(job);
                }
            }
            job.DueAt = until.ToUniversalTime();
            job.ProcessedAt = null;
            job.Postponed = true;
            return Results.NoContent();
        }, ct);

    private async Task ScheduleReminders(ProjectMail mail, bool keepLeadExpiry, CancellationToken ct)
    {
        if (mail.DeadlineUtc is not DateTimeOffset expires || mail.DueDate is not DateOnly date) return;
        await db.MailReminders.Where(job => job.MailId == mail.Id && (!keepLeadExpiry || job.Kind != MailReminderKind.LeadExpiry))
            .ExecuteDeleteAsync(ct);

        DateTimeOffset? advance = date > DateOnly.MinValue ? BusinessDeadline.InUtc(date.AddDays(-1), new TimeOnly(9, 0)) : null;
        if (advance is { } at && at > clock.UtcNow)
            db.MailReminders.Add(new() { MailId = mail.Id, Kind = MailReminderKind.Advance, RecipientId = mail.ResponsibleId, DueAt = at });

        db.MailReminders.Add(new() { MailId = mail.Id, Kind = MailReminderKind.Expiry, RecipientId = mail.ResponsibleId, DueAt = expires });
        if (!keepLeadExpiry || !await db.MailReminders.AnyAsync(job => job.MailId == mail.Id && job.Kind == MailReminderKind.LeadExpiry, ct))
            db.MailReminders.Add(new() { MailId = mail.Id, Kind = MailReminderKind.LeadExpiry, DueAt = expires });
    }
}

internal sealed class MailReminderDispatcher(NakamaDbContext db, IClock clock, INotificationWriter notifications)
{
    public async Task DeliverDueAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var due = await (from job in db.MailReminders.AsNoTracking()
                         join mail in db.ProjectMail.AsNoTracking() on job.MailId equals mail.Id
                         where job.ProcessedAt == null && job.DueAt <= now
                         orderby job.DueAt, job.Kind == MailReminderKind.LeadExpiry ? 0 : 1, job.MailId
                         select new { mail.ProjectId, job.MailId, job.Kind }).Take(80).ToListAsync(ct);
        foreach (var job in due)
            await DeliverAsync(job.ProjectId, job.MailId, job.Kind, ct);
    }

    private async Task DeliverAsync(Guid projectId, Guid mailId, MailReminderKind kind, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // The same project lock protects rescheduling, assignment changes and dispatch across instances.
        var project = await ProjectEndpointHelpers.FindProjectForUpdateAsync(db, projectId, ct);
        var now = clock.UtcNow;
        var job = await db.MailReminders.SingleOrDefaultAsync(item =>
            item.MailId == mailId && item.Kind == kind && item.ProcessedAt == null && item.DueAt <= now, ct);
        if (job is not null)
        {
            var mail = await db.ProjectMail.AsNoTracking().SingleOrDefaultAsync(item => item.Id == mailId, ct);
            if (project is not null && !ProjectEndpointHelpers.IsClosed(project) &&
                mail is { DeadlineUtc: not null, RespondedAt: null } &&
                (kind != MailReminderKind.Advance || job.Postponed || now < mail.DeadlineUtc))
            {
                var recipient = await Recipient(projectId, mail, job, now, ct);
                if (recipient.HasValue)
                    await notifications.WriteAsync([recipient.Value], null, NotificationType.MailReminder, projectId, null,
                        new { mailId, mailSubject = mail.Subject, kind = kind.ToString(), postponed = job.Postponed }, ct);
            }

            job.ProcessedAt = now;
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        db.ChangeTracker.Clear();
    }

    private async Task<Guid?> Recipient(Guid projectId, ProjectMail mail, MailReminder job, DateTimeOffset now, CancellationToken ct)
    {
        var members = from member in db.ProjectMembers.AsNoTracking()
                      join user in db.Users.AsNoTracking() on member.UserId equals user.Id
                      where member.ProjectId == projectId && user.IsActive && !user.MustChangePassword
                      select member;
        if (job.Kind != MailReminderKind.LeadExpiry)
            return job.RecipientId == mail.ResponsibleId && await members.AnyAsync(member => member.UserId == mail.ResponsibleId, ct)
                ? job.RecipientId : null;

        var owner = await members.Where(member => member.Role == ProjectRole.Owner)
            .Select(member => (Guid?)member.UserId).SingleOrDefaultAsync(ct);
        if (owner == mail.ResponsibleId && await db.MailReminders.AnyAsync(item => item.MailId == mail.Id &&
            item.Kind == MailReminderKind.Expiry && item.RecipientId == owner &&
            (!item.Postponed || (item.ProcessedAt == null && item.DueAt <= now)), ct))
            return null;

        return owner;
    }
}

internal sealed class MailReminderWorker(IServiceScopeFactory scopes, ILogger<MailReminderWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(20));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<MailReminderDispatcher>().DeliverDueAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Correspondence reminders will retry ({FailureType}).", exception.GetType().Name);
            }
        }
    }
}
