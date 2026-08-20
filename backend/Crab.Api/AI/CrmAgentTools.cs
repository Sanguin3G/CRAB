using System.ComponentModel;
using System.Text.Json;
using Crab.Api.Integrations.Crm;
using Crab.Contracts.Campaigns;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Crab.Api.AI;

public sealed class CrmAgentTools(
    ICrmClient crmClient,
    AgentSession session,
    Guid conversationId,
    ILogger<CrmAgentTools> logger)
{
    private const string ContextStateKey = "crab.crm.conversation-context";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public IList<AITool> CreateTools() =>
    [
        AIFunctionFactory.Create(
            SearchCustomerAsync,
            name: "search_customer",
            description: "Search the CRM for a synthetic customer by customer ID or name. Use this for customer facts; never invent a customer record."),
        AIFunctionFactory.Create(
            GetCustomerAsync,
            name: "get_customer",
            description: "Retrieve the current CRM profile for a known customer ID. Use this when the RM provides or confirms a customer ID."),
        AIFunctionFactory.Create(
            GetCustomerInteractionsAsync,
            name: "get_customer_interactions",
            description: "Retrieve recent CRM interactions for a customer. Pass a customer ID, or leave it empty when the active customer is already established in this conversation."),
        AIFunctionFactory.Create(
            GetCustomerOpportunitiesAsync,
            name: "get_customer_opportunities",
            description: "Retrieve current sales opportunities for a CRM customer. Optionally filter by product type such as Insurance to resolve an opportunity reference. Pass a customer ID, or leave it empty when the active customer is already established in this conversation."),
        AIFunctionFactory.Create(
            GetCustomerCampaignsAsync,
            name: "get_customer_campaigns",
            description: "Retrieve campaigns associated with or targeting a CRM customer. Pass a customer ID, or leave it empty when the active customer is already established in this conversation.")
    ];

    [Description("Search the CRM for a synthetic customer by customer ID or name.")]
    public async Task<string> SearchCustomerAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        LogTool("search_customer");

        if (string.IsNullOrWhiteSpace(query))
        {
            return "No customer query was provided.";
        }

        var matches = await crmClient.SearchCustomersAsync(query, null, 5, cancellationToken);

        if (matches.Count == 0)
        {
            return "No matching customer was found in the CRM.";
        }

        if (matches.Count == 1)
        {
            var customer = await crmClient.GetCustomerAsync(matches[0].Id, cancellationToken);

            if (customer is null)
            {
                return "The matching customer could not be retrieved from the CRM.";
            }

            SetActiveCustomer(customer.Id);
            return JsonSerializer.Serialize(customer, JsonOptions);
        }

        return JsonSerializer.Serialize(matches, JsonOptions);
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

        var customer = await crmClient.GetCustomerAsync(customerId.Trim(), cancellationToken);

        if (customer is null)
        {
            return "The customer was not found in the CRM.";
        }

        SetActiveCustomer(customer.Id);
        return JsonSerializer.Serialize(customer, JsonOptions);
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

        var interactions = await crmClient.GetInteractionsAsync(resolvedCustomerId, cancellationToken);

        if (interactions is null)
        {
            return "The customer was not found in the CRM.";
        }

        return interactions.Count == 0
            ? "The customer has no recorded interactions in the CRM."
            : JsonSerializer.Serialize(interactions, JsonOptions);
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

        var opportunities = await crmClient.GetOpportunitiesAsync(resolvedCustomerId, cancellationToken);

        if (opportunities is null)
        {
            return "The customer was not found in the CRM.";
        }

        var filteredOpportunities = string.IsNullOrWhiteSpace(productType)
            ? opportunities
            : opportunities
                .Where(opportunity => string.Equals(
                    opportunity.ProductType,
                    productType.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();

        if (filteredOpportunities.Count == 0)
        {
            return string.IsNullOrWhiteSpace(productType)
                ? "The customer has no open opportunities in the CRM."
                : "No opportunity matching that product type was found for the customer.";
        }

        if (filteredOpportunities.Count == 1)
        {
            SetActiveOpportunity(filteredOpportunities[0].Id, resolvedCustomerId);
        }

        return JsonSerializer.Serialize(filteredOpportunities, JsonOptions);
    }

    [Description("Get campaigns targeting a CRM customer.")]
    public async Task<string> GetCustomerCampaignsAsync(
        string? customerId = null,
        CancellationToken cancellationToken = default)
    {
        LogTool("get_customer_campaigns");
        var resolvedCustomerId = ResolveCustomerId(customerId);

        if (resolvedCustomerId is null)
        {
            return "No active customer is known. Search for a customer first.";
        }

        var campaigns = await crmClient.GetCustomerCampaignsAsync(resolvedCustomerId, cancellationToken);

        if (campaigns is null)
        {
            return "The customer was not found in the CRM.";
        }

        return campaigns.Count == 0
            ? "The customer is not targeted by any campaign in the CRM."
            : JsonSerializer.Serialize(campaigns, JsonOptions);
    }

    private string? ResolveCustomerId(string? customerId) =>
        string.IsNullOrWhiteSpace(customerId)
            ? GetContext().ActiveCustomerId
            : customerId.Trim();

    private CrmConversationContext GetContext() =>
        session.StateBag.GetValue<CrmConversationContext>(ContextStateKey) ?? new CrmConversationContext();

    private void SetActiveCustomer(string customerId)
    {
        var context = GetContext();
        context.ActiveCustomerId = customerId;
        context.ActiveOpportunityId = null;
        context.ActiveCampaignId = null;
        session.StateBag.SetValue(ContextStateKey, context);
    }

    private void SetActiveOpportunity(string opportunityId, string customerId)
    {
        var context = GetContext();
        if (!string.Equals(context.ActiveCustomerId, customerId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        context.ActiveOpportunityId = opportunityId;
        session.StateBag.SetValue(ContextStateKey, context);
    }

    private void LogTool(string toolName) =>
        logger.LogInformation(
            "CRM agent tool invoked. ConversationId={ConversationId}, ToolName={ToolName}",
            conversationId,
            toolName);
}
