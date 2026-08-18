using Crab.MockCrm.Contracts;

namespace Crab.MockCrm.Services;

public interface ICampaignService
{
    Task<IReadOnlyList<CampaignResponse>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<CampaignResponse?> GetByIdAsync(
        string campaignId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CampaignResponse>?> GetForCustomerAsync(
        string customerId,
        CancellationToken cancellationToken = default);
}
