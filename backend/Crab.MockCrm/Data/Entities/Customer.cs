namespace Crab.MockCrm.Data.Entities;

public sealed class Customer
{
    public string Id { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Segment { get; set; } = string.Empty;

    public string MaskedEmail { get; set; } = string.Empty;

    public string MaskedPhone { get; set; } = string.Empty;

    public string AssignedRmId { get; set; } = string.Empty;

    public ICollection<ProductHolding> ProductHoldings { get; set; } = [];
}
