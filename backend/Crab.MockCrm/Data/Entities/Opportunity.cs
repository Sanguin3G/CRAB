namespace Crab.MockCrm.Data.Entities;

public sealed class Opportunity
{
    public string Id { get; set; } = string.Empty;

    public string CustomerId { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string ProductType { get; set; } = string.Empty;

    public string Stage { get; set; } = string.Empty;

    public decimal? EstimatedValue { get; set; }

    public string CurrencyCode { get; set; } = string.Empty;

    public DateOnly? ExpectedCloseDate { get; set; }

    public string NextStep { get; set; } = string.Empty;

    public Customer Customer { get; set; } = null!;
}
