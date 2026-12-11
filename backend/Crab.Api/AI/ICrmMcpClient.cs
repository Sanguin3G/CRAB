namespace Crab.Api.AI;

public interface ICrmMcpClient
{
    Task<IReadOnlySet<string>> GetToolNamesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlySet<string>> ProbeToolNamesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Calls a CRM tool as the signed-in user. The MCP server authorizes every call by the
    /// caller's bearer token, so there is deliberately no overload without one.
    /// </summary>
    Task<string> CallToolAsync(
        string toolName,
        IReadOnlyDictionary<string, object?> arguments,
        string? bearerToken,
        CancellationToken cancellationToken = default);
}
