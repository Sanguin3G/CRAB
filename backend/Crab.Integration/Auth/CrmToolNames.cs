namespace Crab.Integration.Auth;

/// <summary>The CRM read capabilities exposed by Crab.McpServer and gated by role.</summary>
public static class CrmToolNames
{
    public const string SearchCustomer = "search_customer";
    public const string GetCustomer = "get_customer";
    public const string GetCustomerInteractions = "get_customer_interactions";
    public const string GetCustomerOpportunities = "get_customer_opportunities";
    public const string GetCustomerCampaigns = "get_customer_campaigns";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(
        [SearchCustomer, GetCustomer, GetCustomerInteractions, GetCustomerOpportunities, GetCustomerCampaigns],
        StringComparer.Ordinal);

    public static bool IsCrmTool(string toolName) => All.Contains(toolName);
}
