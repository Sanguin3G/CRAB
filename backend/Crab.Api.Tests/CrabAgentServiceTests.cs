using Crab.Api.AI;
using Crab.Api.Attachments;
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
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Crab.Api.Auth;

namespace Crab.Api.Tests;

public sealed class CrabAgentServiceTests
{
    [Fact]
    public async Task Blank_chat_input_is_rejected_without_provider_call()
    {
        var chatClient = new FakeChatClient();
        var service = CreateService(chatClient);

        await Assert.ThrowsAsync<AiRequestException>(() => service.SendAsync(new ChatRequest { Message = "  " }, "rm-demo-01", RelationshipManagerToken));

        Assert.Empty(chatClient.Calls);
    }

    [Fact]
    public async Task New_conversation_is_created_and_reused_for_the_next_turn()
    {
        var chatClient = new FakeChatClient();
        var service = CreateService(chatClient);

        var first = await service.SendAsync(new ChatRequest { Message = "Xin chào" }, "rm-demo-01", RelationshipManagerToken);
        var second = await service.SendAsync(new ChatRequest
        {
            ConversationId = first.ConversationId,
            Message = "Bạn còn nhớ tôi không?"
        }, "rm-demo-01", RelationshipManagerToken);

        Assert.NotEqual(Guid.Empty, first.ConversationId);
        Assert.Equal(first.ConversationId, second.ConversationId);
        Assert.Equal(2, chatClient.Calls.Count);
        Assert.True(chatClient.Calls[1].Count > chatClient.Calls[0].Count);
    }

    [Fact]
    public async Task Deleted_conversation_cannot_be_restored_by_its_previous_owner()
    {
        var service = CreateService(new FakeChatClient());
        var created = await service.SendAsync(new ChatRequest { Message = "Hello" }, "rm-demo-01", "signed-token");

        var deleted = await service.DeleteConversationAsync(created.ConversationId, "rm-demo-01");

        Assert.True(deleted);
        Assert.False(await service.HasConversationAsync(created.ConversationId, "rm-demo-01"));
        await Assert.ThrowsAsync<AiRequestException>(() => service.SendAsync(
            new ChatRequest { ConversationId = created.ConversationId, Message = "Restore this" },
            "rm-demo-01",
            "signed-token"));
    }

    [Fact]
    public async Task Conversation_cannot_be_deleted_by_a_different_user()
    {
        var service = CreateService(new FakeChatClient());
        var created = await service.SendAsync(new ChatRequest { Message = "Hello" }, "rm-demo-01", "signed-token");

        var deleted = await service.DeleteConversationAsync(created.ConversationId, "intern-demo-01");

        Assert.False(deleted);
        Assert.True(await service.HasConversationAsync(created.ConversationId, "rm-demo-01"));
    }

    [Fact]
    public async Task Conversation_handle_cannot_be_used_by_a_different_user()
    {
        var service = CreateService(new FakeChatClient());
        var created = await service.SendAsync(new ChatRequest { Message = "Hello" }, "rm-demo-01", "signed-token");

        await Assert.ThrowsAsync<AiRequestException>(() => service.SendAsync(
            new ChatRequest { ConversationId = created.ConversationId, Message = "Use this foreign handle" },
            "intern-demo-01",
            "signed-token"));
    }

    [Fact]
    public async Task Economy_and_demo_profiles_resolve_to_allowlisted_model_ids()
    {
        var options = new AiOptions();

        Assert.Equal("gemini-3.5-flash-lite", options.ResolveModel(CrabModelProfile.Economy));
        Assert.Equal("gemini-4-hydrogen", options.ResolveModel(CrabModelProfile.Demo));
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
        }, "rm-demo-01", RelationshipManagerToken);

        Assert.NotNull(chatClient.LastOptions?.Reasoning);
        Assert.Equal(ReasoningEffort.Medium, chatClient.LastOptions.Reasoning.Effort);
    }

    [Fact]
    public async Task Provider_failure_is_wrapped_without_exposing_provider_details()
    {
        var chatClient = new FakeChatClient { Failure = new InvalidOperationException("provider secret") };
        var service = CreateService(chatClient);

        var exception = await Assert.ThrowsAsync<AiProviderException>(() =>
            service.SendAsync(new ChatRequest { Message = "Xin chào" }, "rm-demo-01", RelationshipManagerToken));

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
    public async Task Agent_framework_dispatches_customer_tool_through_mcp()
    {
        var chatClient = new ToolCallingChatClient();
        var crmClient = new FakeCrmClient();
        var service = CreateService(chatClient, crmClient);

        var response = await service.SendAsync(new ChatRequest
        {
            Message = "Cho tôi xem Nguyễn Văn An."
        }, "rm-demo-01", RelationshipManagerToken);

        Assert.True(chatClient.FunctionCallIssued);
        Assert.Equal("Nguyễn Văn An", crmClient.LastSearchQuery);
        Assert.Contains("search_customer", crmClient.McpToolCalls);
        Assert.Contains("CUS-001", response.Message);
    }

    [Fact]
    public async Task Agent_registers_crm_and_knowledge_tools_for_each_conversation()
    {
        var chatClient = new FakeChatClient();
        var service = CreateService(chatClient);

        await service.SendAsync(new ChatRequest { Message = "Xin chào" }, "rm-demo-01", RelationshipManagerToken);

        var toolNames = chatClient.LastOptions!.Tools!
            .OfType<AIFunction>()
            .Select(tool => tool.Name)
            .ToArray();

        Assert.Contains("search_customer", toolNames);
        Assert.Contains("get_customer_opportunities", toolNames);
        Assert.Contains("search_knowledge", toolNames);
        Assert.Contains("present_next_action", toolNames);
        Assert.Contains("present_email_draft", toolNames);
        Assert.Contains("present_call_script", toolNames);
        Assert.Contains("propose_reminder", toolNames);
        Assert.DoesNotContain("send_email", toolNames);
    }

    [Fact]
    public async Task Intern_agent_receives_only_customer_tools_and_role_guidance()
    {
        var chatClient = new FakeChatClient();
        var service = CreateService(chatClient);

        await service.SendAsync(
            new ChatRequest { Message = "Show me this customer" },
            "intern-demo-01",
            CreateRoleToken(DemoRoles.Intern));

        var toolNames = chatClient.LastOptions!.Tools!
            .OfType<AIFunction>()
            .Select(tool => tool.Name)
            .ToArray();

        Assert.Contains("search_customer", toolNames);
        Assert.Contains("get_customer", toolNames);
        Assert.DoesNotContain("get_customer_interactions", toolNames);
        Assert.DoesNotContain("get_customer_opportunities", toolNames);
        Assert.DoesNotContain("get_customer_campaigns", toolNames);
        Assert.Contains("current Intern role does not have access", chatClient.LastOptions.Instructions, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Agent_instructions_describe_human_approved_email_and_reminder_workflows()
    {
        var chatClient = new FakeChatClient();
        var service = CreateService(chatClient);

        await service.SendAsync(new ChatRequest { Message = "How does the Work Rail work?" }, "rm-demo-01", RelationshipManagerToken);

        var instructions = chatClient.LastOptions!.Instructions;

        Assert.Contains("Approve & Send", instructions, StringComparison.Ordinal);
        Assert.Contains("Reminder Proposal", instructions, StringComparison.Ordinal);
        Assert.Contains("Do not expose internal function names", instructions, StringComparison.Ordinal);
        Assert.Contains("retrieval-oriented concepts", instructions, StringComparison.Ordinal);
        Assert.Contains("unfiltered result with multiple opportunities", instructions, StringComparison.Ordinal);
        Assert.Contains("none independently proves suitability", instructions, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Customer_read_tools_use_mcp_client_and_active_customer_context()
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
    public async Task Opportunity_product_filter_with_no_matches_does_not_set_active_opportunity()
    {
        var crmClient = new FakeCrmClient
        {
            Opportunities =
            [
                new CustomerOpportunity("OPP-001", "Term deposit renewal", "TermDeposit", "Qualified", 350000000m, "VND", new DateOnly(2026, 9, 3), "Compare renewal terms.")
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

        await tools.SearchCustomerAsync("Nguyá»…n VÄƒn An");
        var result = await tools.GetCustomerOpportunitiesAsync(productType: "Insurance");

        Assert.Contains("No opportunity matching", result);
        Assert.Null(GetContext(session).ActiveOpportunityId);
    }

    [Fact]
    public async Task Campaign_selection_sets_active_campaign_only_when_unambiguous()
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
        var session = await agent.CreateSessionAsync();
        var tools = new CrmAgentTools(
            crmClient,
            session,
            Guid.NewGuid(),
            LoggerFactory.Create(_ => { }).CreateLogger<CrmAgentTools>());

        await tools.SearchCustomerAsync("Nguyễn Văn An");
        await tools.GetCustomerCampaignsAsync();

        Assert.Equal("CMP-INS-001", GetContext(session).ActiveCampaignId);
        Assert.Contains("get_customer_campaigns", crmClient.McpToolCalls);
    }

    [Fact]
    public async Task Ambiguous_campaign_results_do_not_select_an_active_campaign()
    {
        var crmClient = new FakeCrmClient
        {
            Campaigns =
            [
                new CampaignSummary("CMP-INS-001", "Gia đình vững vàng", "Family protection", "Active", new DateOnly(2026, 8, 1), new DateOnly(2026, 10, 1), "INS-001"),
                new CampaignSummary("CMP-TD-001", "Tái tục tiền gửi", "Term deposit renewal", "Active", new DateOnly(2026, 8, 1), new DateOnly(2026, 10, 1), "TD-001")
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
        await tools.GetCustomerCampaignsAsync();

        Assert.Null(GetContext(session).ActiveCampaignId);
    }

    [Fact]
    public async Task Mcp_failure_does_not_replace_active_customer_context()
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
        var session = await agent.CreateSessionAsync();
        var tools = new CrmAgentTools(
            crmClient,
            session,
            Guid.NewGuid(),
            LoggerFactory.Create(_ => { }).CreateLogger<CrmAgentTools>());

        await tools.SearchCustomerAsync("Nguyễn Văn An");
        crmClient.McpFailure = new McpCrmException("MCP unavailable for test.");

        await Assert.ThrowsAsync<McpCrmException>(() => tools.GetCustomerInteractionsAsync());
        Assert.Equal("CUS-001", GetContext(session).ActiveCustomerId);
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
        }, "rm-demo-01", RelationshipManagerToken);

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

        var first = await service.SendAsync(new ChatRequest { Message = "Cơ hội bảo hiểm đó phù hợp không?" }, "rm-demo-01", RelationshipManagerToken);
        var second = await service.SendAsync(new ChatRequest
        {
            ConversationId = first.ConversationId,
            Message = "Cảm ơn."
        }, "rm-demo-01", RelationshipManagerToken);

        Assert.NotEmpty(first.Sources!);
        Assert.Empty(second.Sources!);
    }

    [Theory]
    [MemberData(nameof(ProductivityArtifacts))]
    public async Task Productivity_presentation_tools_return_typed_artifacts_for_the_current_turn(
        string toolName,
        IReadOnlyDictionary<string, object?> arguments,
        Type artifactType)
    {
        var service = CreateService(new ProductivityToolCallingChatClient(toolName, arguments));

        var response = await service.SendAsync(new ChatRequest { Message = "Prepare an RM work product." }, "rm-demo-01", RelationshipManagerToken);

        var artifact = Assert.Single(response.Artifacts!);
        Assert.IsType(artifactType, artifact);
        Assert.Empty(response.Sources!);
    }

    [Fact]
    public async Task Context_snapshot_uses_the_current_server_owned_customer_reference()
    {
        var crm = new FakeCrmClient();
        var service = CreateService(new ToolCallingChatClient(), crm);

        var response = await service.SendAsync(new ChatRequest { Message = "Cho tôi xem Nguyễn Văn An." }, "rm-demo-01", RelationshipManagerToken);

        // Every MCP call, including the display-only context lookup, runs as the signed-in user.
        Assert.Contains(CrmToolNames.GetCustomer, crm.McpToolCalls);
        Assert.All(crm.McpBearerTokens, token => Assert.Equal(RelationshipManagerToken, token));
        Assert.NotNull(response.Context);
        Assert.Equal("CUS-001", response.Context.Customer!.Id);
        Assert.False(string.IsNullOrWhiteSpace(response.Context.Customer.DisplayName));
        Assert.Null(response.Context.Opportunity);
        Assert.Null(response.Context.Campaign);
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
    public async Task Agent_mcp_function_invocation_is_recorded_without_exposing_tool_payloads()
    {
        var auditStore = new RecordingAiAuditStore();
        var service = CreateService(new ToolCallingChatClient(), auditStore: auditStore);

        await service.SendAsync(new ChatRequest { Message = "Cho tôi xem Nguyễn Văn An." }, "rm-demo-01", RelationshipManagerToken);

        var toolAudit = Assert.Single(auditStore.Events, auditEvent => auditEvent.EventType == "mcp_tool");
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

    [Fact]
    public async Task Mcp_tool_use_is_returned_as_safe_turn_evidence()
    {
        var crmClient = new FakeCrmClient();
        var service = CreateService(new ToolCallingChatClient(), crmClient);

        var response = await service.SendAsync(new ChatRequest
        {
            Message = "Cho tôi xem Nguyễn Văn An.",
            ModelProfile = CrabModelProfile.Economy,
            Reasoning = ReasoningPreference.Automatic
        }, "rm-demo-01", RelationshipManagerToken);

        var evidence = Assert.IsType<ChatEvidence>(response.Evidence);
        var tool = Assert.Single(evidence.ToolObservations);
        Assert.Equal("search_customer", tool.Name);
        Assert.Equal(ChatToolKind.McpCrm, tool.Kind);
        Assert.True(tool.Succeeded);
        Assert.Empty(evidence.KnowledgeSources);
        Assert.Equal("CUS-001", evidence.Context?.Customer?.Id);
    }

    private static CrabAgentService CreateService(
        IChatClient chatClient,
        FakeCrmClient? crmClient = null,
        IAiAuditStore? auditStore = null,
        IKnowledgeSearch? knowledgeSearch = null)
    {
        var crm = crmClient ?? new FakeCrmClient();
        var loggerFactory = LoggerFactory.Create(_ => { });

        return new CrabAgentService(
            new FakeGeminiChatClientFactory(chatClient),
            crm,
            knowledgeSearch ?? new FakeKnowledgeSearch(),
            Options.Create(new AiOptions()),
            loggerFactory.CreateLogger<CrabAgentService>(),
            loggerFactory,
            new ServiceCollection().BuildServiceProvider(),
            auditStore ?? new NullAiAuditStore(),
            new CrmContextSnapshotService(crm, loggerFactory.CreateLogger<CrmContextSnapshotService>()),
            new ConversationAttachmentStore(TimeProvider.System),
            new DemoToolAuthorizationPolicy(),
            TimeProvider.System);
    }

    private static CrmConversationContext GetContext(AgentSession session) =>
        session.StateBag.GetValue<CrmConversationContext>("crab.crm.conversation-context") ?? new CrmConversationContext();

    private static string CreateRoleToken(string role) => new JwtSecurityTokenHandler().WriteToken(
        new JwtSecurityToken(claims: [new Claim(ClaimTypes.Role, role)]));

    private static readonly string RelationshipManagerToken = CreateRoleToken(DemoRoles.RelationshipManager);

    public static IEnumerable<object[]> ProductivityArtifacts()
    {
        yield return
        [
            "present_next_action",
            new Dictionary<string, object?>
            {
                ["title"] = "Clarify protection priorities",
                ["rationale"] = "Current CRM and knowledge evidence require more facts.",
                ["suggestedChannel"] = "Call",
                ["missingFacts"] = new[] { "Family protection priorities" },
                ["evidenceSummary"] = "Demo guidance"
            },
            typeof(NextBestActionArtifact)
        ];
        yield return
        [
            "present_email_draft",
            new Dictionary<string, object?>
            {
                ["subject"] = "Follow-up",
                ["body"] = "Hello from CRAB."
            },
            typeof(EmailDraftArtifact)
        ];
        yield return
        [
            "present_call_script",
            new Dictionary<string, object?>
            {
                ["objective"] = "Understand needs",
                ["opening"] = "Thank you for your time.",
                ["keyQuestions"] = new[] { "What matters most?" },
                ["talkingPoints"] = new[] { "Current opportunity" },
                ["guardrails"] = new[] { "Do not promise suitability" },
                ["closing"] = "Agree the next conversation."
            },
            typeof(CallScriptArtifact)
        ];
        yield return
        [
            "propose_reminder",
            new Dictionary<string, object?>
            {
                ["title"] = "Call Nguyá»…n VÄƒn An",
                ["dueAtUtc"] = new DateTimeOffset(2030, 1, 2, 2, 0, 0, TimeSpan.Zero),
                ["note"] = "Discuss protection priorities."
            },
            typeof(ReminderProposalArtifact)
        ];
    }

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

    private sealed class ProductivityToolCallingChatClient(
        string toolName,
        IReadOnlyDictionary<string, object?> arguments) : IChatClient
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
                    "productivity-call-1",
                    toolName,
                    arguments.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal));
                return Task.FromResult(new Microsoft.Extensions.AI.ChatResponse(
                    new ChatMessage(ChatRole.Assistant, [call])));
            }

            return Task.FromResult(new Microsoft.Extensions.AI.ChatResponse(
                new ChatMessage(ChatRole.Assistant, "Structured work product ready.")));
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

    private sealed class FakeCrmClient : ICrmClient, ICrmMcpClient
    {
        public IReadOnlyList<CustomerOpportunity> Opportunities { get; init; } = [];

        public IReadOnlyList<CampaignSummary> Campaigns { get; init; } =
        [new CampaignSummary("CMP-INS-001", "Gia đình vững vàng", "Family protection", "Active", new DateOnly(2026, 8, 1), new DateOnly(2026, 10, 1), "INS-001")];

        public Exception? McpFailure { get; set; }

        public string? LastSearchQuery { get; private set; }

        public string? LastCustomerId { get; private set; }

        public string? LastCampaignCustomerId { get; private set; }

        public string? LastInteractionsCustomerId { get; private set; }

        public string? LastOpportunitiesCustomerId { get; private set; }

        public List<string> McpToolCalls { get; } = [];

        public List<string?> McpBearerTokens { get; } = [];

        public Task<IReadOnlySet<string>> GetToolNamesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlySet<string>>(
                new HashSet<string>(
                [
                    "search_customer",
                    "get_customer",
                    "get_customer_interactions",
                    "get_customer_opportunities",
                    "get_customer_campaigns"
                ],
                StringComparer.Ordinal));

        public Task<IReadOnlySet<string>> ProbeToolNamesAsync(CancellationToken cancellationToken = default) =>
            GetToolNamesAsync(cancellationToken);

        public async Task<string> CallToolAsync(
            string toolName,
            IReadOnlyDictionary<string, object?> arguments,
            string? bearerToken,
            CancellationToken cancellationToken = default)
        {
            McpToolCalls.Add(toolName);
            McpBearerTokens.Add(bearerToken);

            if (McpFailure is not null)
            {
                throw McpFailure;
            }

            return toolName switch
            {
                "search_customer" => await SearchCustomerResultAsync(GetArgument(arguments, "query"), cancellationToken),
                "get_customer" => await GetCustomerResultAsync(GetArgument(arguments, "customerId"), cancellationToken),
                "get_customer_interactions" => await GetInteractionsResultAsync(GetArgument(arguments, "customerId"), cancellationToken),
                "get_customer_opportunities" => await GetOpportunitiesResultAsync(
                    GetArgument(arguments, "customerId"),
                    arguments.TryGetValue("productType", out var productType) ? productType?.ToString() : null,
                    cancellationToken),
                "get_customer_campaigns" => await GetCampaignsResultAsync(GetArgument(arguments, "customerId"), cancellationToken),
                _ => throw new InvalidOperationException($"Unknown fake MCP tool '{toolName}'.")
            };
        }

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
            Task.FromResult(Campaigns);

        public Task<CampaignSummary?> GetCampaignAsync(
            string campaignId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<CampaignSummary?>(null);

        public Task<IReadOnlyList<CampaignSummary>?> GetCustomerCampaignsAsync(
            string customerId,
            CancellationToken cancellationToken = default)
        {
            LastCampaignCustomerId = customerId;
            return Task.FromResult<IReadOnlyList<CampaignSummary>?>(Campaigns);
        }

        private async Task<string> SearchCustomerResultAsync(string query, CancellationToken cancellationToken)
        {
            var matches = await SearchCustomersAsync(query, null, 5, cancellationToken);
            if (matches.Count != 1)
            {
                return JsonSerializer.Serialize(matches);
            }

            return JsonSerializer.Serialize(await GetCustomerAsync(matches[0].Id, cancellationToken));
        }

        private async Task<string> GetCustomerResultAsync(string customerId, CancellationToken cancellationToken) =>
            JsonSerializer.Serialize(await GetCustomerAsync(customerId, cancellationToken));

        private async Task<string> GetInteractionsResultAsync(string customerId, CancellationToken cancellationToken)
        {
            var interactions = await GetInteractionsAsync(customerId, cancellationToken);
            return interactions is null
                ? "The customer was not found in the CRM."
                : interactions.Count == 0
                    ? "The customer has no recorded interactions in the CRM."
                    : JsonSerializer.Serialize(interactions);
        }

        private async Task<string> GetOpportunitiesResultAsync(
            string customerId,
            string? productType,
            CancellationToken cancellationToken)
        {
            var opportunities = await GetOpportunitiesAsync(customerId, cancellationToken) ?? [];
            var filtered = string.IsNullOrWhiteSpace(productType)
                ? opportunities
                : opportunities.Where(opportunity => string.Equals(
                    opportunity.ProductType,
                    productType,
                    StringComparison.OrdinalIgnoreCase)).ToArray();
            return filtered.Count == 0
                ? string.IsNullOrWhiteSpace(productType)
                    ? "The customer has no open opportunities in the CRM."
                    : "No opportunity matching that product type was found for the customer."
                : JsonSerializer.Serialize(filtered);
        }

        private async Task<string> GetCampaignsResultAsync(string customerId, CancellationToken cancellationToken)
        {
            var campaigns = await GetCustomerCampaignsAsync(customerId, cancellationToken);
            return campaigns is null
                ? "The customer was not found in the CRM."
                : campaigns.Count == 0
                    ? "The customer is not targeted by any campaign in the CRM."
                    : JsonSerializer.Serialize(campaigns);
        }

        private static string GetArgument(IReadOnlyDictionary<string, object?> arguments, string name) =>
            arguments.TryGetValue(name, out var value) && value is not null
                ? value.ToString() ?? string.Empty
                : string.Empty;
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
