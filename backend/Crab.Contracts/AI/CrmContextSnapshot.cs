namespace Crab.Contracts.AI;

/// <summary>A current display projection of server-owned conversation references.</summary>
public sealed record CrmContextSnapshot(
    CrmContextReference? Customer,
    CrmContextReference? Opportunity,
    CrmContextReference? Campaign);

public sealed record CrmContextReference(
    string Id,
    string? DisplayName,
    string? Detail = null);
