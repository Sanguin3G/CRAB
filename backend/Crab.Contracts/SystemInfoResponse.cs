namespace Crab.Contracts;

/// <summary>Describes the running CRAB API instance.</summary>
public sealed record SystemInfoResponse(
    string ApplicationName,
    string Environment,
    string Version,
    DateTimeOffset ServerTimeUtc);
