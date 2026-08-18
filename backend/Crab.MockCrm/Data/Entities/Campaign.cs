namespace Crab.MockCrm.Data.Entities;

public sealed class Campaign
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Objective { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public string? ProductCode { get; set; }

    public ICollection<CampaignCustomer> Customers { get; set; } = [];
}
