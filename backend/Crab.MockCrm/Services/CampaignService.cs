using Crab.MockCrm.Contracts;
using Crab.MockCrm.Data;
using Microsoft.EntityFrameworkCore;

namespace Crab.MockCrm.Services;

public sealed class CampaignService(MockCrmDbContext dbContext) : ICampaignService
{
    public async Task<IReadOnlyList<CampaignResponse>> GetAllAsync(
        CancellationToken cancellationToken = default) =>
        await dbContext.Campaigns
            .AsNoTracking()
            .OrderBy(campaign => campaign.StartDate)
            .ThenBy(campaign => campaign.Name)
            .ThenBy(campaign => campaign.Id)
            .Select(MapExpression)
            .ToArrayAsync(cancellationToken);

    public async Task<CampaignResponse?> GetByIdAsync(
        string campaignId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Campaigns
            .AsNoTracking()
            .Where(campaign => campaign.Id == campaignId)
            .Select(MapExpression)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CampaignResponse>?> GetForCustomerAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Customers.AsNoTracking().AnyAsync(
                customer => customer.Id == customerId,
                cancellationToken))
        {
            return null;
        }

        return await dbContext.CampaignCustomers
            .AsNoTracking()
            .Where(link => link.CustomerId == customerId)
            .Select(link => link.Campaign)
            .OrderBy(campaign => campaign.StartDate)
            .ThenBy(campaign => campaign.Name)
            .ThenBy(campaign => campaign.Id)
            .Select(MapExpression)
            .ToArrayAsync(cancellationToken);
    }

    private static readonly System.Linq.Expressions.Expression<Func<Data.Entities.Campaign, CampaignResponse>> MapExpression =
        campaign => new CampaignResponse(
            campaign.Id,
            campaign.Name,
            campaign.Objective,
            campaign.Status,
            campaign.StartDate,
            campaign.EndDate,
            campaign.ProductCode);
}
