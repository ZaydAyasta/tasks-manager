namespace Nakama.Api.Modules.Correspondence;

internal sealed class ProjectMail
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid ProjectId { get; init; }
    public required string Subject { get; init; }
    public required string SenderName { get; init; }
    public string? SenderEmail { get; init; }
    public string? ExternalReference { get; init; }
    public required string Summary { get; set; }
    public required string Area { get; init; }
    public required DateTimeOffset ReceivedAt { get; init; }
    public required Guid RegisteredById { get; init; }
    public required DateTimeOffset RegisteredAt { get; init; }
    public required Guid ResponsibleId { get; set; }
    public DateOnly? DueDate { get; set; }
    public TimeOnly? DueTime { get; set; }
    public DateTimeOffset? DeadlineUtc { get; set; }
    public DateTimeOffset? RespondedAt { get; set; }
    public int Version { get; set; } = 1;

    public string ResponseStatus(DateTimeOffset now) => RespondedAt.HasValue ? "Responded"
        : DeadlineUtc is null ? "NotRequired" : now >= DeadlineUtc ? "Overdue" : "Pending";
}

internal sealed class MailPermission
{
    public required Guid ProjectMemberId { get; init; }
    public bool CanRegister { get; set; }
    public bool CanReassign { get; set; }
}

internal sealed class MailAttachment
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid MailId { get; init; }
    public required string FileName { get; init; }
    public required string StoredFileName { get; init; }
    public required string ContentType { get; init; }
    public required long SizeBytes { get; init; }
    public required Guid UploadedById { get; init; }
    public required DateTimeOffset UploadedAt { get; init; }
}

internal sealed class MailObservation
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid MailId { get; init; }
    public required string Description { get; set; }
    public required Guid ResponsibleId { get; init; }
    public required DateOnly DueDate { get; init; }
    public TimeOnly? DueTime { get; init; }
    public required DateTimeOffset DeadlineUtc { get; init; }
    public Guid? AttachmentId { get; init; }
    public Guid? TaskId { get; init; }
    public required Guid RegisteredById { get; init; }
    public required DateTimeOffset RegisteredAt { get; init; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public Guid? ResolvedById { get; set; }
    public int Version { get; set; } = 1;

    public string Status(DateTimeOffset now) => ResolvedAt.HasValue ? "Resolved" : now >= DeadlineUtc ? "Overdue" : "Pending";
}

internal sealed class MailDispatch
{
    public required Guid MailId { get; init; }
    public required string Kind { get; init; }
    public required string Recipient { get; init; }
    public required string Summary { get; init; }
    public required DateTimeOffset SentAt { get; init; }
    public string? EvidenceReference { get; init; }
    public Guid? EvidenceAttachmentId { get; init; }
    public required Guid RegisteredById { get; init; }
    public required DateTimeOffset RegisteredAt { get; init; }
}

internal sealed class MailHistory
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid MailId { get; init; }
    public required string Event { get; init; }
    public required Guid ActorId { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public string? Reason { get; init; }
    public string? Details { get; init; }
}

internal static class BusinessDeadline
{
    public static DateTimeOffset? InUtc(DateOnly date, TimeOnly? time)
    {
        try
        {
            // At midnight of the following business day, a date-only deadline is overdue.
            var local = time.HasValue ? date.ToDateTime(time.Value) : date.AddDays(1).ToDateTime(TimeOnly.MinValue);
            return new DateTimeOffset(local, TimeSpan.FromHours(-5)).ToUniversalTime();
        }
        catch (ArgumentOutOfRangeException) { return null; }
    }
}

internal enum MailRecordKind { Mail, Observation }
internal enum MailReviewAction { Approve, RequestChanges, Correct, Reopen }
internal enum MailReminderKind { Advance, Expiry, LeadExpiry, FollowUp }

internal sealed class MailReviewRule
{
    public required Guid ProjectId { get; init; }
    public required MailRecordKind Kind { get; init; }
    public bool Required { get; set; }
    public Guid? ValidatorMemberId { get; set; }
    public Guid? BackupMemberId { get; set; }
}

internal sealed class MailReview
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid MailId { get; init; }
    public Guid? ObservationId { get; init; }
    public required int Revision { get; init; }
    public required Guid ActorId { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required MailReviewAction Action { get; init; }
    public string? Reason { get; init; }
    public string? PreviousText { get; init; }
}

internal sealed class MailReminder
{
    public required Guid MailId { get; init; }
    public required MailReminderKind Kind { get; init; }
    public Guid? RecipientId { get; set; }
    public DateTimeOffset DueAt { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public bool Postponed { get; set; }
}
