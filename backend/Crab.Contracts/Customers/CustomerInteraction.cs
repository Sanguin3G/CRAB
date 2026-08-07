namespace Crab.Contracts.Customers;

/// <summary>Represents a synthetic customer interaction returned by CRAB.</summary>
public sealed record CustomerInteraction(
    string Id,
    DateTimeOffset OccurredAt,
    string Channel,
    string Subject,
    string Summary,
    string Outcome);
