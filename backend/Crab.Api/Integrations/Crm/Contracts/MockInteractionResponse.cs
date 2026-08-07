namespace Crab.Api.Integrations.Crm.Contracts;

internal sealed record MockInteractionResponse(
    string InteractionId,
    DateTimeOffset OccurredAt,
    string Channel,
    string Subject,
    string Summary,
    string Outcome);
