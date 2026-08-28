namespace Crab.Api.AI;

public interface ICrmMcpClient
{
    Task<IReadOnlySet<string>> GetToolNamesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlySet<string>> ProbeToolNamesAsync(CancellationToken cancellationToken = default);

    Task<string> CallToolAsync(
        string toolName,
        IReadOnlyDictionary<string, object?> arguments,
        CancellationToken cancellationToken = default);

    Task<string> CallToolAsync(
        string toolName,
        IReadOnlyDictionary<string, object?> arguments,
        string? bearerToken,
        CancellationToken cancellationToken = default) =>
        CallToolAsync(toolName, arguments, cancellationToken);
}
