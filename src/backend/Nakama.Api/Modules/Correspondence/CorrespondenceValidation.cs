using Microsoft.EntityFrameworkCore;
using Nakama.Api.Modules.Identity.Domain;
using Nakama.Api.Modules.Notifications.Domain;
using Nakama.Api.Modules.Projects.Features;

namespace Nakama.Api.Modules.Correspondence;

internal sealed record ReviewRuleRequest(bool Required, Guid? ValidatorId, Guid? BackupId);
internal sealed record ReviewActionRequest(string? Action, int Version, string? Reason, string? Text);

internal sealed partial class CorrespondenceService
{
    private sealed record ReviewCandidate(Guid MemberId, Guid Id, string FullName);
    private sealed record ReviewEntry(Guid? ObservationId, string Action, DateTimeOffset CreatedAt, MailPerson Actor, string? Reason, string? PreviousText);
    private sealed record ReviewView(string Status, int Version, MailPerson? Reviewer, bool NeedsReviewer, bool CanReview, bool CanCorrect,
        IReadOnlyList<ReviewEntry> History);

    private IQueryable<ReviewCandidate> ReviewCandidates(Guid projectId) =>
        from member in db.ProjectMembers.AsNoTracking()
        join user in db.Users.AsNoTracking() on member.UserId equals user.Id
        where member.ProjectId == projectId && user.IsActive && !user.MustChangePassword && user.Areas.Contains(UserAreas.DocumentControl)
        orderby user.FullName, user.Id
        select new ReviewCandidate(member.Id, user.Id, user.FullName);

    private async Task<object> ValidationSettings(Guid projectId, CancellationToken ct)
    {
        var rules = await db.MailReviewRules.AsNoTracking().Where(rule => rule.ProjectId == projectId).ToDictionaryAsync(rule => rule.Kind, ct);
        var candidates = await ReviewCandidates(projectId).ToListAsync(ct);
        return new
        {
            candidates = candidates.Select(candidate => new MailPerson(candidate.Id, candidate.FullName)),
            rules = Enum.GetValues<MailRecordKind>().Select(kind =>
            {
                var rule = rules.GetValueOrDefault(kind);
                return new
                {
                    kind = kind.ToString(), required = rule?.Required ?? false,
                    validatorId = candidates.Find(item => item.MemberId == rule?.ValidatorMemberId)?.Id,
                    backupId = candidates.Find(item => item.MemberId == rule?.BackupMemberId)?.Id
                };
            })
        };
    }

    public Task<IResult> SetValidationRule(Guid projectId, string kind, ReviewRuleRequest request, CancellationToken ct) =>
        Write(projectId, async scope =>
        {
            if (!scope.CanConfigure) return Forbidden("Solo jefatura o administración puede configurar la validación.");
            if (!Enum.TryParse<MailRecordKind>(kind, out var recordKind) || !Enum.IsDefined(recordKind) || recordKind.ToString() != kind)
                return Invalid("Selecciona Correo u Observación.");
            if (request.ValidatorId.HasValue && request.ValidatorId == request.BackupId)
                return Invalid("El validador titular y el sustituto deben ser personas distintas.");

            var candidates = await ReviewCandidates(projectId).ToListAsync(ct);
            var validator = candidates.Find(person => person.Id == request.ValidatorId);
            var backup = candidates.Find(person => person.Id == request.BackupId);
            if ((request.ValidatorId.HasValue && validator is null) || (request.BackupId.HasValue && backup is null))
                return Invalid("Designa a miembros activos de Control Documentario del proyecto.");

            var rule = await db.MailReviewRules.FindAsync([projectId, recordKind], ct);
            if (rule is null)
            {
                rule = new() { ProjectId = projectId, Kind = recordKind };
                db.MailReviewRules.Add(rule);
            }
            rule.Required = request.Required;
            rule.ValidatorMemberId = validator?.MemberId;
            rule.BackupMemberId = backup?.MemberId;
            return Results.NoContent();
        }, ct);

    private static ReviewCandidate[] Reviewers(MailReviewRule? rule, IReadOnlyList<ReviewCandidate> candidates, Guid authorId) =>
        [.. candidates.Where(person => person.Id != authorId &&
            (person.MemberId == rule?.ValidatorMemberId || person.MemberId == rule?.BackupMemberId))
            .OrderByDescending(person => person.MemberId == rule?.ValidatorMemberId)];

    private static string ReviewStatus(bool required, string? latest) => (required, latest) switch
    {
        (false, _) => "NotRequired",
        (_, nameof(MailReviewAction.Approve)) => "Validated",
        (_, nameof(MailReviewAction.RequestChanges)) => "ChangesRequested",
        _ => "Pending"
    };

    private ReviewView RenderReview(Scope scope, MailReviewRule? rule, IReadOnlyList<ReviewCandidate> candidates,
        Guid authorId, Guid responsibleId, int version, IReadOnlyList<ReviewEntry> history)
    {
        var status = ReviewStatus(rule?.Required == true, history.FirstOrDefault()?.Action);
        var reviewers = Reviewers(rule, candidates, authorId);
        var reviewer = reviewers.FirstOrDefault();
        return new(status, version, reviewer is null ? null : new(reviewer.Id, reviewer.FullName),
            status is ("Pending" or "ChangesRequested") && reviewer is null,
            scope.Editable && status == "Pending" && reviewers.Any(person => person.Id == ActorId),
            scope.Editable && status is ("ChangesRequested" or "Validated") &&
                (ActorId == authorId || ActorId == responsibleId || scope.CanReassign), history);
    }

    private async Task<ReviewView> MailReviewView(Scope scope, ProjectMail mail, CancellationToken ct)
    {
        var rule = await db.MailReviewRules.AsNoTracking().SingleOrDefaultAsync(
            rule => rule.ProjectId == mail.ProjectId && rule.Kind == MailRecordKind.Mail, ct);
        var candidates = rule?.Required == true ? await ReviewCandidates(mail.ProjectId).ToListAsync(ct) : [];
        var history = await ReviewHistory(db.MailReviews.Where(entry => entry.MailId == mail.Id && entry.ObservationId == null), ct);
        return RenderReview(scope, rule, candidates, mail.RegisteredById, mail.ResponsibleId, mail.Version, history);
    }

    private Task<List<ReviewEntry>> ReviewHistory(IQueryable<MailReview> query, CancellationToken ct) =>
        (from entry in query.AsNoTracking()
         join actor in db.Users.AsNoTracking() on entry.ActorId equals actor.Id
         orderby entry.Revision descending
         select new ReviewEntry(entry.ObservationId, entry.Action.ToString(), entry.CreatedAt,
             new(actor.Id, actor.FullName), entry.Reason, entry.PreviousText)).ToListAsync(ct);

    public Task<IResult> Review(Guid projectId, Guid mailId, Guid? observationId, ReviewActionRequest request, CancellationToken ct) =>
        Write(projectId, async scope =>
        {
            var mail = await InProject(projectId).SingleOrDefaultAsync(item => item.Id == mailId, ct);
            if (mail is null) return Results.NotFound();
            var observation = observationId is Guid originId ? await db.MailObservations.SingleOrDefaultAsync(
                item => item.MailId == mailId && item.Id == originId, ct) : null;
            if (observationId.HasValue && observation is null) return Results.NotFound();

            var kind = observation is null ? MailRecordKind.Mail : MailRecordKind.Observation;
            var rule = await db.MailReviewRules.AsNoTracking().SingleOrDefaultAsync(item => item.ProjectId == projectId && item.Kind == kind, ct);
            if (rule?.Required != true) return Conflict("Este tipo de registro no requiere validación en el proyecto.");

            var author = observation?.RegisteredById ?? mail.RegisteredById;
            var responsible = observation?.ResponsibleId ?? mail.ResponsibleId;
            var version = observation?.Version ?? mail.Version;
            if (version != request.Version) return Conflict("El registro cambió. Vuelve a abrirlo.");
            var last = await LastReview(mailId, observationId, ct);
            var status = ReviewStatus(true, last?.ToString());
            var previous = observation?.Description ?? mail.Summary;
            MailReviewAction action;
            if (request.Action is "Approve" or "RequestChanges")
            {
                if (ActorId == author) return Forbidden("Otra persona debe validar este registro.");
                var candidates = await ReviewCandidates(projectId).ToListAsync(ct);
                if (Reviewers(rule, candidates, author).All(person => person.Id != ActorId))
                    return Forbidden("Solo Control Documentario designado para este tipo de registro puede revisarlo.");
                var reviewer = await ProjectEndpointHelpers.FindUserForAssignmentAsync(db, ActorId, ct);
                if (reviewer is not { IsActive: true, MustChangePassword: false } || !reviewer.Areas.Contains(UserAreas.DocumentControl))
                    return Forbidden("La cuenta ya no está habilitada para validar.");
                if (status != "Pending") return Conflict("El registro ya fue revisado en esta ronda.");
                action = request.Action == "Approve" ? MailReviewAction.Approve : MailReviewAction.RequestChanges;
                if (action == MailReviewAction.RequestChanges && !Required(request.Reason, 500))
                    return Invalid("Describe qué debe corregirse.");
                if (!Optional(request.Reason, 500)) return Invalid("El motivo admite hasta 500 caracteres.");
            }
            else if (request.Action == "Correct")
            {
                if (ActorId != author && ActorId != responsible && !scope.CanReassign)
                    return Forbidden("No tienes permiso para corregir este registro.");
                if (status is not ("Validated" or "ChangesRequested")) return Conflict("La corrección solo procede después de una revisión.");
                if (!Required(request.Text, 4000) || !Required(request.Reason, 500))
                    return Invalid("Completa el texto y explica qué corregiste.");
                var text = request.Text!.Trim();
                if (observation is null) mail.Summary = text;
                else observation.Description = text;
                action = MailReviewAction.Correct;
            }
            else return Invalid("Selecciona una acción de validación válida.");

            if (observation is null) mail.Version++;
            else observation.Version++;
            AddReview(mailId, observationId, version + 1, action, request.Reason,
                action == MailReviewAction.Correct ? previous : null);

            if (action == MailReviewAction.RequestChanges)
                await notifications.WriteAsync([author, responsible], ActorId, NotificationType.MailChangesRequested,
                    projectId, null, new { mailId, mailSubject = mail.Subject, observationId }, ct);
            return Results.NoContent();
        }, ct);

    private Task<MailReviewAction?> LastReview(Guid mailId, Guid? observationId, CancellationToken ct) =>
        db.MailReviews.Where(entry => entry.MailId == mailId && entry.ObservationId == observationId)
            .OrderByDescending(entry => entry.Revision).Select(entry => (MailReviewAction?)entry.Action).FirstOrDefaultAsync(ct);

    private async Task ReopenApprovedMail(ProjectMail mail, string? reason, CancellationToken ct)
    {
        if (await LastReview(mail.Id, null, ct) == MailReviewAction.Approve)
            AddReview(mail.Id, null, mail.Version, MailReviewAction.Reopen, reason);
    }

    private void AddReview(Guid mailId, Guid? observationId, int revision, MailReviewAction action, string? reason, string? previous = null) =>
        db.MailReviews.Add(new()
        {
            MailId = mailId, ObservationId = observationId, Revision = revision, Action = action,
            ActorId = ActorId, CreatedAt = clock.UtcNow, Reason = Clean(reason), PreviousText = previous
        });
}
