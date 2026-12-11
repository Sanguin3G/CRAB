using Crab.Api.Auth;
using Crab.Integration.Auth;
using System.ComponentModel;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Crab.Api.AI;

public sealed class CrmAgentTools(
    ICrmMcpClient crmMcpClient,
    AgentSession session,
    Guid conversationId,
    ILogger<CrmAgentTools> logger,
    string? bearerToken = null)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public IList<AITool> CreateTools() =>
    [
        AIFunctionFactory.Create(
            SearchCustomerAsync,
            name: CrmToolNames.SearchCustomer,
            description: "Search the CRM for a synthetic customer by customer ID or name. Use this for customer facts; never invent a customer record."),
        AIFunctionFactory.Create(
            GetCustomerAsync,
            name: CrmToolNames.GetCustomer,
            description: "Retrieve the current CRM profile for a known customer ID. Use this when the RM provides or confirms a customer ID."),
        AIFunctionFactory.Create(
            GetCustomerInteractionsAsync,
            name: CrmToolNames.GetCustomerInteractions,
            description: "Retrieve recent CRM interactions for a customer. Pass a customer ID, or leave it empty when the active customer is already established in this conversation."),
        AIFunctionFactory.Create(
            GetCustomerOpportunitiesAsync,
            name: CrmToolNames.GetCustomerOpportunities,
            description: "Retrieve current sales opportunities for a CRM customer. Optionally filter by product type such as Insurance to resolve an opportunity reference. Pass a customer ID, or leave it empty when the active customer is already established in this conversation."),
        AIFunctionFactory.Create(
            GetCustomerCampaignsAsync,
            name: CrmToolNames.GetCustomerCampaigns,
            description: "Retrieve campaigns associated with or targeting a CRM customer. Pass a customer ID, or leave it empty when the active customer is already established in this conversation.")
    ];

    [Description("Search the CRM for a synthetic customer by customer ID or name.")]
    public async Task<string> SearchCustomerAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        LogTool(CrmToolNames.SearchCustomer);

        if (string.IsNullOrWhiteSpace(query))
        {
            return "No customer query was provided.";
        }

        var result = await crmMcpClient.CallToolAsync(
            CrmToolNames.SearchCustomer,
            new Dictionary<string, object?> { ["query"] = query.Trim() },
            bearerToken,
            cancellationToken);
        SetActiveCustomerFromCustomerResult(result);
        return result;
    }

    [Description("Retrieve the current CRM profile for a known customer ID.")]
    public async Task<string> GetCustomerAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return "No customer ID was provided.";
        }

        var result = await crmMcpClient.CallToolAsync(
            CrmToolNames.GetCustomer,
            new Dictionary<string, object?> { ["customerId"] = customerId.Trim() },
            bearerToken,
            cancellationToken);
        SetActiveCustomerFromCustomerResult(result);
        return result;
    }

    [Description("Retrieve recent CRM interactions for a customer.")]
    public async Task<string> GetCustomerInteractionsAsync(
        string? customerId = null,
        CancellationToken cancellationToken = default)
    {
        var resolvedCustomerId = ResolveCustomerId(customerId);

        if (resolvedCustomerId is null)
        {
            return "No active customer is known. Search for a customer first.";
        }

        return await crmMcpClient.CallToolAsync(
            CrmToolNames.GetCustomerInteractions,
            new Dictionary<string, object?> { ["customerId"] = resolvedCustomerId },
            bearerToken,
            cancellationToken);
    }

    [Description("Retrieve current sales opportunities for a customer. Optionally filter by product type when the RM refers to a specific opportunity category.")]
    public async Task<string> GetCustomerOpportunitiesAsync(
        string? customerId = null,
        string? productType = null,
        CancellationToken cancellationToken = default)
    {
        var resolvedCustomerId = ResolveCustomerId(customerId);

        if (resolvedCustomerId is null)
        {
            return "No active customer is known. Search for a customer first.";
        }

        var arguments = new Dictionary<string, object?> { ["customerId"] = resolvedCustomerId };
        if (!string.IsNullOrWhiteSpace(productType))
        {
            arguments["productType"] = productType.Trim();
        }

        var result = await crmMcpClient.CallToolAsync(
            CrmToolNames.GetCustomerOpportunities,
            arguments,
            bearerToken,
            cancellationToken);
        SetActiveOpportunityFromResult(result, resolvedCustomerId);
        return result;
    }

    [Description("Get campaigns targeting a CRM customer.")]
    public async Task<string> GetCustomerCampaignsAsync(
        string? customerId = null,
        CancellationToken cancellationToken = default)
    {
        LogTool(CrmToolNames.GetCustomerCampaigns);
        var resolvedCustomerId = ResolveCustomerId(customerId);

        if (resolvedCustomerId is null)
        {
            return "No active customer is known. Search for a customer first.";
        }

        var result = await crmMcpClient.CallToolAsync(
            CrmToolNames.GetCustomerCampaigns,
            new Dictionary<string, object?> { ["customerId"] = resolvedCustomerId },
            bearerToken,
            cancellationToken);
        SetActiveCampaignFromResult(result, resolvedCustomerId);
        return result;
    }

    private string? ResolveCustomerId(string? customerId) =>
        string.IsNullOrWhiteSpace(customerId)
            ? GetContext().ActiveCustomerId
            : customerId.Trim();

    private CrmConversationContext GetContext() => CrmConversationContextState.Get(session);

    private void SetActiveCustomer(string customerId)
    {
        var context = GetContext();
        context.ActiveCustomerId = customerId;
        context.ActiveOpportunityId = null;
        context.ActiveCampaignId = null;
        CrmConversationContextState.Set(session, context);
    }

    private void SetActiveOpportunity(string opportunityId, string customerId)
    {
        var context = GetContext();
        if (!string.Equals(context.ActiveCustomerId, customerId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        context.ActiveOpportunityId = opportunityId;
        CrmConversationContextState.Set(session, context);
    }

    private void SetActiveCampaign(string campaignId, string customerId)
    {
        var context = GetContext();
        if (!string.Equals(context.ActiveCustomerId, customerId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        context.ActiveCampaignId = campaignId;
        CrmConversationContextState.Set(session, context);
    }

    private void SetActiveCustomerFromCustomerResult(string result)
    {
        try
        {
            var customer = JsonSerializer.Deserialize<Crab.Contracts.Customers.CustomerDetails>(result, JsonOptions);
            if (customer is not null)
            {
                SetActiveCustomer(customer.Id);
            }
        }
        catch (JsonException)
        {
            // A no-match or ambiguous result intentionally leaves the context unchanged.
        }
    }

    private void SetActiveOpportunityFromResult(string result, string customerId)
    {
        try
        {
            var opportunities = JsonSerializer.Deserialize<IReadOnlyList<Crab.Contracts.Customers.CustomerOpportunity>>(result, JsonOptions);
            if (opportunities?.Count == 1)
            {
                SetActiveOpportunity(opportunities[0].Id, customerId);
            }
        }
        catch (JsonException)
        {
            // A no-data result intentionally leaves the context unchanged.
        }
    }

    private void SetActiveCampaignFromResult(string result, string customerId)
    {
        try
        {
            var campaigns = JsonSerializer.Deserialize<IReadOnlyList<Crab.Contracts.Campaigns.CampaignSummary>>(result, JsonOptions);
            if (campaigns?.Count == 1)
            {
                SetActiveCampaign(campaigns[0].Id, customerId);
            }
        }
        catch (JsonException)
        {
            // A no-data result intentionally leaves the context unchanged.
        }
    }

    private void LogTool(string toolName) =>
        logger.LogInformation(
            "MCP CRM agent tool invoked. ConversationId={ConversationId}, ToolName={ToolName}",
            conversationId,
            toolName);
}
