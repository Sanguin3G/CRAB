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
            GetCustomerCampaignsAsync,
            name: "get_customer_campaigns",
            description: "Get campaigns targeting a CRM customer. Pass the customer ID returned by search_customer, or leave it empty when the active customer is already established in this conversation.")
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

    [Description("Get campaigns targeting a CRM customer.")]
    public async Task<string> GetCustomerCampaignsAsync(
        string? customerId = null,
        CancellationToken cancellationToken = default)
    {
        LogTool("get_customer_campaigns");
        var resolvedCustomerId = string.IsNullOrWhiteSpace(customerId)
            ? GetContext().ActiveCustomerId
            : customerId.Trim();

        if (string.IsNullOrWhiteSpace(resolvedCustomerId))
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

    private CrmConversationContext GetContext() =>
        session.StateBag.GetValue<CrmConversationContext>(ContextStateKey) ?? new CrmConversationContext();

    private void SetActiveCustomer(string customerId)
    {
        var context = GetContext();
        context.ActiveCustomerId = customerId;
        session.StateBag.SetValue(ContextStateKey, context);
    }

    private void LogTool(string toolName) =>
        logger.LogInformation(
            "CRM agent tool invoked. ConversationId={ConversationId}, ToolName={ToolName}",
            conversationId,
            toolName);
}
