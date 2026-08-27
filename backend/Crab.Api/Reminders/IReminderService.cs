using Crab.Contracts.Reminders;

namespace Crab.Api.Reminders;

public interface IReminderService
{
    Task<ReminderSummary> CreateAsync(
        ReminderCreateCommand command,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReminderSummary>> ListActiveAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReminderSummary>> ListAsync(CancellationToken cancellationToken = default);

    Task<ReminderSummary?> CompleteAsync(Guid reminderId, CancellationToken cancellationToken = default);

    Task<ReminderSummary?> ReopenAsync(Guid reminderId, CancellationToken cancellationToken = default);

    Task<ReminderSummary?> UpdateAsync(
        Guid reminderId,
        ReminderUpdateCommand command,
        CancellationToken cancellationToken = default);
}

public sealed record ReminderCreateCommand(
    Guid ConversationId,
    Guid ArtifactId,
    string? CustomerId,
    string? OpportunityId,
    string? CampaignId,
    string Title,
    DateTimeOffset DueAtUtc,
    string? Note);

public sealed record ReminderUpdateCommand(
    string Title,
    DateTimeOffset DueAtUtc,
    string? Note);
