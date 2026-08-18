using Crab.Api.AI;
using Crab.Api.Configuration;
using Crab.Api.Integrations.Crm;
using Crab.Contracts.AI;
using Crab.Contracts.Campaigns;
using Crab.Contracts.Customers;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Crab.Api.Tests;

public sealed class CrabAgentServiceTests
{
    [Fact]
    public async Task Blank_chat_input_is_rejected_without_provider_call()
    {
        var chatClient = new FakeChatClient();
        var service = CreateService(chatClient);

        await Assert.ThrowsAsync<AiRequestException>(() => service.SendAsync(new ChatRequest { Message = "  " }));

        Assert.Empty(chatClient.Calls);
    }

    [Fact]
    public async Task New_conversation_is_created_and_reused_for_the_next_turn()
    {
        var chatClient = new FakeChatClient();
        var service = CreateService(chatClient);

        var first = await service.SendAsync(new ChatRequest { Message = "Xin chào" });
        var second = await service.SendAsync(new ChatRequest
        {
            ConversationId = first.ConversationId,
            Message = "Bạn còn nhớ tôi không?"
        });

        Assert.NotEqual(Guid.Empty, first.ConversationId);
        Assert.Equal(first.ConversationId, second.ConversationId);
        Assert.Equal(2, chatClient.Calls.Count);
        Assert.True(chatClient.Calls[1].Count > chatClient.Calls[0].Count);
    }

    [Fact]
    public async Task Economy_and_demo_profiles_resolve_to_allowlisted_model_ids()
    {
        var options = new AiOptions();

        Assert.Equal("gemini-3.5-flash-lite", options.ResolveModel(CrabModelProfile.Economy));
        Assert.Equal("gemini-3.6-flash", options.ResolveModel(CrabModelProfile.Demo));
    }

    [Fact]
    public async Task Non_default_reasoning_preference_is_forwarded_to_the_chat_client()
    {
        var chatClient = new FakeChatClient();
        var service = CreateService(chatClient);

        await service.SendAsync(new ChatRequest
        {
            Message = "Phân tích ngắn gọn.",
            Reasoning = ReasoningPreference.Medium
        });

        Assert.NotNull(chatClient.LastOptions?.Reasoning);
        Assert.Equal(ReasoningEffort.Medium, chatClient.LastOptions.Reasoning.Effort);
    }

    [Fact]
    public async Task Provider_failure_is_wrapped_without_exposing_provider_details()
    {
        var chatClient = new FakeChatClient { Failure = new InvalidOperationException("provider secret") };
        var service = CreateService(chatClient);

        var exception = await Assert.ThrowsAsync<AiProviderException>(() =>
            service.SendAsync(new ChatRequest { Message = "Xin chào" }));

        Assert.Equal("The AI provider could not complete the request.", exception.Message);
    }

    [Fact]
    public async Task Customer_tool_calls_icrmclient_and_sets_active_customer_context()
    {
        var crmClient = new FakeCrmClient();
        var sessionAgent = new ChatClientAgent(
            new FakeChatClient(),
            "test agent",
            "test_agent",
            "test",
            [],
            LoggerFactory.Create(_ => { }),
            new ServiceCollection().BuildServiceProvider());
        var session = await sessionAgent.CreateSessionAsync();
        var tools = new CrmAgentTools(
            crmClient,
            session,
            Guid.NewGuid(),
            LoggerFactory.Create(_ => { }).CreateLogger<CrmAgentTools>());

        var result = await tools.SearchCustomerAsync("Nguyễn Văn An");

        Assert.Contains("CUS-001", result);
        Assert.Equal("Nguyễn Văn An", crmClient.LastSearchQuery);
        Assert.Equal("CUS-001", crmClient.LastCustomerId);

        var campaigns = await tools.GetCustomerCampaignsAsync();

        Assert.Contains("CMP-INS-001", campaigns);
        Assert.Equal("CUS-001", crmClient.LastCampaignCustomerId);
    }

    [Fact]
    public async Task Agent_framework_dispatches_customer_tool_to_icrmclient()
    {
        var chatClient = new ToolCallingChatClient();
        var crmClient = new FakeCrmClient();
        var service = CreateService(chatClient, crmClient);

        var response = await service.SendAsync(new ChatRequest
        {
            Message = "Cho tôi xem Nguyễn Văn An."
        });

        Assert.True(chatClient.FunctionCallIssued);
        Assert.Equal("Nguyễn Văn An", crmClient.LastSearchQuery);
        Assert.Contains("CUS-001", response.Message);
    }

    private static CrabAgentService CreateService(
        IChatClient chatClient,
        FakeCrmClient? crmClient = null) =>
        new(
            new FakeGeminiChatClientFactory(chatClient),
            crmClient ?? new FakeCrmClient(),
            Options.Create(new AiOptions()),
            LoggerFactory.Create(_ => { }).CreateLogger<CrabAgentService>(),
            LoggerFactory.Create(_ => { }),
            new ServiceCollection().BuildServiceProvider());

    private sealed class FakeGeminiChatClientFactory(IChatClient chatClient) : IGeminiChatClientFactory
    {
        public IChatClient Create() => chatClient;
    }

    private sealed class FakeChatClient : IChatClient
    {
        public List<List<ChatMessage>> Calls { get; } = [];

        public Exception? Failure { get; init; }

        public ChatOptions? LastOptions { get; private set; }

        public Task<Microsoft.Extensions.AI.ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            Calls.Add(messages.ToList());
            LastOptions = options;

            if (Failure is not null)
            {
                return Task.FromException<Microsoft.Extensions.AI.ChatResponse>(Failure);
            }

            var text = Calls.Count == 1 ? "Đã nhận yêu cầu đầu tiên." : "Tôi vẫn nhớ ngữ cảnh cuộc trò chuyện.";
            return Task.FromResult(new Microsoft.Extensions.AI.ChatResponse(
                new ChatMessage(ChatRole.Assistant, text)));
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            yield return new ChatResponseUpdate(ChatRole.Assistant, "response");
            await Task.CompletedTask;
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }

    private sealed class ToolCallingChatClient : IChatClient
    {
        public bool FunctionCallIssued { get; private set; }

        public Task<Microsoft.Extensions.AI.ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var messageList = messages.ToList();
            var hasFunctionResult = messageList
                .SelectMany(message => message.Contents)
                .OfType<FunctionResultContent>()
                .Any();

            if (!hasFunctionResult)
            {
                FunctionCallIssued = true;
                var arguments = new Dictionary<string, object?>
                {
                    ["query"] = "Nguyễn Văn An"
                };
                var call = new FunctionCallContent("call-1", "search_customer", arguments);
                return Task.FromResult(new Microsoft.Extensions.AI.ChatResponse(
                    new ChatMessage(ChatRole.Assistant, [call])));
            }

            return Task.FromResult(new Microsoft.Extensions.AI.ChatResponse(
                new ChatMessage(ChatRole.Assistant, "CRM result includes CUS-001.")));
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            yield return new ChatResponseUpdate(ChatRole.Assistant, "response");
            await Task.CompletedTask;
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }

    private sealed class FakeCrmClient : ICrmClient
    {
        public string? LastSearchQuery { get; private set; }

        public string? LastCustomerId { get; private set; }

        public string? LastCampaignCustomerId { get; private set; }

        public Task<bool> CheckAvailabilityAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<IReadOnlyList<CustomerSummary>> SearchCustomersAsync(
            string? query,
            int? maturingWithinDays,
            int limit,
            CancellationToken cancellationToken = default)
        {
            LastSearchQuery = query;
            return Task.FromResult<IReadOnlyList<CustomerSummary>>(
            [
                new CustomerSummary("CUS-001", "Nguyễn Văn An", "Priority", "a***@example.test", "09******12", null)
            ]);
        }

        public Task<CustomerDetails?> GetCustomerAsync(
            string customerId,
            CancellationToken cancellationToken = default)
        {
            LastCustomerId = customerId;
            return Task.FromResult<CustomerDetails?>(new CustomerDetails(
                customerId,
                "Nguyễn Văn An",
                "Priority",
                "a***@example.test",
                "09******12",
                "rm-demo-01",
                [],
                []));
        }

        public Task<IReadOnlyList<CustomerInteraction>?> GetInteractionsAsync(
            string customerId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CustomerInteraction>?>([]);

        public Task<IReadOnlyList<CustomerOpportunity>?> GetOpportunitiesAsync(
            string customerId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CustomerOpportunity>?>([]);

        public Task<IReadOnlyList<CampaignSummary>> GetCampaignsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CampaignSummary>>(
            [new CampaignSummary("CMP-INS-001", "Gia đình vững vàng", "Family protection", "Active", new DateOnly(2026, 8, 1), new DateOnly(2026, 10, 1), "INS-001")]);

        public Task<CampaignSummary?> GetCampaignAsync(
            string campaignId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<CampaignSummary?>(null);

        public Task<IReadOnlyList<CampaignSummary>?> GetCustomerCampaignsAsync(
            string customerId,
            CancellationToken cancellationToken = default)
        {
            LastCampaignCustomerId = customerId;
            return Task.FromResult<IReadOnlyList<CampaignSummary>?>(
            [new CampaignSummary("CMP-INS-001", "Gia đình vững vàng", "Family protection", "Active", new DateOnly(2026, 8, 1), new DateOnly(2026, 10, 1), "INS-001")]);
        }
    }
}
