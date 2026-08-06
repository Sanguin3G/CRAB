namespace Crab.MockCrm.Data.Entities;

public sealed class ProductHolding
{
    public string Id { get; set; } = string.Empty;

    public string CustomerId { get; set; } = string.Empty;

    public string ProductCode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string ProductType { get; set; } = string.Empty;

    public DateOnly? StartDate { get; set; }

    public DateOnly? MaturityDate { get; set; }

    public string Status { get; set; } = string.Empty;

    public Customer Customer { get; set; } = null!;
}
