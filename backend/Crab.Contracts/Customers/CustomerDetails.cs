using Crab.Contracts.Sources;

namespace Crab.Contracts.Customers;

/// <summary>Represents the customer profile and product holdings returned by CRAB.</summary>
public sealed record CustomerDetails(
    string Id,
    string FullName,
    string Segment,
    string MaskedEmail,
    string MaskedPhone,
    string AssignedRmId,
    IReadOnlyList<ProductHoldingDetails> ProductHoldings,
    IReadOnlyList<SourceReference> Sources);
