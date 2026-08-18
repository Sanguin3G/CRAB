using System.Collections.Concurrent;
using System.Diagnostics;
using Crab.Api.Configuration;
using Crab.Contracts.AI;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using ContractChatResponse = Crab.Contracts.AI.ChatResponse;

namespace Crab.Api.AI;

public sealed class CrabAgentService(
    IGeminiChatClientFactory chatClientFactory,
    Crab.Api.Integrations.Crm.ICrmClient crmClient,
    IOptions<AiOptions> options,
    ILogger<CrabAgentService> logger,
    ILoggerFactory loggerFactory,
    IServiceProvider serviceProvider) : ICrabAgentService
{
    private const int MaxMessageLength = 2000;
    private const string AgentInstructions = """
        Bạn là CRAB Assistant, copilot cho Relationship Manager của Bank A.
        Trả lời chủ yếu bằng tiếng Việt và hiểu cách diễn đạt tự nhiên trong nghiệp vụ ngân hàng Việt Nam.
        Dùng các công cụ CRM cho dữ kiện khách hàng và chiến dịch; không tự bịa hoặc suy đoán dữ liệu CRM.
        Phân biệt rõ thông tin đã biết với thông tin chưa có hoặc không thể truy cập.
        Không nói rằng một hành động đã xảy ra nếu chưa có công cụ xác nhận.
        Trả lời ngắn gọn, thực tế và phù hợp với công việc CRM. Kiến thức sản phẩm/RAG sẽ được bổ sung ở giai đoạn sau.
        """;

    private readonly AiOptions aiOptions = options.Value;
    private readonly ConcurrentDictionary<Guid, SessionEntry> sessions = new();

    public async Task<ContractChatResponse> SendAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateRequest(request);

        var modelProfile = request.ModelProfile;
        var modelId = aiOptions.ResolveModel(modelProfile);
        var conversationId = request.ConversationId.GetValueOrDefault();

        if (conversationId == Guid.Empty)
        {
            conversationId = Guid.NewGuid();
        }

        var sessionEntry = sessions.GetOrAdd(conversationId, _ => new SessionEntry());
        await sessionEntry.Gate.WaitAsync(cancellationToken);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            if (sessionEntry.Agent is null)
            {
                var chatClient = chatClientFactory.Create();
                sessionEntry.Agent = CreateAgent(chatClient);
                sessionEntry.Session = await sessionEntry.Agent.CreateSessionAsync(cancellationToken);
                sessionEntry.Tools = new CrmAgentTools(
                    crmClient,
                    sessionEntry.Session,
                    conversationId,
                    loggerFactory.CreateLogger<CrmAgentTools>()).CreateTools();
            }

            logger.LogInformation(
                "CRAB agent run started. ConversationId={ConversationId}, ModelProfile={ModelProfile}, ModelId={ModelId}, Reasoning={Reasoning}",
                conversationId,
                modelProfile,
                modelId,
                request.Reasoning);

            var runOptions = new ChatClientAgentRunOptions(
                new ChatOptions
                {
                    ModelId = modelId,
                    Temperature = 0,
                    MaxOutputTokens = 1024,
                    Tools = sessionEntry.Tools,
                    Reasoning = ToReasoningOptions(request.Reasoning)
                });

            var response = await sessionEntry.Agent.RunAsync(
                request.Message.Trim(),
                sessionEntry.Session,
                runOptions,
                cancellationToken);

            logger.LogInformation(
                "CRAB agent run completed. ConversationId={ConversationId}, ModelProfile={ModelProfile}, ModelId={ModelId}, Reasoning={Reasoning}, DurationMs={DurationMs}",
                conversationId,
                modelProfile,
                modelId,
                request.Reasoning,
                stopwatch.ElapsedMilliseconds);

            return new ContractChatResponse(
                conversationId,
                string.IsNullOrWhiteSpace(response.Text) ? "The assistant returned no text." : response.Text,
                modelProfile,
                modelId,
                request.Reasoning);
        }
        catch (AiConfigurationException)
        {
            throw;
        }
        catch (AiRequestException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "CRAB agent run failed. ConversationId={ConversationId}, ModelProfile={ModelProfile}, ModelId={ModelId}, Reasoning={Reasoning}, DurationMs={DurationMs}",
                conversationId,
                modelProfile,
                modelId,
                request.Reasoning,
                stopwatch.ElapsedMilliseconds);
            throw new AiProviderException("The AI provider could not complete the request.", exception);
        }
        finally
        {
            stopwatch.Stop();
            sessionEntry.Gate.Release();
        }
    }

    private ChatClientAgent CreateAgent(IChatClient chatClient)
    {
        var agent = new ChatClientAgent(
            chatClient,
            AgentInstructions,
            "crab_assistant",
            "Bank A relationship manager CRM copilot",
            [],
            loggerFactory,
            serviceProvider);

        return agent;
    }

    private static void ValidateRequest(ChatRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Message))
        {
            throw new AiRequestException("Message must not be blank.");
        }

        if (request.Message.Length > MaxMessageLength)
        {
            throw new AiRequestException($"Message must not exceed {MaxMessageLength} characters.");
        }

        if (!Enum.IsDefined(request.ModelProfile))
        {
            throw new AiRequestException("The selected model profile is not supported.");
        }

        if (!Enum.IsDefined(request.Reasoning))
        {
            throw new AiRequestException("The selected reasoning preference is not supported.");
        }
    }

    private static ReasoningOptions? ToReasoningOptions(ReasoningPreference preference) =>
        preference switch
        {
            ReasoningPreference.Automatic => null,
            ReasoningPreference.Minimal => new ReasoningOptions { Effort = ReasoningEffort.None },
            ReasoningPreference.Low => new ReasoningOptions { Effort = ReasoningEffort.Low },
            ReasoningPreference.Medium => new ReasoningOptions { Effort = ReasoningEffort.Medium },
            ReasoningPreference.High => new ReasoningOptions { Effort = ReasoningEffort.High },
            _ => throw new ArgumentOutOfRangeException(nameof(preference), preference, "Unsupported reasoning preference.")
        };

    private sealed class SessionEntry
    {
        public SemaphoreSlim Gate { get; } = new(1, 1);

        public ChatClientAgent? Agent { get; set; }

        public AgentSession Session { get; set; } = null!;

        public IList<AITool> Tools { get; set; } = [];
    }
}
