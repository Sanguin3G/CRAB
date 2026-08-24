using Crab.Api.Configuration;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Crab.Api.AI;

public sealed class McpCrmClient(
    IOptions<McpCrmOptions> options,
    ILoggerFactory loggerFactory) : ICrmMcpClient, IAsyncDisposable
{
    private readonly McpCrmOptions options = options.Value;
    private readonly SemaphoreSlim connectionGate = new(1, 1);
    private McpConnection? connection;

    public async Task<IReadOnlySet<string>> GetToolNamesAsync(CancellationToken cancellationToken = default)
    {
        var activeConnection = await GetConnectionAsync(cancellationToken);
        return activeConnection.Tools.Keys.ToHashSet(StringComparer.Ordinal);
    }

    public async Task<IReadOnlySet<string>> ProbeToolNamesAsync(CancellationToken cancellationToken = default)
    {
        var activeConnection = await GetConnectionAsync(cancellationToken);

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
        CancellationToken cancellationToken = default)
    {
        var activeConnection = await GetConnectionAsync(cancellationToken);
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
        if (connection is not null)
        {
            await connection.DisposeAsync();
        }

        connectionGate.Dispose();
    }

    private async Task<McpConnection> GetConnectionAsync(CancellationToken cancellationToken)
    {
        if (connection is not null)
        {
            return connection;
        }

        if (!options.Enabled || !McpCrmOptions.HasValidEndpoint(options.Endpoint))
        {
            throw new McpCrmException("CRM MCP integration is unavailable because McpCrm is not configured.");
        }

        await connectionGate.WaitAsync(cancellationToken);
        try
        {
            if (connection is not null)
            {
                return connection;
            }

            var transport = new HttpClientTransport(
                new HttpClientTransportOptions
                {
                    Endpoint = new Uri(options.Endpoint!),
                    ConnectionTimeout = TimeSpan.FromSeconds(options.TimeoutSeconds)
                },
                loggerFactory);

            try
            {
                var client = await McpClient.CreateAsync(
                    transport,
                    loggerFactory: loggerFactory,
                    cancellationToken: cancellationToken);
                var tools = await client.ListToolsAsync(cancellationToken: cancellationToken);
                connection = new McpConnection(
                    client,
                    transport,
                    tools.ToDictionary(tool => tool.Name, StringComparer.Ordinal));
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
