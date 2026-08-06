namespace Crab.MockCrm.Contracts;

/// <summary>Represents a customer profile returned by the mock CRM.</summary>
public sealed record CustomerDetailsResponse(
    string CustomerId,
    string DisplayName,
    string SegmentCode,
    string MaskedEmail,
    string MaskedPhone,
    string AssignedRmId,
    IReadOnlyList<ProductHoldingResponse> ProductHoldings);
