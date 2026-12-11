namespace Crab.Integration.Configuration;

public sealed class DemoAuthOptions
{
    public const string SectionName = "DemoAuth";

    public string Issuer { get; set; } = "CRAB.Demo";

    public string Audience { get; set; } = "CRAB.Demo.Client";

    public string SigningKey { get; set; } = string.Empty;

    public int TokenLifetimeMinutes { get; set; } = 120;

    public List<DemoUserDefinition> Users { get; set; } = [];
}

public sealed class DemoUserDefinition
{
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
}
