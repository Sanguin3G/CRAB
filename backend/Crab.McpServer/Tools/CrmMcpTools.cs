using System.ComponentModel;
using System.Text.Json;
using Crab.Integration.Crm;
using ModelContextProtocol.Server;
using Crab.Integration.Auth;
using Crab.McpServer.Auth;

namespace Crab.McpServer.Tools;

[McpServerToolType]
public sealed class CrmMcpTools(ICrmClient crmClient, McpToolAuthorization authorization)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [McpServerTool(Name = CrmToolNames.SearchCustomer)]
    [Description("Searches the synthetic CRM for a customer by customer ID or name. Use this only for current customer facts; it never invents a record.")]
    public async Task<string> SearchCustomerAsync(
        [Description("Customer ID or name to search for.")] string query,
        CancellationToken cancellationToken = default)
    {
        authorization.Demand(CrmToolNames.SearchCustomer);
        if (string.IsNullOrWhiteSpace(query))
        {
            return "No customer query was provided.";
        }

        var matches = await crmClient.SearchCustomersAsync(query, null, 5, cancellationToken);
        if (matches.Count == 0)
        {
            return "No matching customer was found in the CRM.";
        }

        if (matches.Count > 1)
        {
            return JsonSerializer.Serialize(matches, JsonOptions);
        }

        var customer = await crmClient.GetCustomerAsync(matches[0].Id, cancellationToken);
        return customer is null
            ? "The matching customer could not be retrieved from the CRM."
            : JsonSerializer.Serialize(customer, JsonOptions);
    }

    [McpServerTool(Name = CrmToolNames.GetCustomer)]
    [Description("Retrieves the current synthetic CRM profile for a known customer ID.")]
    public async Task<string> GetCustomerAsync(
        [Description("Known CRM customer ID.")] string customerId,
        CancellationToken cancellationToken = default)
    {
        authorization.Demand(CrmToolNames.GetCustomer);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return "No customer ID was provided.";
        }

        var customer = await crmClient.GetCustomerAsync(customerId.Trim(), cancellationToken);
        return customer is null
            ? "The customer was not found in the CRM."
            : JsonSerializer.Serialize(customer, JsonOptions);
    }

    [McpServerTool(Name = CrmToolNames.GetCustomerInteractions)]
    [Description("Retrieves current CRM interactions for a known customer ID.")]
    public async Task<string> GetCustomerInteractionsAsync(
        [Description("Known CRM customer ID.")] string customerId,
        CancellationToken cancellationToken = default)
    {
        authorization.Demand(CrmToolNames.GetCustomerInteractions);
        var interactions = await crmClient.GetInteractionsAsync(customerId.Trim(), cancellationToken);
        if (interactions is null)
        {
            return "The customer was not found in the CRM.";
        }

        return interactions.Count == 0
            ? "The customer has no recorded interactions in the CRM."
            : JsonSerializer.Serialize(interactions, JsonOptions);
    }

    [McpServerTool(Name = CrmToolNames.GetCustomerOpportunities)]
    [Description("Retrieves current CRM sales opportunities for a known customer ID. Optionally filters by product type, such as Insurance, to resolve an opportunity reference.")]
    public async Task<string> GetCustomerOpportunitiesAsync(
        [Description("Known CRM customer ID.")] string customerId,
        [Description("Optional opportunity product type filter, for example Insurance.")] string? productType = null,
        CancellationToken cancellationToken = default)
    {
        authorization.Demand(CrmToolNames.GetCustomerOpportunities);
        var opportunities = await crmClient.GetOpportunitiesAsync(customerId.Trim(), cancellationToken);
        if (opportunities is null)
        {
            return "The customer was not found in the CRM.";
        }

        var filtered = string.IsNullOrWhiteSpace(productType)
            ? opportunities
            : opportunities.Where(opportunity => string.Equals(
                opportunity.ProductType,
                productType.Trim(),
                StringComparison.OrdinalIgnoreCase)).ToArray();

        if (filtered.Count == 0)
        {
            return string.IsNullOrWhiteSpace(productType)
                ? "The customer has no open opportunities in the CRM."
                : "No opportunity matching that product type was found for the customer.";
        }

        return JsonSerializer.Serialize(filtered, JsonOptions);
    }

    [McpServerTool(Name = CrmToolNames.GetCustomerCampaigns)]
    [Description("Retrieves campaigns associated with or targeting a known CRM customer ID.")]
    public async Task<string> GetCustomerCampaignsAsync(
        [Description("Known CRM customer ID.")] string customerId,
        CancellationToken cancellationToken = default)
    {
        authorization.Demand(CrmToolNames.GetCustomerCampaigns);
        var campaigns = await crmClient.GetCustomerCampaignsAsync(customerId.Trim(), cancellationToken);
        if (campaigns is null)
        {
            return "The customer was not found in the CRM.";
        }

        return campaigns.Count == 0
            ? "The customer is not targeted by any campaign in the CRM."
            : JsonSerializer.Serialize(campaigns, JsonOptions);
    }
}
