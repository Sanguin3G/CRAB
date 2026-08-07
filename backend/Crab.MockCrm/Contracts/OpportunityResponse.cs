namespace Crab.MockCrm.Contracts;

/// <summary>Represents a synthetic opportunity returned by the mock CRM.</summary>
public sealed record OpportunityResponse(
    string OpportunityId,
    string Title,
    string ProductType,
    string Stage,
    decimal? EstimatedValue,
    string CurrencyCode,
    DateOnly? ExpectedCloseDate,
    string NextStep);
