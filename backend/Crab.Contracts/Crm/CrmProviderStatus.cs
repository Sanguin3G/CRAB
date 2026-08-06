namespace Crab.Contracts.Crm;

/// <summary>Describes the active CRM provider and its safe availability state.</summary>
public sealed record CrmProviderStatus(
    string Provider,
    string DisplayName,
    bool UsesSyntheticData,
    bool Available);
