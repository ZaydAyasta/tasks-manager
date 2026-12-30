namespace Nakama.Api.Modules.Correspondence;

internal sealed record RegisterMailRequest(Guid? Id, DateTimeOffset? ReceivedAt, string? SenderName, string? SenderEmail,
    string? Subject, string? Summary, string? Area, string? ExternalReference, Guid? ResponsibleId, bool? RequiresResponse,
    DateOnly? DueDate, TimeOnly? DueTime);
internal sealed record ReassignMailRequest(Guid? ResponsibleId, string? Reason, int? Version);
internal sealed record ChangeMailDeadlineRequest(DateOnly? DueDate, TimeOnly? DueTime, string? Reason, int? Version);
internal sealed record RecordMailDispatchRequest(string? Kind, string? Recipient, DateTimeOffset? SentAt, string? Summary,
    string? EvidenceReference, Guid? EvidenceAttachmentId, int? Version);
internal sealed record RegisterMailObservationRequest(string? Description, Guid? ResponsibleId, DateOnly? DueDate,
    TimeOnly? DueTime, Guid? AttachmentId, Guid? TaskId);
internal sealed record UpdateMailPermissionRequest(bool? CanRegister, bool? CanReassign);
internal sealed record MailPerson(Guid Id, string FullName);
internal sealed record MailCandidate(Guid Id, string FullName, bool IsOwner, bool CanRegister, bool CanReassign);
