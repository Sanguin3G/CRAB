namespace Crab.Web.Configuration;

public sealed class CrabApiOptions
{
    public const string SectionName = "CrabApi";

    public Uri? BaseUrl { get; init; }
}
