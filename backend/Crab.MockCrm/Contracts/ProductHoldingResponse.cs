namespace Crab.MockCrm.Contracts;

/// <summary>Represents a product holding returned by the mock CRM.</summary>
public sealed record ProductHoldingResponse(
    string HoldingId,
    string ProductCode,
    string ProductName,
    string ProductType,
    DateOnly? StartDate,
    DateOnly? MaturityDate,
    string Status);
