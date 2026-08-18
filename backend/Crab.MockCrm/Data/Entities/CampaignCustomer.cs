namespace Crab.MockCrm.Data.Entities;

public sealed class CampaignCustomer
{
    public string CampaignId { get; set; } = string.Empty;

    public string CustomerId { get; set; } = string.Empty;

    public Campaign Campaign { get; set; } = null!;

    public Customer Customer { get; set; } = null!;
}
