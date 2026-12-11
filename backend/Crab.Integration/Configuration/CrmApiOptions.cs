namespace Crab.Integration.Configuration;

public sealed class CrmApiOptions
{
    public const string SectionName = "CrmApi";

    public const string LocalMockProvider = "LocalMock";

    public string Provider { get; init; } = LocalMockProvider;

    public bool Enabled { get; init; }

    public string? BaseUrl { get; init; }

    public int TimeoutSeconds { get; init; } = 10;

    public static bool IsSupportedProvider(string? provider) =>
        string.Equals(provider, LocalMockProvider, StringComparison.OrdinalIgnoreCase);

    public static bool HasValidBaseUrl(string? baseUrl)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return true;
        }

        return Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
