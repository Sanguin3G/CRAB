using Google.GenAI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Crab.Api.Configuration;
using Crab.Integration.Configuration;

namespace Crab.Api.AI;

public sealed class GeminiChatClientFactory(
    IOptions<AiOptions> options,
    IAiAuditStore auditStore,
    ILogger<GeminiChatClientFactory> logger,
    ILogger<AuditingChatClient> auditLogger) : IGeminiChatClientFactory, IDisposable
{
    private readonly AiOptions aiOptions = options.Value;
    private readonly Lock sync = new();
    private IChatClient? chatClient;

    public IChatClient Create()
    {
        if (!string.Equals(aiOptions.Provider, "Gemini", StringComparison.OrdinalIgnoreCase))
        {
            throw new AiConfigurationException("The configured AI provider is not supported.");
        }

        if (string.IsNullOrWhiteSpace(aiOptions.ApiKey))
        {
            throw new AiConfigurationException("Gemini is not configured. Set AI:ApiKey through user-secrets or an environment variable.");
        }

        lock (sync)
        {
            if (chatClient is not null)
            {
                return chatClient;
            }

            logger.LogInformation("Creating the configured Gemini IChatClient");
            var client = new Client(apiKey: aiOptions.ApiKey);
            var configuredClient = client
                .AsIChatClient()
                .AsBuilder()
                .UseFunctionInvocation()
                .Use(inner => new TransientRetryChatClient(inner, logger))
                .Build();

            chatClient = new AuditingChatClient(
                configuredClient,
                aiOptions,
                auditStore,
                auditLogger);

            return chatClient;
        }
    }

    public void Dispose()
    {
        lock (sync)
        {
            (chatClient as IDisposable)?.Dispose();
            chatClient = null;
        }
    }
}
