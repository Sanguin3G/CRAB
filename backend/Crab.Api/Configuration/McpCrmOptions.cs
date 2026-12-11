using Crab.Integration.Configuration;
namespace Crab.Api.Configuration;

public sealed class McpCrmOptions
{
    public const string SectionName = "McpCrm";

    public bool Enabled { get; init; }

    public string? Endpoint { get; init; }

    public int TimeoutSeconds { get; init; } = 15;

    public static bool HasValidEndpoint(string? endpoint) =>
        !string.IsNullOrWhiteSpace(endpoint) &&
        Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
