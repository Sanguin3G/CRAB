using Crab.Api.Auth;
using Crab.Integration.Auth;
using System.Text.Json;
using Crab.Contracts.AI;
using Crab.Contracts.Campaigns;
using Crab.Contracts.Customers;
using Microsoft.Agents.AI;

namespace Crab.Api.AI;

/// <summary>Builds a display-only context projection through the existing MCP CRM boundary.</summary>
public sealed class CrmContextSnapshotService(
    ICrmMcpClient crmMcpClient,
    ILogger<CrmContextSnapshotService> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<CrmContextSnapshot> BuildAsync(
        AgentSession session,
        string? bearerToken,
        CancellationToken cancellationToken = default)
    {
        var context = CrmConversationContextState.Copy(session);
        var customer = Reference(context.ActiveCustomerId);
        var opportunity = Reference(context.ActiveOpportunityId);
        var campaign = Reference(context.ActiveCampaignId);

        if (string.IsNullOrWhiteSpace(context.ActiveCustomerId))
        {
            return new CrmContextSnapshot(customer, opportunity, campaign);
        }

        try
        {
            var customerResult = await crmMcpClient.CallToolAsync(
                CrmToolNames.GetCustomer,
                new Dictionary<string, object?> { ["customerId"] = context.ActiveCustomerId },
                bearerToken,
                cancellationToken);
            var currentCustomer = JsonSerializer.Deserialize<CustomerDetails>(customerResult, JsonOptions);
            customer = currentCustomer is null
                ? customer
                : new CrmContextReference(currentCustomer.Id, currentCustomer.FullName, currentCustomer.Segment);

            if (!string.IsNullOrWhiteSpace(context.ActiveOpportunityId))
            {
                var opportunitiesResult = await crmMcpClient.CallToolAsync(
                    CrmToolNames.GetCustomerOpportunities,
                    new Dictionary<string, object?> { ["customerId"] = context.ActiveCustomerId },
                    bearerToken,
                    cancellationToken);
                var activeOpportunity = JsonSerializer.Deserialize<IReadOnlyList<CustomerOpportunity>>(
                    opportunitiesResult,
                    JsonOptions)?.SingleOrDefault(item => string.Equals(
                    item.Id,
                    context.ActiveOpportunityId,
                    StringComparison.OrdinalIgnoreCase));
                if (activeOpportunity is not null)
                {
                    opportunity = new CrmContextReference(
                        activeOpportunity.Id,
                        activeOpportunity.Title,
                        $"{activeOpportunity.ProductType} · {activeOpportunity.Stage}");
                }
            }

            if (!string.IsNullOrWhiteSpace(context.ActiveCampaignId))
            {
                var campaignsResult = await crmMcpClient.CallToolAsync(
                    CrmToolNames.GetCustomerCampaigns,
                    new Dictionary<string, object?> { ["customerId"] = context.ActiveCustomerId },
                    bearerToken,
                    cancellationToken);
                var activeCampaign = JsonSerializer.Deserialize<IReadOnlyList<CampaignSummary>>(
                    campaignsResult,
                    JsonOptions)?.SingleOrDefault(item => string.Equals(
                    item.Id,
                    context.ActiveCampaignId,
                    StringComparison.OrdinalIgnoreCase));
                if (activeCampaign is not null)
                {
                    campaign = new CrmContextReference(
                        activeCampaign.Id,
                        activeCampaign.Name,
                        activeCampaign.Status);
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Unable to resolve display labels for the active CRM conversation context.");
        }

        return new CrmContextSnapshot(customer, opportunity, campaign);
    }

    private static CrmContextReference? Reference(string? id) =>
        string.IsNullOrWhiteSpace(id) ? null : new CrmContextReference(id, null);
}
