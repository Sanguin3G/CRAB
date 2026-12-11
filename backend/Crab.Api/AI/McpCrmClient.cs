using System.Collections.Concurrent;
using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Crab.Api.AI;

public sealed class McpCrmClient(
    IOptions<McpCrmOptions> options,
    ILoggerFactory loggerFactory) : ICrmMcpClient, IAsyncDisposable
{
    // One connection per bearer token (the MCP server authorizes by token). Tokens expire,
    // so keep only the most recent few instead of growing with every sign-in.
    private const int MaxCachedConnections = 16;

    private readonly McpCrmOptions options = options.Value;
    private readonly SemaphoreSlim connectionGate = new(1, 1);
    private readonly ConcurrentDictionary<string, McpConnection> connections = new(StringComparer.Ordinal);
    private readonly Queue<string> connectionOrder = new();

    public async Task<IReadOnlySet<string>> GetToolNamesAsync(CancellationToken cancellationToken = default)
    {
        var activeConnection = await GetConnectionAsync(null, cancellationToken);
        return activeConnection.Tools.Keys.ToHashSet(StringComparer.Ordinal);
    }

    public async Task<IReadOnlySet<string>> ProbeToolNamesAsync(CancellationToken cancellationToken = default)
    {
        var activeConnection = await GetConnectionAsync(null, cancellationToken);

        try
        {
            var tools = await activeConnection.Client.ListToolsAsync(cancellationToken: cancellationToken);
            return tools.Select(tool => tool.Name).ToHashSet(StringComparer.Ordinal);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new McpCrmException("The CRM MCP server could not be reached for a health probe.", exception);
        }
    }

    public async Task<string> CallToolAsync(
        string toolName,
        IReadOnlyDictionary<string, object?> arguments,
        string? bearerToken,
        CancellationToken cancellationToken = default)
    {
        var activeConnection = await GetConnectionAsync(bearerToken, cancellationToken);
        if (!activeConnection.Tools.TryGetValue(toolName, out var tool))
        {
            throw new McpCrmException($"The CRM MCP server does not expose required tool '{toolName}'.");
        }

        CallToolResult result;
        try
        {
            result = await tool.CallAsync(arguments, cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new McpCrmException("The CRM MCP server could not complete the requested tool call.", exception);
        }

        if (result.IsError == true)
        {
            throw new McpCrmException("The CRM MCP server reported a tool failure.");
        }

        var text = string.Concat(result.Content.OfType<TextContentBlock>().Select(content => content.Text));
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new McpCrmException("The CRM MCP server returned no usable tool content.");
        }

        return text;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var activeConnection in connections.Values) await activeConnection.DisposeAsync();

        connectionGate.Dispose();
    }

    private async Task<McpConnection> GetConnectionAsync(string? bearerToken, CancellationToken cancellationToken)
    {
        var cacheKey = bearerToken ?? string.Empty;
        if (connections.TryGetValue(cacheKey, out var cached)) return cached;

        if (!options.Enabled || !McpCrmOptions.HasValidEndpoint(options.Endpoint))
        {
            throw new McpCrmException("CRM MCP integration is unavailable because McpCrm is not configured.");
        }

        await connectionGate.WaitAsync(cancellationToken);
        try
        {
            if (connections.TryGetValue(cacheKey, out cached)) return cached;

            var transport = new HttpClientTransport(
                new HttpClientTransportOptions
                {
                    Endpoint = new Uri(options.Endpoint!),
                    ConnectionTimeout = TimeSpan.FromSeconds(options.TimeoutSeconds),
                    AdditionalHeaders = string.IsNullOrWhiteSpace(bearerToken)
                        ? new Dictionary<string, string>()
                        : new Dictionary<string, string> { ["Authorization"] = $"Bearer {bearerToken}" }
                },
                loggerFactory);

            try
            {
                var client = await McpClient.CreateAsync(
                    transport,
                    loggerFactory: loggerFactory,
                    cancellationToken: cancellationToken);
                var tools = await client.ListToolsAsync(cancellationToken: cancellationToken);
                var connection = new McpConnection(
                    client,
                    transport,
                    tools.ToDictionary(tool => tool.Name, StringComparer.Ordinal));
                if (connections.Count >= MaxCachedConnections && connectionOrder.TryDequeue(out var oldestKey) &&
                    connections.TryRemove(oldestKey, out var oldest))
                {
                    await oldest.DisposeAsync();
                }

                connections[cacheKey] = connection;
                connectionOrder.Enqueue(cacheKey);
                return connection;
            }
            catch
            {
                await transport.DisposeAsync();
                throw;
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (McpCrmException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new McpCrmException("The CRM MCP server could not be reached.", exception);
        }
        finally
        {
            connectionGate.Release();
        }
    }

    private sealed class McpConnection(
        McpClient client,
        HttpClientTransport transport,
        IReadOnlyDictionary<string, McpClientTool> tools) : IAsyncDisposable
    {
        public McpClient Client { get; } = client;

        public IReadOnlyDictionary<string, McpClientTool> Tools { get; } = tools;

        public async ValueTask DisposeAsync()
        {
            await Client.DisposeAsync();
            await transport.DisposeAsync();
        }
    }
}

public sealed class McpCrmException(string message, Exception? innerException = null)
    : Exception(message, innerException);
