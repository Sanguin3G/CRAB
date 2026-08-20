using Crab.Api.AI;
using Crab.Api.Configuration;
using Crab.Api.Integrations.Crm;
using Crab.Api.Knowledge;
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

    [Fact]
    public async Task Agent_registers_crm_and_knowledge_tools_for_each_conversation()
    {
        var chatClient = new FakeChatClient();
        var service = CreateService(chatClient);

        await service.SendAsync(new ChatRequest { Message = "Xin chào" });

        var toolNames = chatClient.LastOptions!.Tools!
            .OfType<AIFunction>()
            .Select(tool => tool.Name)
            .ToArray();

        Assert.Contains("search_customer", toolNames);
        Assert.Contains("get_customer_opportunities", toolNames);
        Assert.Contains("search_knowledge", toolNames);
    }

    [Fact]
    public async Task Customer_read_tools_use_icrmclient_and_active_customer_context()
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

        await tools.SearchCustomerAsync("Nguyễn Văn An");
        var interactions = await tools.GetCustomerInteractionsAsync();
        var opportunities = await tools.GetCustomerOpportunitiesAsync();
        var campaigns = await tools.GetCustomerCampaignsAsync();

        Assert.Equal("CUS-001", crmClient.LastInteractionsCustomerId);
        Assert.Equal("CUS-001", crmClient.LastOpportunitiesCustomerId);
        Assert.Equal("CUS-001", crmClient.LastCampaignCustomerId);
        Assert.Contains("no recorded interactions", interactions, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("no open opportunities", opportunities, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CMP-INS-001", campaigns);
    }

    [Fact]
    public async Task Opportunity_product_filter_sets_active_opportunity_only_when_unambiguous()
    {
        var crmClient = new FakeCrmClient
        {
            Opportunities =
            [
                new CustomerOpportunity("OPP-001", "Term deposit renewal", "TermDeposit", "Qualified", 350000000m, "VND", new DateOnly(2026, 9, 3), "Compare renewal terms."),
                new CustomerOpportunity("OPP-002", "Family protection review", "Insurance", "Discovery", 120000000m, "VND", new DateOnly(2026, 9, 19), "Collect protection priorities.")
            ]
        };
        var agent = new ChatClientAgent(
            new FakeChatClient(),
            "test agent",
            "test_agent",
            "test",
            [],
            LoggerFactory.Create(_ => { }),
            new ServiceCollection().BuildServiceProvider());
        var session = await agent.CreateSessionAsync();
        var tools = new CrmAgentTools(
            crmClient,
            session,
            Guid.NewGuid(),
            LoggerFactory.Create(_ => { }).CreateLogger<CrmAgentTools>());

        await tools.SearchCustomerAsync("Nguyễn Văn An");
        await tools.GetCustomerOpportunitiesAsync();

        Assert.Null(GetContext(session).ActiveOpportunityId);

        var insuranceResult = await tools.GetCustomerOpportunitiesAsync(productType: "insurance");

        Assert.Contains("OPP-002", insuranceResult);
        Assert.Equal("OPP-002", GetContext(session).ActiveOpportunityId);
    }

    [Fact]
    public async Task Search_knowledge_tool_returns_source_metadata_and_does_not_change_crm_context()
    {
        var knowledgeSearch = new FakeKnowledgeSearch
        {
            Results =
            [
                new KnowledgeSearchResult(
                    Guid.NewGuid(),
                    "Demo guidance content.",
                    "Insurance Protection Demo",
                    "products/insurance-protection-demo.md",
                    "Eligibility",
                    "INS-DEMO-001",
                    "insurance",
                    0,
                    0.22)
            ]
        };
        var agent = new ChatClientAgent(
            new FakeChatClient(),
            "test agent",
            "test_agent",
            "test",
            [],
            LoggerFactory.Create(_ => { }),
            new ServiceCollection().BuildServiceProvider());
        var session = await agent.CreateSessionAsync();
        var tools = new KnowledgeAgentTools(
            knowledgeSearch,
            Guid.NewGuid(),
            new KnowledgeEvidenceCollector(),
            LoggerFactory.Create(_ => { }).CreateLogger<KnowledgeAgentTools>());

        var result = await tools.SearchKnowledgeAsync("cơ hội bảo hiểm có phù hợp không");

        Assert.Contains("Insurance Protection Demo", result);
        Assert.Contains("products/insurance-protection-demo.md", result);
        Assert.Equal("cơ hội bảo hiểm có phù hợp không", knowledgeSearch.LastQuery);
        Assert.Null(session.StateBag.GetValue<CrmConversationContext>("crab.crm.conversation-context"));
    }

    [Fact]
    public async Task Knowledge_tool_sources_are_returned_structurally_for_the_current_agent_run()
    {
        var knowledgeSearch = new FakeKnowledgeSearch
        {
            Results =
            [
                new KnowledgeSearchResult(
                    Guid.NewGuid(),
                    "Demo suitability content.",
                    "Demo Insurance Suitability Guidance",
                    "guidance/insurance-suitability-guidance.md",
                    "Evidence",
                    "INS-001",
                    "insurance",
                    0,
                    0.22)
            ]
        };
        var service = CreateService(new KnowledgeToolCallingChatClient(), knowledgeSearch: knowledgeSearch);

        var response = await service.SendAsync(new ChatRequest
        {
            Message = "Cơ hội bảo hiểm đó phù hợp không?"
        });

        var source = Assert.Single(response.Sources!);
        Assert.Equal("Demo Insurance Suitability Guidance", source.Title);
        Assert.Equal("guidance/insurance-suitability-guidance.md", source.Reference);
        Assert.Equal("INS-001", source.ProductCode);
        Assert.Equal("insurance", source.Category);
    }

    [Fact]
    public async Task Knowledge_sources_are_not_carried_into_a_later_turn_without_a_knowledge_tool_call()
    {
        var knowledgeSearch = new FakeKnowledgeSearch
        {
            Results =
            [
                new KnowledgeSearchResult(
                    Guid.NewGuid(),
                    "Demo suitability content.",
                    "Demo Insurance Suitability Guidance",
                    "guidance/insurance-suitability-guidance.md",
                    "Evidence",
                    "INS-001",
                    "insurance",
                    0,
                    0.22)
            ]
        };
        var service = CreateService(new KnowledgeToolCallingChatClient(), knowledgeSearch: knowledgeSearch);

        var first = await service.SendAsync(new ChatRequest { Message = "Cơ hội bảo hiểm đó phù hợp không?" });
        var second = await service.SendAsync(new ChatRequest
        {
            ConversationId = first.ConversationId,
            Message = "Cảm ơn."
        });

        Assert.NotEmpty(first.Sources!);
        Assert.Empty(second.Sources!);
    }

    [Fact]
    public async Task Unsupported_knowledge_question_returns_no_evidence_and_records_no_sources()
    {
        var collector = new KnowledgeEvidenceCollector();
        var tools = new KnowledgeAgentTools(
            new FakeKnowledgeSearch(),
            Guid.NewGuid(),
            collector,
            LoggerFactory.Create(_ => { }).CreateLogger<KnowledgeAgentTools>());

        var result = await tools.SearchKnowledgeAsync("Ngân hàng có gói tài trợ mua du thuyền không?");

        Assert.Contains("No accepted knowledge evidence", result);
        Assert.Empty(collector.Snapshot());
    }

    [Fact]
    public async Task Agent_function_invocation_is_recorded_without_exposing_tool_payloads()
    {
        var auditStore = new RecordingAiAuditStore();
        var service = CreateService(new ToolCallingChatClient(), auditStore: auditStore);

        await service.SendAsync(new ChatRequest { Message = "Cho tôi xem Nguyễn Văn An." });

        var toolAudit = Assert.Single(auditStore.Events, auditEvent => auditEvent.EventType == "tool");
        Assert.Equal("search_customer", toolAudit.ToolName);
        Assert.True(toolAudit.Success);
        Assert.Null(toolAudit.ModelId);
    }

    [Fact]
    public async Task Llm_chat_audit_records_model_profile_and_duration_without_real_provider()
    {
        var auditStore = new RecordingAiAuditStore();
        var conversationId = Guid.NewGuid();
        using var client = new AuditingChatClient(
            new FakeChatClient(),
            new AiOptions(),
            auditStore,
            LoggerFactory.Create(_ => { }).CreateLogger<AuditingChatClient>());

        await client.GetResponseAsync(
            [new ChatMessage(ChatRole.User, "hello")],
            new ChatOptions
            {
                ModelId = "gemini-3.5-flash-lite",
                AdditionalProperties = new AdditionalPropertiesDictionary
                {
                    ["crab.conversation-id"] = conversationId.ToString("D")
                }
            });

        var audit = Assert.Single(auditStore.Events);
        Assert.Equal(conversationId, audit.ConversationId);
        Assert.Equal("llm", audit.EventType);
        Assert.Equal("Gemini", audit.Provider);
        Assert.Equal("Economy", audit.ModelProfile);
        Assert.Equal("gemini-3.5-flash-lite", audit.ModelId);
        Assert.True(audit.Success);
        Assert.NotNull(audit.DurationMs);
    }

    [Fact]
    public async Task Llm_chat_failure_is_audited_without_exposing_provider_details()
    {
        var auditStore = new RecordingAiAuditStore();
        using var client = new AuditingChatClient(
            new FakeChatClient { Failure = new InvalidOperationException("provider secret") },
            new AiOptions(),
            auditStore,
            LoggerFactory.Create(_ => { }).CreateLogger<AuditingChatClient>());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            client.GetResponseAsync([new ChatMessage(ChatRole.User, "hello")]));

        var audit = Assert.Single(auditStore.Events);
        Assert.False(audit.Success);
        Assert.Equal(nameof(InvalidOperationException), audit.ErrorType);
    }

    [Fact]
    public async Task Crm_context_isolated_between_sessions()
    {
        var crmClient = new FakeCrmClient();
        var agent = new ChatClientAgent(
            new FakeChatClient(),
            "test agent",
            "test_agent",
            "test",
            [],
            LoggerFactory.Create(_ => { }),
            new ServiceCollection().BuildServiceProvider());
        var sessionA = await agent.CreateSessionAsync();
        var sessionB = await agent.CreateSessionAsync();
        var toolsA = new CrmAgentTools(
            crmClient,
            sessionA,
            Guid.NewGuid(),
            LoggerFactory.Create(_ => { }).CreateLogger<CrmAgentTools>());
        var toolsB = new CrmAgentTools(
            crmClient,
            sessionB,
            Guid.NewGuid(),
            LoggerFactory.Create(_ => { }).CreateLogger<CrmAgentTools>());

        await toolsA.SearchCustomerAsync("Nguyễn Văn An");
        var emptyForB = await toolsB.GetCustomerCampaignsAsync();
        Assert.Null(crmClient.LastCampaignCustomerId);

        var campaignsForA = await toolsA.GetCustomerCampaignsAsync();

        Assert.Contains("No active customer", emptyForB);
        Assert.Contains("CMP-INS-001", campaignsForA);
        Assert.Equal("CUS-001", crmClient.LastCampaignCustomerId);
    }

    private static CrabAgentService CreateService(
        IChatClient chatClient,
        FakeCrmClient? crmClient = null,
        IAiAuditStore? auditStore = null,
        IKnowledgeSearch? knowledgeSearch = null) =>
        new(
            new FakeGeminiChatClientFactory(chatClient),
            crmClient ?? new FakeCrmClient(),
            knowledgeSearch ?? new FakeKnowledgeSearch(),
            Options.Create(new AiOptions()),
            LoggerFactory.Create(_ => { }).CreateLogger<CrabAgentService>(),
            LoggerFactory.Create(_ => { }),
            new ServiceCollection().BuildServiceProvider(),
            auditStore ?? new NullAiAuditStore());

    private static CrmConversationContext GetContext(AgentSession session) =>
        session.StateBag.GetValue<CrmConversationContext>("crab.crm.conversation-context") ?? new CrmConversationContext();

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

    private sealed class KnowledgeToolCallingChatClient : IChatClient
    {
        public Task<Microsoft.Extensions.AI.ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var hasFunctionResult = messages
                .SelectMany(message => message.Contents)
                .OfType<FunctionResultContent>()
                .Any();

            if (!hasFunctionResult)
            {
                var call = new FunctionCallContent(
                    "knowledge-call-1",
                    "search_knowledge",
                    new Dictionary<string, object?> { ["query"] = "cơ hội bảo hiểm có phù hợp không" });
                return Task.FromResult(new Microsoft.Extensions.AI.ChatResponse(
                    new ChatMessage(ChatRole.Assistant, [call])));
            }

            return Task.FromResult(new Microsoft.Extensions.AI.ChatResponse(
                new ChatMessage(ChatRole.Assistant, "Grounded suitability response.")));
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
        public IReadOnlyList<CustomerOpportunity> Opportunities { get; init; } = [];

        public string? LastSearchQuery { get; private set; }

        public string? LastCustomerId { get; private set; }

        public string? LastCampaignCustomerId { get; private set; }

        public string? LastInteractionsCustomerId { get; private set; }

        public string? LastOpportunitiesCustomerId { get; private set; }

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
            CancellationToken cancellationToken = default)
        {
            LastInteractionsCustomerId = customerId;
            return Task.FromResult<IReadOnlyList<CustomerInteraction>?>([]);
        }

        public Task<IReadOnlyList<CustomerOpportunity>?> GetOpportunitiesAsync(
            string customerId,
            CancellationToken cancellationToken = default)
        {
            LastOpportunitiesCustomerId = customerId;
            return Task.FromResult<IReadOnlyList<CustomerOpportunity>?>(Opportunities);
        }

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

    private sealed class FakeKnowledgeSearch : IKnowledgeSearch
    {
        public IReadOnlyList<KnowledgeSearchResult> Results { get; init; } = [];

        public string? LastQuery { get; private set; }

        public Task<IReadOnlyList<KnowledgeSearchResult>> SearchAsync(
            string query,
            KnowledgeSearchOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            LastQuery = query;
            return Task.FromResult(Results);
        }
    }

    private sealed class RecordingAiAuditStore : IAiAuditStore
    {
        public List<AiAuditEvent> Events { get; } = [];

        public Task RecordAsync(AiAuditEvent auditEvent, CancellationToken cancellationToken = default)
        {
            Events.Add(auditEvent);
            return Task.CompletedTask;
        }
    }
}
