using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nakama.Api.BuildingBlocks.Persistence;
using Nakama.Api.BuildingBlocks.Time;
using Nakama.Api.Modules.Identity.Authentication;
using Nakama.Api.Modules.Identity.Domain;
using Nakama.Api.Modules.Notifications;
using Nakama.Api.Modules.Notifications.Domain;
using Nakama.Api.Modules.Projects.Domain;
using Nakama.Api.Modules.Projects.Features;
using Nakama.Api.Modules.Tasks.Infrastructure;

namespace Nakama.Api.Modules.Correspondence;

internal sealed partial class CorrespondenceService(
    NakamaDbContext db, ICurrentUser current, IClock clock, INotificationWriter notifications,
    IAttachmentStorage storage, IOptions<AttachmentOptions> attachments)
{
    private sealed record Scope(Project Project, bool CanConfigure, bool CanRegister, bool CanReassign)
    {
        public bool Editable => !ProjectEndpointHelpers.IsClosed(Project);
        public bool CanRespond(ProjectMail mail, Guid actorId) => CanReassign || mail.ResponsibleId == actorId;
        public bool CanAddEvidence(ProjectMail mail, Guid actorId) =>
            CanRespond(mail, actorId) || (CanRegister && mail.RegisteredById == actorId);
    }

    private Guid ActorId => current.UserId;

    private async Task<Scope?> FindScope(Guid projectId, bool forUpdate, CancellationToken ct)
    {
        var project = forUpdate
            ? await ProjectEndpointHelpers.FindProjectForUpdateAsync(db, projectId, ct)
            : await db.Projects.AsNoTracking().SingleOrDefaultAsync(item => item.Id == projectId, ct);
        if (project is null) return null;

        var admin = await CurrentUserAccess.IsActiveAdminAsync(db, current, ct);
        var membership = await db.ProjectMembers.AsNoTracking().SingleOrDefaultAsync(
            member => member.ProjectId == projectId && member.UserId == ActorId, ct);
        if (!admin && membership is null) return null;

        var canConfigure = admin || membership?.Role == ProjectRole.Owner;
        var permission = membership is null || canConfigure ? null : await db.MailPermissions.AsNoTracking()
            .SingleOrDefaultAsync(item => item.ProjectMemberId == membership.Id, ct);
        return new(project, canConfigure, canConfigure || permission?.CanRegister == true, canConfigure || permission?.CanReassign == true);
    }

    private IQueryable<MailCandidate> Candidates(Guid projectId) =>
        from member in db.ProjectMembers.AsNoTracking()
        join user in db.Users.AsNoTracking() on member.UserId equals user.Id
        join grant in db.MailPermissions.AsNoTracking() on member.Id equals grant.ProjectMemberId into grants
        from grant in grants.DefaultIfEmpty()
        where member.ProjectId == projectId && user.IsActive && !user.MustChangePassword
        orderby user.FullName, user.Id
        select new MailCandidate(user.Id, user.FullName, member.Role == ProjectRole.Owner,
            grant != null && grant.CanRegister, grant != null && grant.CanReassign);

    private IQueryable<ProjectMail> InProject(Guid projectId) => db.ProjectMail.Where(mail => mail.ProjectId == projectId);

    private async Task<MailPerson?> AssignableMember(Guid projectId, Guid userId, CancellationToken ct)
    {
        if (!await db.ProjectMembers.AnyAsync(member => member.ProjectId == projectId && member.UserId == userId, ct))
            return null;
        var user = await ProjectEndpointHelpers.FindUserForAssignmentAsync(db, userId, ct);
        return user is { IsActive: true, MustChangePassword: false } ? new(user.Id, user.FullName) : null;
    }

    private async Task<IResult> Write(Guid projectId, Func<Scope, Task<IResult>> action, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var scope = await FindScope(projectId, true, ct);
        if (scope is null) return Results.NotFound();
        if (!scope.Editable) return ProjectEndpointHelpers.ProjectClosed();

        try
        {
            var result = await action(scope);
            if (result is IStatusCodeHttpResult { StatusCode: >= 200 and < 300 })
            {
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }

            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("El registro cambió. Vuelve a abrirlo antes de guardar.");
        }
    }

    public async Task<IResult> Context(Guid projectId, CancellationToken ct)
    {
        var scope = await FindScope(projectId, false, ct);
        if (scope is null) return Results.NotFound();
        var candidates = await Candidates(projectId).ToListAsync(ct);
        return Results.Ok(new
        {
            projectName = scope.Project.Name,
            isProjectClosed = !scope.Editable,
            canRegister = scope.Editable && scope.CanRegister,
            canConfigure = scope.Editable && scope.CanConfigure,
            canChooseWithoutOwner = scope.CanReassign,
            owner = candidates.FirstOrDefault(person => person.IsOwner),
            candidates = candidates.Select(person => new MailPerson(person.Id, person.FullName)),
            permissions = scope.CanConfigure ? candidates.Where(person => !person.IsOwner).ToArray() : [],
            validation = scope.CanConfigure ? await ValidationSettings(projectId, ct) : null,
            areas = UserAreas.All,
            maxFileSizeBytes = attachments.Value.MaxFileSizeBytes
        });
    }

    public async Task<IResult> List(Guid projectId, DateTimeOffset? before, Guid? beforeId, CancellationToken ct)
    {
        if (await FindScope(projectId, false, ct) is null) return Results.NotFound();
        if (before.HasValue != beforeId.HasValue) return Invalid("La posición de la lista no es válida.");

        var query = InProject(projectId).AsNoTracking();
        if (before.HasValue)
        {
            var time = before.Value.ToUniversalTime();
            query = query.Where(mail => mail.ReceivedAt < time ||
                (mail.ReceivedAt == time && mail.Id.CompareTo(beforeId!.Value) < 0));
        }

        const int limit = 40;
        var rows = await (from mail in query
                          join user in db.Users.AsNoTracking() on mail.ResponsibleId equals user.Id
                          orderby mail.ReceivedAt descending, mail.Id descending
                          select new { mail, user.FullName }).Take(limit + 1).ToListAsync(ct);
        var now = clock.UtcNow;
        var page = rows.Take(limit).ToList();
        var requiresReview = await db.MailReviewRules.AnyAsync(rule => rule.ProjectId == projectId &&
            rule.Kind == MailRecordKind.Mail && rule.Required, ct);
        var ids = page.Select(row => row.mail.Id).ToArray();
        var lastReviews = requiresReview && ids.Length > 0
            ? await db.MailReviews.AsNoTracking().Where(entry => ids.Contains(entry.MailId) && entry.ObservationId == null)
                .GroupBy(entry => entry.MailId).Select(group => new
                {
                    MailId = group.Key, Last = group.OrderByDescending(entry => entry.Revision).Select(entry => entry.Action).First()
                }).ToDictionaryAsync(entry => entry.MailId, entry => entry.Last.ToString(), ct)
            : [];
        return Results.Ok(new
        {
            items = page.Select(row => new
            {
                row.mail.Id, row.mail.Subject, row.mail.SenderName, row.mail.Area, row.mail.ReceivedAt,
                row.mail.DueDate, row.mail.DueTime, responsible = new MailPerson(row.mail.ResponsibleId, row.FullName),
                status = row.mail.ResponseStatus(now), validationStatus = ReviewStatus(requiresReview, lastReviews.GetValueOrDefault(row.mail.Id))
            }),
            next = rows.Count > limit ? new { before = page[^1].mail.ReceivedAt, beforeId = page[^1].mail.Id } : null
        });
    }

    public async Task<IResult> Detail(Guid projectId, Guid mailId, CancellationToken ct)
    {
        var scope = await FindScope(projectId, false, ct);
        if (scope is null) return Results.NotFound();
        var mail = await InProject(projectId).AsNoTracking().SingleOrDefaultAsync(item => item.Id == mailId, ct);
        if (mail is null) return Results.NotFound();

        var people = await db.Users.AsNoTracking().Where(user => user.Id == mail.ResponsibleId || user.Id == mail.RegisteredById)
            .ToDictionaryAsync(user => user.Id, user => user.FullName, ct);
        var files = await (from file in db.MailAttachments.AsNoTracking()
                           join user in db.Users.AsNoTracking() on file.UploadedById equals user.Id
                           where file.MailId == mail.Id
                           orderby file.UploadedAt, file.Id
                           select new { file.Id, file.FileName, file.SizeBytes, file.ContentType, file.UploadedAt,
                               uploadedBy = new MailPerson(user.Id, user.FullName) }).ToListAsync(ct);
        var dispatches = await (from dispatch in db.MailDispatches.AsNoTracking()
                               join user in db.Users.AsNoTracking() on dispatch.RegisteredById equals user.Id
                               where dispatch.MailId == mail.Id
                               orderby dispatch.SentAt, dispatch.Kind
                               select new { dispatch.Kind, dispatch.Recipient, dispatch.Summary, dispatch.SentAt,
                                   dispatch.RegisteredAt, dispatch.EvidenceReference, dispatch.EvidenceAttachmentId,
                                   registeredBy = new MailPerson(user.Id, user.FullName) }).ToListAsync(ct);
        var history = await (from entry in db.MailHistory.AsNoTracking()
                             join user in db.Users.AsNoTracking() on entry.ActorId equals user.Id
                             where entry.MailId == mail.Id
                             orderby entry.CreatedAt descending, entry.Id descending
                             select new { entry.Event, entry.CreatedAt, entry.Reason, entry.Details,
                                 actor = new MailPerson(user.Id, user.FullName) }).ToListAsync(ct);
        var now = clock.UtcNow;

        return Results.Ok(new
        {
            mail.Id, mail.Subject, mail.SenderName, mail.SenderEmail, mail.ExternalReference, mail.Summary, mail.Area,
            mail.ReceivedAt, mail.RegisteredAt, mail.DueDate, mail.DueTime, mail.Version, source = "Manual",
            requiresResponse = mail.DeadlineUtc.HasValue,
            status = mail.ResponseStatus(now),
            responsible = new MailPerson(mail.ResponsibleId, people[mail.ResponsibleId]),
            registeredBy = new MailPerson(mail.RegisteredById, people[mail.RegisteredById]),
            canReassign = scope.Editable && scope.CanReassign,
            canChangeDeadline = scope.Editable && scope.CanReassign && mail.DeadlineUtc.HasValue && !mail.RespondedAt.HasValue,
            canRespond = scope.Editable && scope.CanRespond(mail, ActorId),
            canAddEvidence = scope.Editable && scope.CanAddEvidence(mail, ActorId),
            attachments = files, dispatches,
            validation = await MailReviewView(scope, mail, ct),
            reminders = await ReminderView(scope, mail, ct),
            observations = await ObservationRows(projectId, mailId, scope, ct),
            history = history.Select(entry => new { entry.Event, entry.CreatedAt, entry.Reason, entry.actor,
                details = entry.Details is null ? (JsonElement?)null : JsonSerializer.Deserialize<JsonElement>(entry.Details) })
        });
    }

    public Task<IResult> SetPermission(Guid projectId, Guid userId, UpdateMailPermissionRequest request, CancellationToken ct) =>
        Write(projectId, async scope =>
        {
            if (!scope.CanConfigure) return Forbidden("Solo jefatura o administración puede configurar los permisos de correos.");
            if (request.CanRegister is not bool canRegister || request.CanReassign is not bool canReassign)
                return Invalid("Indica ambos permisos del miembro.");
            var member = await db.ProjectMembers.SingleOrDefaultAsync(item => item.ProjectId == projectId && item.UserId == userId, ct);
            if (member is null || member.Role == ProjectRole.Owner ||
                await AssignableMember(projectId, userId, ct) is null)
                return Invalid("Selecciona un miembro activo del proyecto.");

            var permission = await db.MailPermissions.FindAsync([member.Id], ct);
            if (permission is null)
            {
                permission = new() { ProjectMemberId = member.Id };
                db.MailPermissions.Add(permission);
            }

            permission.CanRegister = canRegister;
            permission.CanReassign = canReassign;
            return Results.NoContent();
        }, ct);

    public Task<IResult> Register(Guid projectId, RegisterMailRequest request, CancellationToken ct) =>
        Write(projectId, async scope =>
        {
            if (!scope.CanRegister) return Forbidden("Necesitas permiso para registrar correos en este proyecto.");
            if (request.Id == Guid.Empty) return Invalid("El identificador del correo no es válido.");

            if (request.Id is Guid id && await db.ProjectMail.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct) is { } existing)
                return existing.ProjectId == projectId && existing.RegisteredById == ActorId
                    ? Created(projectId, existing.Id) : Conflict("El identificador del registro ya está en uso.");

            if (request.ReceivedAt is not { } received || received > clock.UtcNow)
                return Invalid("Indica la fecha y hora real de recepción.");
            if (!Required(request.SenderName, 160) || !Required(request.Subject, 250) || !Required(request.Summary, 4000))
                return Invalid("Completa el remitente, asunto y resumen con la extensión permitida.");
            if (!UserAreas.All.Contains(request.Area))
                return Invalid("Selecciona el área relacionada.");
            if (!Optional(request.SenderEmail, 254) || !Optional(request.ExternalReference, 160) ||
                (Clean(request.SenderEmail) is string sender && !new EmailAddressAttribute().IsValid(sender)))
                return Invalid("Revisa el correo del remitente o la referencia externa.");

            DateTimeOffset? deadline = request.DueDate is DateOnly date ? BusinessDeadline.InUtc(date, request.DueTime) : null;
            if (request.RequiresResponse is null || (request.RequiresResponse.Value
                ? !ValidDeadline(received, request.DueTime, deadline)
                : request.DueDate.HasValue || request.DueTime.HasValue))
                return Invalid("Indica si requiere respuesta. El plazo debe ser igual o posterior a la recepción.");

            var candidates = await Candidates(projectId).ToListAsync(ct);
            var owner = candidates.FirstOrDefault(person => person.IsOwner);
            if (owner is null && !scope.CanReassign)
                return Conflict("No hay una jefatura activa. Pide a alguien autorizado que designe al responsable.");
            if (owner is not null && owner.Id != request.ResponsibleId)
                return Conflict("La jefatura cambió. Recarga el formulario y confirma el responsable actual.");
            var responsible = owner ?? candidates.Find(person => person.Id == request.ResponsibleId);
            if (responsible is null || await AssignableMember(projectId, responsible.Id, ct) is null)
                return Invalid("Selecciona un responsable activo del proyecto.");

            var mail = new ProjectMail
            {
                Id = request.Id ?? Guid.NewGuid(), ProjectId = projectId, Subject = request.Subject!.Trim(),
                SenderName = request.SenderName!.Trim(), SenderEmail = Clean(request.SenderEmail),
                ExternalReference = Clean(request.ExternalReference), Summary = request.Summary!.Trim(), Area = request.Area!,
                ReceivedAt = received.ToUniversalTime(), RegisteredById = ActorId, RegisteredAt = clock.UtcNow,
                ResponsibleId = responsible.Id, DueDate = request.DueDate, DueTime = request.DueTime, DeadlineUtc = deadline
            };
            db.ProjectMail.Add(mail);
            Record(mail.Id, "Registered", details: new { responsibleId = responsible.Id, responsible = responsible.FullName });
            await NotifyAssignment(mail, ct);
            await ScheduleReminders(mail, false, ct);
            return Created(projectId, mail.Id);
        }, ct);

    public Task<IResult> Reassign(Guid projectId, Guid mailId, ReassignMailRequest request, CancellationToken ct) =>
        Write(projectId, async scope =>
        {
            if (!scope.CanReassign) return Forbidden("No tienes permiso para reasignar correos en este proyecto.");
            var mail = await InProject(projectId).SingleOrDefaultAsync(item => item.Id == mailId, ct);
            if (mail is null) return Results.NotFound();
            if (mail.Version != request.Version) return Conflict("El correo cambió. Recárgalo antes de reasignar.");
            if (!Required(request.Reason, 500)) return Invalid("Indica el motivo de la reasignación.");
            var next = request.ResponsibleId is Guid nextId ? await AssignableMember(projectId, nextId, ct) : null;
            if (next is null || next.Id == mail.ResponsibleId)
                return Invalid("Elige a otra persona activa del proyecto.");

            var previousId = mail.ResponsibleId;
            var previous = await db.Users.Where(user => user.Id == previousId).Select(user => user.FullName).SingleAsync(ct);
            mail.ResponsibleId = next.Id;
            mail.Version++;
            Record(mail.Id, "Reassigned", request.Reason, new { previousId, previous, nextId = next.Id, next = next.FullName });
            await ReopenApprovedMail(mail, request.Reason, ct);
            if (!mail.RespondedAt.HasValue) await ScheduleReminders(mail, true, ct);
            await NotifyAssignment(mail, ct);
            return Results.NoContent();
        }, ct);

    public Task<IResult> ChangeDeadline(Guid projectId, Guid mailId, ChangeMailDeadlineRequest request, CancellationToken ct) =>
        Write(projectId, async scope =>
        {
            if (!scope.CanReassign) return Forbidden("No tienes permiso para cambiar plazos en este proyecto.");
            var mail = await InProject(projectId).SingleOrDefaultAsync(item => item.Id == mailId, ct);
            if (mail is null) return Results.NotFound();
            if (mail.Version != request.Version || mail.DeadlineUtc is null || mail.RespondedAt.HasValue)
                return Conflict("El plazo solo se puede cambiar mientras la respuesta esté pendiente. Recarga el correo.");
            var deadline = request.DueDate is DateOnly date ? BusinessDeadline.InUtc(date, request.DueTime) : null;
            if (!Required(request.Reason, 500) || !ValidDeadline(mail.ReceivedAt, request.DueTime, deadline))
                return Invalid("Indica el motivo y un plazo igual o posterior a la recepción.");
            if (request.DueDate == mail.DueDate && request.DueTime == mail.DueTime) return Results.NoContent();

            Record(mail.Id, "DeadlineChanged", request.Reason, new
            {
                previousDate = mail.DueDate, previousTime = mail.DueTime, nextDate = request.DueDate, nextTime = request.DueTime
            });
            mail.DueDate = request.DueDate;
            mail.DueTime = request.DueTime;
            mail.DeadlineUtc = deadline;
            mail.Version++;
            await ReopenApprovedMail(mail, request.Reason, ct);
            await ScheduleReminders(mail, false, ct);
            return Results.NoContent();
        }, ct);

    public Task<IResult> RecordDispatch(Guid projectId, Guid mailId, RecordMailDispatchRequest request, CancellationToken ct) =>
        Write(projectId, async scope =>
        {
            var mail = await InProject(projectId).SingleOrDefaultAsync(item => item.Id == mailId, ct);
            if (mail is null) return Results.NotFound();
            if (!scope.CanRespond(mail, ActorId)) return Forbidden("Solo el responsable o alguien autorizado puede registrar el envío.");
            if (mail.Version != request.Version) return Conflict("El correo cambió. Recárgalo antes de guardar el envío.");
            if (request.Kind is not ("Response" or "Acknowledgement") || !Required(request.Recipient, 254) ||
                !Required(request.Summary, 4000) || !Optional(request.EvidenceReference, 500) ||
                request.SentAt is not { } sent || sent < mail.ReceivedAt || sent > clock.UtcNow)
                return Invalid("Indica destinatario, resumen y una fecha de envío entre la recepción y ahora.");
            if (await db.MailDispatches.AnyAsync(item => item.MailId == mailId && item.Kind == request.Kind, ct))
                return Conflict("Ya hay un envío de este tipo registrado para el correo.");
            if (!await ValidAttachment(mailId, request.EvidenceAttachmentId, ct))
                return Invalid("El archivo de evidencia debe pertenecer a este correo.");

            db.MailDispatches.Add(new()
            {
                MailId = mailId, Kind = request.Kind, Recipient = request.Recipient!.Trim(), Summary = request.Summary!.Trim(),
                SentAt = sent.ToUniversalTime(), EvidenceReference = Clean(request.EvidenceReference),
                EvidenceAttachmentId = request.EvidenceAttachmentId, RegisteredById = ActorId, RegisteredAt = clock.UtcNow
            });
            if (request.Kind == "Response")
            {
                mail.RespondedAt = sent.ToUniversalTime();
                await db.MailReminders.Where(job => job.MailId == mail.Id && job.ProcessedAt == null).ExecuteDeleteAsync(ct);
            }
            mail.Version++;
            Record(mailId, request.Kind == "Response" ? "ResponseRecorded" : "AcknowledgementRecorded");
            return Results.NoContent();
        }, ct);

    private Task<bool> ValidAttachment(Guid mailId, Guid? attachmentId, CancellationToken ct) =>
        attachmentId is null ? Task.FromResult(true) :
            db.MailAttachments.AnyAsync(file => file.MailId == mailId && file.Id == attachmentId, ct);

    private void Record(Guid mailId, string eventType, string? reason = null, object? details = null) =>
        db.MailHistory.Add(new()
        {
            MailId = mailId, Event = eventType, ActorId = ActorId, CreatedAt = clock.UtcNow,
            Reason = Clean(reason), Details = details is null ? null : JsonSerializer.Serialize(details)
        });

    private Task NotifyAssignment(ProjectMail mail, CancellationToken ct) =>
        notifications.WriteAsync([mail.ResponsibleId], ActorId, NotificationType.MailAssigned, mail.ProjectId, null,
            new { mailId = mail.Id, mailSubject = mail.Subject }, ct);

    private static bool ValidDeadline(DateTimeOffset received, TimeOnly? dueTime, DateTimeOffset? deadline) =>
        deadline is DateTimeOffset end && (dueTime.HasValue ? end >= received : end > received);
    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    private static bool Required(string? text, int length) => Clean(text) is string value && Fits(value, length);
    private static bool Optional(string? text, int length) => Clean(text) is not string value || Fits(value, length);
    private static bool Fits(string value, int length) => value.Length <= length && !value.Contains('\0');
    private static IResult Invalid(string title) => Results.Problem(title: title, statusCode: 400);
    private static IResult Forbidden(string title) => Results.Problem(title: title, statusCode: 403);
    private static IResult Conflict(string title) => Results.Problem(title: title, statusCode: 409);
    private static IResult Created(Guid projectId, Guid mailId) =>
        Results.Created($"/api/projects/{projectId}/correspondence/{mailId}", new { id = mailId });
}
