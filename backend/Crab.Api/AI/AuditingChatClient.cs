using System.Runtime.CompilerServices;
using System.Diagnostics;
using Crab.Api.Configuration;
using Microsoft.Extensions.AI;

namespace Crab.Api.AI;

public sealed class AuditingChatClient(
    IChatClient inner,
    AiOptions aiOptions,
    IAiAuditStore auditStore,
    ILogger<AuditingChatClient> logger) : IChatClient
{
    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var conversationId = ParseConversationId(options);
        var modelId = options?.ModelId;

        try
        {
            var response = await inner.GetResponseAsync(messages, options, cancellationToken);
            await RecordAsync(conversationId, modelId, stopwatch, success: true, errorType: null, cancellationToken);
            return response;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await RecordAsync(conversationId, modelId, stopwatch, success: false, exception.GetType().Name, cancellationToken);
            throw;
        }
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var conversationId = ParseConversationId(options);
        var modelId = options?.ModelId;

        var updates = new List<ChatResponseUpdate>();

        try
        {
            await foreach (var update in inner.GetStreamingResponseAsync(messages, options, cancellationToken))
            {
                updates.Add(update);
            }

            await RecordAsync(conversationId, modelId, stopwatch, success: true, errorType: null, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await RecordAsync(conversationId, modelId, stopwatch, success: false, exception.GetType().Name, cancellationToken);
            throw;
        }

        foreach (var update in updates)
        {
            yield return update;
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        inner.GetService(serviceType, serviceKey);

    public void Dispose() => inner.Dispose();

    private async Task RecordAsync(
        Guid conversationId,
        string? modelId,
        Stopwatch stopwatch,
        bool success,
        string? errorType,
        CancellationToken cancellationToken)
    {
        stopwatch.Stop();

        await auditStore.RecordAsync(
            new AiAuditEvent(
                conversationId,
                "llm",
                DateTimeOffset.UtcNow,
                aiOptions.Provider,
                aiOptions.ResolveProfile(modelId)?.ToString(),
                modelId,
                DurationMs: stopwatch.ElapsedMilliseconds,
                Success: success,
                ErrorType: errorType),
            cancellationToken);

        logger.LogInformation(
            "LLM call audited. ConversationId={ConversationId}, ModelId={ModelId}, Success={Success}, DurationMs={DurationMs}",
            conversationId,
            modelId,
            success,
            stopwatch.ElapsedMilliseconds);
    }

    private static Guid ParseConversationId(ChatOptions? options)
    {
        var value = options?.AdditionalProperties is { } properties &&
                    properties.TryGetValue("crab.conversation-id", out var conversationIdValue)
            ? conversationIdValue?.ToString()
            : null;

        return Guid.TryParse(value, out var conversationId) ? conversationId : Guid.Empty;
    }
}
