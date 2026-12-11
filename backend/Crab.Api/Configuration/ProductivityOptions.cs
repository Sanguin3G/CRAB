using Crab.Integration.Configuration;
namespace Crab.Api.Configuration;

/// <summary>Single-RM demo ownership until CRAB has authenticated users.</summary>
public sealed class ProductivityOptions
{
    public const string SectionName = "Productivity";

    public string OwnerId { get; init; } = "rm-demo-01";
}
