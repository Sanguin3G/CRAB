using Crab.Contracts.Reminders;

namespace Crab.Api.Reminders;

public interface IReminderService
{
    Task<ReminderSummary> CreateAsync(
        ReminderCreateCommand command,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReminderSummary>> ListActiveAsync(CancellationToken cancellationToken = default);

    Task<ReminderSummary?> CompleteAsync(Guid reminderId, CancellationToken cancellationToken = default);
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
