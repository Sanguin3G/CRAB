namespace Crab.Contracts.Crm;

/// <summary>Describes the safe, current state of the assistant CRM MCP capability boundary.</summary>
public sealed record CrmMcpStatus(
    string DisplayName,
    bool Configured,
    bool Available,
    int DiscoveredToolCount,
    int RequiredToolCount);
