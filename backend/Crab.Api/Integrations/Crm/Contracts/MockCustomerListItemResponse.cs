namespace Crab.Api.Integrations.Crm.Contracts;

internal sealed record MockCustomerListItemResponse(
    string CustomerId,
    string DisplayName,
    string SegmentCode,
    string MaskedEmail,
    string MaskedPhone,
    DateOnly? NearestMaturityDate);
