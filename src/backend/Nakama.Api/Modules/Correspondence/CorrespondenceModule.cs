using Microsoft.AspNetCore.Mvc;
using Nakama.Api.Modules.Identity.Authentication;

namespace Nakama.Api.Modules.Correspondence;

internal static class CorrespondenceModule
{
    public static IServiceCollection AddCorrespondenceModule(this IServiceCollection services) =>
        services.AddScoped<CorrespondenceService>().AddScoped<MailReminderDispatcher>().AddHostedService<MailReminderWorker>();

    public static IEndpointRouteBuilder MapCorrespondenceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/projects/{projectId:guid}/correspondence")
            .WithTags("Project Correspondence").RequireAuthorization(Policies.AuthenticatedUser);

        group.MapGet("/context", (Guid projectId, CorrespondenceService service, CancellationToken ct) =>
            service.Context(projectId, ct));
        group.MapGet("/", (Guid projectId, DateTimeOffset? before, Guid? beforeId, CorrespondenceService service, CancellationToken ct) =>
            service.List(projectId, before, beforeId, ct));
        group.MapPost("/", (Guid projectId, RegisterMailRequest request, CorrespondenceService service, CancellationToken ct) =>
            service.Register(projectId, request, ct));
        group.MapPut("/permissions/{userId:guid}", (Guid projectId, Guid userId, UpdateMailPermissionRequest request, CorrespondenceService service, CancellationToken ct) =>
            service.SetPermission(projectId, userId, request, ct));
        group.MapGet("/observations", (Guid projectId, CorrespondenceService service, CancellationToken ct) =>
            service.Observations(projectId, ct));
        group.MapPut("/validation/{kind}", (Guid projectId, string kind, ReviewRuleRequest request, CorrespondenceService service, CancellationToken ct) =>
            service.SetValidationRule(projectId, kind, request, ct));

        var mail = group.MapGroup("/{mailId:guid}");
        mail.MapGet("/", (Guid projectId, Guid mailId, CorrespondenceService service, CancellationToken ct) =>
            service.Detail(projectId, mailId, ct));
        mail.MapPut("/responsible", (Guid projectId, Guid mailId, ReassignMailRequest request, CorrespondenceService service, CancellationToken ct) =>
            service.Reassign(projectId, mailId, request, ct));
        mail.MapPut("/deadline", (Guid projectId, Guid mailId, ChangeMailDeadlineRequest request, CorrespondenceService service, CancellationToken ct) =>
            service.ChangeDeadline(projectId, mailId, request, ct));
        mail.MapPost("/dispatches", (Guid projectId, Guid mailId, RecordMailDispatchRequest request, CorrespondenceService service, CancellationToken ct) =>
            service.RecordDispatch(projectId, mailId, request, ct));
        mail.MapPost("/validation", (Guid projectId, Guid mailId, ReviewActionRequest request, CorrespondenceService service, CancellationToken ct) =>
            service.Review(projectId, mailId, null, request, ct));
        mail.MapPost("/reminders/postpone", (Guid projectId, Guid mailId, PostponeMailReminderRequest request, CorrespondenceService service, CancellationToken ct) =>
            service.PostponeReminder(projectId, mailId, request, ct));
        mail.MapPost("/observations", (Guid projectId, Guid mailId, RegisterMailObservationRequest request, CorrespondenceService service, CancellationToken ct) =>
            service.RegisterObservation(projectId, mailId, request, ct));
        mail.MapPost("/observations/{observationId:guid}/resolve", (Guid projectId, Guid mailId, Guid observationId, CorrespondenceService service, CancellationToken ct) =>
            service.ResolveObservation(projectId, mailId, observationId, ct));
        mail.MapPost("/observations/{observationId:guid}/validation", (Guid projectId, Guid mailId, Guid observationId, ReviewActionRequest request, CorrespondenceService service, CancellationToken ct) =>
            service.Review(projectId, mailId, observationId, request, ct));
        mail.MapPost("/attachments", (Guid projectId, Guid mailId, IFormFile? file, [FromForm] Guid? uploadId, CorrespondenceService service, CancellationToken ct) =>
            service.Upload(projectId, mailId, file, uploadId, ct)).DisableAntiforgery();
        mail.MapGet("/attachments/{attachmentId:guid}/download", (Guid projectId, Guid mailId, Guid attachmentId, CorrespondenceService service, CancellationToken ct) =>
            service.Download(projectId, mailId, attachmentId, ct));
        return app;
    }
}
