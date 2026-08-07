namespace Crab.MockCrm.Contracts;

/// <summary>Represents a synthetic interaction returned by the mock CRM.</summary>
public sealed record InteractionResponse(
    string InteractionId,
    DateTimeOffset OccurredAt,
    string Channel,
    string Subject,
    string Summary,
    string Outcome);
