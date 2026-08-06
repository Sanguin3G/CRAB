namespace Crab.Contracts.Customers;

/// <summary>Represents a customer returned from a CRAB customer search.</summary>
public sealed record CustomerSummary(
    string Id,
    string FullName,
    string Segment,
    string MaskedEmail,
    string MaskedPhone,
    DateOnly? NearestMaturityDate);
