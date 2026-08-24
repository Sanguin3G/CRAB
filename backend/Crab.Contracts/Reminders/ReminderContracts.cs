using System.ComponentModel.DataAnnotations;

namespace Crab.Contracts.Reminders;

public sealed class CreateReminderRequest
{
    public Guid ConversationId { get; init; }

    public Guid ArtifactId { get; init; }

    [Required]
    [MaxLength(300)]
    public string Title { get; init; } = string.Empty;

    public DateTimeOffset DueAtUtc { get; init; }

    [MaxLength(2000)]
    public string? Note { get; init; }
}

public enum ReminderStatus
{
    Active,
    Completed
}

public sealed record ReminderSummary(
    Guid Id,
    string OwnerId,
    string? CustomerId,
    string? OpportunityId,
    string? CampaignId,
    string Title,
    string? Note,
    DateTimeOffset DueAtUtc,
    ReminderStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc);
