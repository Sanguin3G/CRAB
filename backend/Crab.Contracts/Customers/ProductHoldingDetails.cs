namespace Crab.Contracts.Customers;

/// <summary>Represents one product holding in a customer's profile.</summary>
public sealed record ProductHoldingDetails(
    string Id,
    string ProductCode,
    string ProductName,
    string ProductType,
    DateOnly? StartDate,
    DateOnly? MaturityDate,
    string Status);
