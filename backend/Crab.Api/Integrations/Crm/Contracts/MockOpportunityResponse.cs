namespace Crab.Api.Integrations.Crm.Contracts;

internal sealed record MockOpportunityResponse(
    string OpportunityId,
    string Title,
    string ProductType,
    string Stage,
    decimal? EstimatedValue,
    string CurrencyCode,
    DateOnly? ExpectedCloseDate,
    string NextStep);
