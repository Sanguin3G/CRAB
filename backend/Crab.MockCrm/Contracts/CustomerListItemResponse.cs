namespace Crab.MockCrm.Contracts;

/// <summary>Represents a customer returned by the mock CRM search endpoint.</summary>
public sealed record CustomerListItemResponse(
    string CustomerId,
    string DisplayName,
    string SegmentCode,
    string MaskedEmail,
    string MaskedPhone,
    DateOnly? NearestMaturityDate);
