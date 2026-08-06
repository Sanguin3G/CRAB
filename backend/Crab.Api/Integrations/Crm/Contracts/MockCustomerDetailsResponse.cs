namespace Crab.Api.Integrations.Crm.Contracts;

internal sealed record MockCustomerDetailsResponse(
    string CustomerId,
    string DisplayName,
    string SegmentCode,
    string MaskedEmail,
    string MaskedPhone,
    string AssignedRmId,
    IReadOnlyList<MockProductHoldingResponse> ProductHoldings);
