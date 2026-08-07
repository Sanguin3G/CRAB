namespace Crab.Contracts.Customers;

/// <summary>Represents a synthetic sales opportunity returned by CRAB.</summary>
public sealed record CustomerOpportunity(
    string Id,
    string Title,
    string ProductType,
    string Stage,
    decimal? EstimatedValue,
    string CurrencyCode,
    DateOnly? ExpectedCloseDate,
    string NextStep);
