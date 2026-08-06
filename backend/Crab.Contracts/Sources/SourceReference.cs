namespace Crab.Contracts.Sources;

/// <summary>Identifies the logical source used to retrieve a CRM record.</summary>
public sealed record SourceReference(
    string System,
    string Endpoint,
    string RecordId,
    DateTimeOffset RetrievedAt);
