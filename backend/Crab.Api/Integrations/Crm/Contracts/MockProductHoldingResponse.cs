namespace Crab.Api.Integrations.Crm.Contracts;

internal sealed record MockProductHoldingResponse(
    string HoldingId,
    string ProductCode,
    string ProductName,
    string ProductType,
    DateOnly? StartDate,
    DateOnly? MaturityDate,
    string Status);
