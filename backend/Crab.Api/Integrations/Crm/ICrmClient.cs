using Crab.Contracts.Customers;
using Crab.Contracts.Campaigns;

namespace Crab.Api.Integrations.Crm;

public interface ICrmClient
{
    Task<bool> CheckAvailabilityAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomerSummary>> SearchCustomersAsync(
        string? query,
        int? maturingWithinDays,
        int limit,
        CancellationToken cancellationToken = default);

    Task<CustomerDetails?> GetCustomerAsync(
        string customerId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomerInteraction>?> GetInteractionsAsync(
        string customerId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomerOpportunity>?> GetOpportunitiesAsync(
        string customerId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CampaignSummary>> GetCampaignsAsync(
        CancellationToken cancellationToken = default);

    Task<CampaignSummary?> GetCampaignAsync(
        string campaignId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CampaignSummary>?> GetCustomerCampaignsAsync(
        string customerId,
        CancellationToken cancellationToken = default);
}
