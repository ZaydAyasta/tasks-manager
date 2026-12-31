using Microsoft.EntityFrameworkCore;
using Nakama.Api.Modules.Projects.Features;
using Nakama.Api.Modules.Tasks.Features;
using Nakama.Api.Modules.Tasks.Infrastructure;

namespace Nakama.Api.Modules.Correspondence;

internal sealed partial class CorrespondenceService
{
    private sealed record ObservationView(Guid Id, Guid MailId, string MailSubject, string Description, MailPerson Responsible,
        DateOnly DueDate, TimeOnly? DueTime, string Status, Guid? AttachmentId, string? FileName, Guid? TaskId, string? TaskTitle,
        DateTimeOffset RegisteredAt, MailPerson RegisteredBy, DateTimeOffset? ResolvedAt, MailPerson? ResolvedBy, bool CanResolve, ReviewView Validation);

    private async Task<IReadOnlyList<ObservationView>> ObservationRows(Guid projectId, Guid? mailId, Scope scope, CancellationToken ct)
    {
        var rows = await (from observation in db.MailObservations.AsNoTracking()
                          join mail in InProject(projectId).AsNoTracking() on observation.MailId equals mail.Id
                          join user in db.Users.AsNoTracking() on observation.ResponsibleId equals user.Id
                          join author in db.Users.AsNoTracking() on observation.RegisteredById equals author.Id
                          join resolver in db.Users.AsNoTracking() on observation.ResolvedById equals resolver.Id into resolvers
                          from resolver in resolvers.DefaultIfEmpty()
                          join file in db.MailAttachments.AsNoTracking() on observation.AttachmentId equals file.Id into files
                          from file in files.DefaultIfEmpty()
                          join task in db.Tasks.AsNoTracking() on observation.TaskId equals task.Id into tasks
                          from task in tasks.DefaultIfEmpty()
                          where !mailId.HasValue || mail.Id == mailId.Value
                          orderby observation.ResolvedAt.HasValue, observation.DeadlineUtc, observation.Id
                          select new { observation, mail.Subject, user.FullName, Author = author.FullName, ResolvedBy = resolver == null ? null : resolver.FullName,
                              FileName = file == null ? null : file.FileName, TaskTitle = task == null ? null : task.Title }).ToListAsync(ct);
        var now = clock.UtcNow;
        var rule = await db.MailReviewRules.AsNoTracking().SingleOrDefaultAsync(
            item => item.ProjectId == projectId && item.Kind == MailRecordKind.Observation, ct);
        var candidates = rule?.Required == true ? await ReviewCandidates(projectId).ToListAsync(ct) : [];
        var ids = rows.Select(row => row.observation.Id).ToArray();
        var reviews = (await ReviewHistory(db.MailReviews.Where(entry => entry.ObservationId.HasValue &&
            ids.Contains(entry.ObservationId.Value)), ct)).ToLookup(entry => entry.ObservationId);
        return rows.Select(row =>
        {
            var item = row.observation;
            return new ObservationView(item.Id, item.MailId, row.Subject, item.Description, new(item.ResponsibleId, row.FullName),
                item.DueDate, item.DueTime, item.Status(now), item.AttachmentId, row.FileName, item.TaskId, row.TaskTitle,
                item.RegisteredAt, new(item.RegisteredById, row.Author), item.ResolvedAt,
                item.ResolvedById is Guid resolverId ? new(resolverId, row.ResolvedBy!) : null, scope.Editable && item.ResolvedAt is null &&
                    (scope.CanReassign || item.ResponsibleId == ActorId),
                RenderReview(scope, rule, candidates, item.RegisteredById, item.ResponsibleId,
                    item.Version, reviews[item.Id].ToArray()));
        }).ToArray();
    }

    public async Task<IResult> Observations(Guid projectId, CancellationToken ct)
    {
        var scope = await FindScope(projectId, false, ct);
        return scope is null ? Results.NotFound() : Results.Ok(await ObservationRows(projectId, null, scope, ct));
    }

    public Task<IResult> RegisterObservation(Guid projectId, Guid mailId, RegisterMailObservationRequest request, CancellationToken ct) =>
        Write(projectId, async scope =>
        {
            var mail = await InProject(projectId).SingleOrDefaultAsync(item => item.Id == mailId, ct);
            if (mail is null) return Results.NotFound();
            if (!scope.CanAddEvidence(mail, ActorId)) return Forbidden("No tienes permiso para registrar observaciones en este correo.");
            if (!Required(request.Description, 4000) || request.DueDate is not DateOnly date)
                return Invalid("Completa la descripción y el plazo de la observación.");
            var deadline = BusinessDeadline.InUtc(date, request.DueTime);
            if (!ValidDeadline(mail.ReceivedAt, request.DueTime, deadline))
                return Invalid("El plazo de la observación debe ser igual o posterior a la recepción.");
            var responsibleId = request.ResponsibleId ?? mail.ResponsibleId;
            if (responsibleId != mail.ResponsibleId && !scope.CanReassign)
                return Forbidden("Solo alguien con permiso de reasignación puede elegir otra persona.");
            if (await AssignableMember(projectId, responsibleId, ct) is null)
                return Invalid("Elige una persona activa. Si el responsable ya no pertenece al proyecto, pide una reasignación.");
            if (!await ValidAttachment(mailId, request.AttachmentId, ct))
                return Invalid("El adjunto de origen debe pertenecer a este correo.");
            if (request.TaskId.HasValue && !await db.Tasks.AnyAsync(task => task.Id == request.TaskId && task.ProjectId == projectId, ct))
                return Invalid("La tarea vinculada debe pertenecer al mismo proyecto.");

            var observation = new MailObservation
            {
                MailId = mailId, Description = request.Description!.Trim(), ResponsibleId = responsibleId, DueDate = date,
                DueTime = request.DueTime, DeadlineUtc = deadline!.Value, AttachmentId = request.AttachmentId,
                TaskId = request.TaskId, RegisteredById = ActorId, RegisteredAt = clock.UtcNow
            };
            db.MailObservations.Add(observation);
            Record(mailId, "ObservationRegistered", details: new { observationId = observation.Id, attachmentId = observation.AttachmentId });
            return Results.Created($"/api/projects/{projectId}/correspondence/{mailId}", new { id = observation.Id });
        }, ct);

    public Task<IResult> ResolveObservation(Guid projectId, Guid mailId, Guid observationId, CancellationToken ct) =>
        Write(projectId, async scope =>
        {
            var observation = await db.MailObservations.SingleOrDefaultAsync(item => item.Id == observationId && item.MailId == mailId
                && db.ProjectMail.Any(mail => mail.Id == item.MailId && mail.ProjectId == projectId), ct);
            if (observation is null) return Results.NotFound();
            if (observation.ResponsibleId != ActorId && !scope.CanReassign)
                return Forbidden("Solo el responsable o alguien autorizado puede resolver la observación.");
            if (observation.ResolvedAt.HasValue) return Results.NoContent();

            observation.ResolvedAt = clock.UtcNow;
            observation.ResolvedById = ActorId;
            Record(mailId, "ObservationResolved", details: new { observationId });
            return Results.NoContent();
        }, ct);

    public async Task<IResult> Upload(Guid projectId, Guid mailId, IFormFile? file, Guid? uploadId, CancellationToken ct)
    {
        var originalScope = await FindScope(projectId, false, ct);
        var originalMail = originalScope is null ? null :
            await InProject(projectId).AsNoTracking().SingleOrDefaultAsync(item => item.Id == mailId, ct);
        if (originalScope is null || originalMail is null) return Results.NotFound();
        if (!originalScope.Editable) return ProjectEndpointHelpers.ProjectClosed();
        if (!originalScope.CanAddEvidence(originalMail, ActorId)) return Forbidden("No tienes permiso para adjuntar archivos.");
        if (uploadId == Guid.Empty) return Invalid("El identificador de la carga no es válido.");

        if (file is null || file.Length <= 0) return Invalid("Selecciona un archivo con contenido.");
        if (file.Length > attachments.Value.MaxFileSizeBytes) return Invalid("El archivo supera el tamaño máximo permitido.");
        var fileName = Path.GetFileName(file.FileName.Replace('\\', '/'));
        if (!Required(fileName, 260) || fileName.Any(char.IsControl)) return Invalid("El nombre del archivo no es válido.");
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AttachmentFormat.Accepts(file.ContentType, extension)) return Invalid("Este tipo de archivo no está permitido.");

        var fileId = uploadId ?? Guid.NewGuid();
        var storedName = $"{Guid.NewGuid():N}{extension}";
        await using var input = file.OpenReadStream();
        if (!await AttachmentFormat.MatchesAsync(input, extension, ct))
            return Invalid("El contenido del archivo no coincide con su formato.");

        // Keep a durable cleanup job until both storage and the metadata commit succeed.
        var cleanup = new AttachmentCleanup(storedName, clock.UtcNow.AddHours(1));
        db.AttachmentCleanup.Add(cleanup);
        await db.SaveChangesAsync(ct);

        try
        {
            return await Write(projectId, async scope =>
            {
                var mail = await InProject(projectId).AsNoTracking().SingleOrDefaultAsync(item => item.Id == mailId, ct);
                if (mail is null) return Results.NotFound();
                if (!scope.CanAddEvidence(mail, ActorId)) return Forbidden("No tienes permiso para adjuntar archivos.");
                var existing = await db.MailAttachments.AsNoTracking().SingleOrDefaultAsync(item => item.Id == fileId, ct);
                if (existing is not null)
                    return existing.MailId == mailId && existing.UploadedById == ActorId ? Results.Ok(new { id = existing.Id }) :
                        Conflict("El identificador de carga ya está en uso.");

                var locked = await db.AttachmentCleanup.Where(item => item.StoredFileName == storedName && item.DueAt == cleanup.DueAt && item.DueAt > clock.UtcNow)
                    .ExecuteUpdateAsync(update => update.SetProperty(item => item.DueAt, item => item.DueAt), ct);
                if (locked == 0) return Conflict("La carga caducó. Vuelve a intentarlo.");

                await storage.SaveAsync(storedName, input, ct, file.ContentType);
                db.MailAttachments.Add(new()
                {
                    Id = fileId, MailId = mailId, FileName = fileName, StoredFileName = storedName, ContentType = file.ContentType,
                    SizeBytes = file.Length, UploadedById = ActorId, UploadedAt = clock.UtcNow
                });
                db.AttachmentCleanup.Remove(cleanup);
                Record(mailId, "AttachmentAdded", details: new { attachmentId = fileId, fileName });
                return Results.Created($"/api/projects/{projectId}/correspondence/{mailId}/attachments/{fileId}/download", new { id = fileId });
            }, ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            return Results.Problem(title: "No se pudo guardar el archivo. Puedes volver a intentarlo.", statusCode: 500);
        }
    }

    public async Task<IResult> Download(Guid projectId, Guid mailId, Guid attachmentId, CancellationToken ct)
    {
        if (await FindScope(projectId, false, ct) is null) return Results.NotFound();
        var file = await db.MailAttachments.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Id == attachmentId && item.MailId == mailId && db.ProjectMail.Any(mail => mail.Id == item.MailId && mail.ProjectId == projectId), ct);
        if (file is null) return Results.NotFound();

        var stream = await storage.OpenReadAsync(file.StoredFileName, ct);
        return stream is null ? Results.NotFound() : Results.File(stream, file.ContentType, file.FileName, enableRangeProcessing: true);
    }
}
