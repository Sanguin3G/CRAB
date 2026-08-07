namespace Crab.MockCrm.Data.Entities;

public sealed class Interaction
{
    public string Id { get; set; } = string.Empty;

    public string CustomerId { get; set; } = string.Empty;

    public DateTime OccurredAt { get; set; }

    public string Channel { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;

    public string Outcome { get; set; } = string.Empty;

    public Customer Customer { get; set; } = null!;
}
