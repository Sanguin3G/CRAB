using Crab.Api.AI;
using Google.GenAI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crab.Api.Tests;

public sealed class TransientRetryChatClientTests
{
    [Theory]
    [InlineData(503, true)]
    [InlineData(429, true)]
    [InlineData(400, false)]
    public async Task Retries_only_transient_gemini_failures(int statusCode, bool shouldRecover)
    {
        var inner = new FailingOnceChatClient(statusCode >= 500
            ? new ServerError("busy", statusCode, "UNAVAILABLE", null!)
            : new ClientError("rejected", statusCode, "ERROR", null!));
        using var client = new TransientRetryChatClient(inner, NullLogger.Instance, baseDelay: TimeSpan.Zero);

        if (shouldRecover)
        {
            var response = await client.GetResponseAsync("hello");
            Assert.Equal("ok", response.Text);
            Assert.Equal(2, inner.Calls);
        }
        else
        {
            await Assert.ThrowsAsync<ClientError>(() => client.GetResponseAsync("hello"));
            Assert.Equal(1, inner.Calls);
        }
    }

    [Fact]
    public async Task Gives_up_after_the_configured_attempts()
    {
        var inner = new FailingOnceChatClient(new ServerError("busy", 503, "UNAVAILABLE", null!), failures: 5);
        using var client = new TransientRetryChatClient(inner, NullLogger.Instance, maxAttempts: 3, baseDelay: TimeSpan.Zero);

        await Assert.ThrowsAsync<ServerError>(() => client.GetResponseAsync("hello"));
        Assert.Equal(3, inner.Calls);
    }

    private sealed class FailingOnceChatClient(Exception failure, int failures = 1) : IChatClient
    {
        public int Calls { get; private set; }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            ++Calls <= failures
                ? Task.FromException<ChatResponse>(failure)
                : Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")));

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
