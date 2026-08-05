namespace Crab.Web.Configuration;

public sealed class DemoUserOptions
{
    public const string SectionName = "DemoUser";

    public required string UserId { get; init; }

    public required string DisplayName { get; init; }

    public required string Role { get; init; }
}
